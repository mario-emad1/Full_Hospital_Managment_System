using System.Net;
using System.Net.Sockets;
using HospitalManagementSystem.Exceptions;
using HospitalManagementSystem.Infrastructure;
using HospitalManagementSystem.Shared;

namespace HospitalManagementSystem.Network;

/// <summary>Server state shown in the GUI.</summary>
public enum ServerState { Stopped, Listening, Stopping }

/// <summary>Snapshot of one connected client, used by the GUI (never the live connection object).</summary>
public sealed record ConnectedClientInfo(int Id, string Terminal, string Department, string EndPoint, DateTime ConnectedAt, int Messages);

/// <summary>
/// Reception Network Server. Department terminals connect over TCP to ask for appointment lists,
/// look up patients and send messages to reception. Reception can broadcast notices to all terminals.
///
/// Threading:
///  - AcceptTcpClientAsync runs in its own accept loop (async, does not block the UI).
///  - Each client is handled by its own Task (Task.Run) with an async receive loop.
///  - The connected-client dictionary is shared by these tasks, so every access uses lock(_clientsLock).
///  - Events are raised on background threads; the forms must use InvokeRequired / BeginInvoke.
/// </summary>
public sealed class HospitalServer
{
    public static HospitalServer Instance { get; } = new();

    private const string ServerName = "Reception Server";
    private const int MaxLogLines = 500;

    private readonly object _stateLock = new();
    private readonly object _clientsLock = new();
    private readonly object _logLock = new();
    private readonly Dictionary<int, ClientConnection> _clients = new();
    private readonly List<string> _log = new();
    private readonly ServerRequestHandler _handler = new();

    private TcpListener _listener;
    private CancellationTokenSource _cts;
    private Task _acceptTask;
    private ServerState _state = ServerState.Stopped;
    private int _nextClientId;

    private HospitalServer()
    {
        HospitalEvents.AppointmentChanged += OnAppointmentChanged;
    }

    /// <summary>Raised (on a background thread) for every new log line.</summary>
    public event Action<string> LogAdded;
    /// <summary>Raised (on a background thread) when a client connects, registers or disconnects.</summary>
    public event Action ClientsChanged;
    /// <summary>Raised (on any thread) when the server starts or stops.</summary>
    public event Action<ServerState> StateChanged;
    /// <summary>Raised (on a background thread) when a department sends a message to reception.</summary>
    public event Action<string> DepartmentMessageReceived;

    public ServerState State { get { lock (_stateLock) return _state; } }
    public bool IsRunning => State == ServerState.Listening;
    public int Port { get; private set; } = FramedProtocol.DefaultPort;

    // ----------------------------------------------------------------- start / stop

    /// <summary>Starts listening on all network interfaces. Throws SocketException if the port is in use.</summary>
    public void Start(int port)
    {
        if (port is < 1024 or > 65535)
            throw new ArgumentOutOfRangeException(nameof(port), "The port must be between 1024 and 65535.");

        lock (_stateLock)
        {
            if (_state == ServerState.Listening) throw new InvalidOperationException("The server is already running.");
            if (_state == ServerState.Stopping) throw new InvalidOperationException("The server is still stopping. Please wait a moment.");

            var listener = new TcpListener(IPAddress.Any, port);
            listener.Start(); // SocketException (AddressAlreadyInUse) is passed to the caller
            _listener = listener;
            _cts = new CancellationTokenSource();
            Port = port;
            _state = ServerState.Listening;
            _acceptTask = AcceptLoopAsync(listener, _cts.Token);
        }
        AddLog($"Server started. Listening on port {port} (all network interfaces, including 127.0.0.1).");
        StateChanged?.Invoke(ServerState.Listening);
    }

    /// <summary>Tells clients the server is closing, stops the listener, closes all connections and waits for the tasks.</summary>
    public async Task StopAsync()
    {
        TcpListener listener;
        CancellationTokenSource cts;
        Task acceptTask;
        lock (_stateLock)
        {
            if (_state != ServerState.Listening) return;
            _state = ServerState.Stopping;
            listener = _listener;
            cts = _cts;
            acceptTask = _acceptTask;
        }
        StateChanged?.Invoke(ServerState.Stopping);
        AddLog("Stopping server...");

        try
        {
            // 1. Tell connected clients (best effort, max 2 seconds).
            using (var notifyTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(2)))
                await BroadcastAsync(NetworkMessage.Create(MessageTypes.ServerShutdown, "The reception server is shutting down.", ServerName), notifyTimeout.Token);

            // 2. Cancel all pending network operations and stop accepting new clients.
            cts.Cancel();
            listener.Stop();

            // 3. Close every client socket so each receive loop ends.
            var clients = SnapshotClients();
            foreach (var client in clients) client.Close();

            // 4. Wait for the accept loop and all client tasks to finish.
            var tasks = clients.Select(c => c.HandlerTask).Where(t => t != null).Append(acceptTask).ToArray();
            try
            {
                await Task.WhenAll(tasks).WaitAsync(TimeSpan.FromSeconds(5));
            }
            catch (TimeoutException)
            {
                AddLog("Some client connections did not close within 5 seconds.");
            }
        }
        catch (Exception ex)
        {
            Logger.Error("Error while stopping the network server.", ex);
            AddLog("Error while stopping the server: " + ex.Message);
        }
        finally
        {
            cts.Dispose();
            lock (_clientsLock) _clients.Clear();
            lock (_stateLock)
            {
                _listener = null;
                _cts = null;
                _acceptTask = null;
                _state = ServerState.Stopped;
            }
            ClientsChanged?.Invoke();
            AddLog("Server stopped. All connections are closed.");
            StateChanged?.Invoke(ServerState.Stopped);
        }
    }

    // ----------------------------------------------------------------- accepting clients

    private async Task AcceptLoopAsync(TcpListener listener, CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                TcpClient tcpClient;
                try
                {
                    tcpClient = await listener.AcceptTcpClientAsync(cancellationToken);
                }
                catch (SocketException ex) when (!cancellationToken.IsCancellationRequested)
                {
                    // One client failed while connecting (for example it reset the connection).
                    // This must not stop the server: log it and keep accepting other clients.
                    AddLog($"A client failed while connecting ({ex.SocketErrorCode}). Still listening.");
                    continue;
                }

                ClientConnection connection;
                try
                {
                    connection = new ClientConnection(Interlocked.Increment(ref _nextClientId), tcpClient);
                }
                catch (Exception ex) when (ex is InvalidOperationException or SocketException or ObjectDisposedException)
                {
                    // The client disconnected between accept and setup.
                    tcpClient.Dispose();
                    AddLog("A client disconnected before the connection was ready. Still listening.");
                    continue;
                }
                lock (_clientsLock) _clients.Add(connection.Id, connection);
                AddLog($"Client connected: #{connection.Id} from {connection.RemoteEndPoint}.");
                ClientsChanged?.Invoke();

                // Each client gets its own task, so a slow client never blocks the others.
                connection.HandlerTask = Task.Run(() => HandleClientAsync(connection, cancellationToken));
            }
        }
        catch (OperationCanceledException) { /* normal when the server stops */ }
        catch (ObjectDisposedException) when (cancellationToken.IsCancellationRequested) { /* listener stopped */ }
        catch (SocketException ex) when (cancellationToken.IsCancellationRequested)
        {
            System.Diagnostics.Debug.WriteLine("Accept loop ended during shutdown: " + ex.Message);
        }
        catch (Exception ex)
        {
            Logger.Error("Network server accept loop failed.", ex);
            AddLog("Network error: the server stopped accepting clients. " + ex.Message);
        }
    }

    // ----------------------------------------------------------------- one client

    private async Task HandleClientAsync(ClientConnection connection, CancellationToken serverToken)
    {
        var reason = "disconnected";
        try
        {
            while (!serverToken.IsCancellationRequested)
            {
                var message = await FramedProtocol.ReadMessageAsync(connection.Stream, serverToken);
                if (message == null) { reason = "closed the connection"; break; }

                connection.CountReceivedMessage();
                AddLog($"Received {message.Type} from {connection.DisplayName}{(string.IsNullOrWhiteSpace(message.Text) ? "" : ": " + Shorten(message.Text))}");
                ClientsChanged?.Invoke();

                if (message.Type == MessageTypes.Bye) { reason = "disconnected"; break; }
                await ProcessMessageAsync(connection, message, serverToken);
            }
        }
        catch (OperationCanceledException) { reason = "disconnected (server stopping)"; }
        catch (IOException) { reason = serverToken.IsCancellationRequested ? "disconnected (server stopping)" : "lost connection unexpectedly"; }
        catch (SocketException ex) { reason = $"lost connection ({ex.SocketErrorCode})"; }
        catch (ObjectDisposedException) { reason = "disconnected (connection closed)"; }
        catch (InvalidDataException ex) { reason = "sent invalid data: " + ex.Message; Logger.Error("Invalid network data.", ex); }
        catch (Exception ex)
        {
            reason = "was disconnected because of an error: " + ex.Message;
            Logger.Error("Unexpected error while serving a network client.", ex);
        }
        finally
        {
            bool removed;
            lock (_clientsLock) removed = _clients.Remove(connection.Id);
            connection.Dispose();
            AddLog($"Client {connection.DisplayName} {reason}.");
            ClientsChanged?.Invoke();

            // Tell the other departments, unless the whole server is stopping.
            if (removed && !serverToken.IsCancellationRequested && connection.Department != "(not registered)")
                await BroadcastAsync(NetworkMessage.Create(MessageTypes.Notice, $"{connection.DisplayName} went offline.", ServerName), CancellationToken.None);
        }
    }

    private async Task ProcessMessageAsync(ClientConnection connection, NetworkMessage message, CancellationToken cancellationToken)
    {
        NetworkMessage reply;
        try
        {
            switch (message.Type)
            {
                case MessageTypes.Hello:
                    var firstRegistration = connection.Department == "(not registered)";
                    var terminal = string.IsNullOrWhiteSpace(message.Sender) ? $"Client #{connection.Id}" : message.Sender.Trim();
                    connection.TerminalName = terminal.Length > 40 ? terminal[..40] : terminal;
                    connection.Department = string.IsNullOrWhiteSpace(message.Text) ? "General" : message.Text.Trim();
                    ClientsChanged?.Invoke();
                    reply = NetworkMessage.Create(MessageTypes.Welcome, firstRegistration
                        ? $"Welcome {connection.TerminalName}. You are connected to the hospital reception (client #{connection.Id})."
                        : $"{connection.TerminalName} is now registered for {connection.Department}.", ServerName);
                    if (firstRegistration)
                        await BroadcastAsync(NetworkMessage.Create(MessageTypes.Notice, $"{connection.DisplayName} is now online.", ServerName), cancellationToken, exceptId: connection.Id);
                    break;

                case MessageTypes.GetDepartments:
                    reply = await _handler.GetDepartmentsAsync(cancellationToken);
                    break;

                case MessageTypes.GetAppointments:
                    reply = await _handler.GetAppointmentsAsync(message.Text, message.Argument, cancellationToken);
                    break;

                case MessageTypes.FindPatient:
                    reply = await _handler.FindPatientAsync(message.Text, cancellationToken);
                    break;

                case MessageTypes.MessageToReception:
                    if (string.IsNullOrWhiteSpace(message.Text)) { reply = ServerRequestHandler.Error("Empty messages are not accepted."); break; }
                    var line = $"{DateTime.Now:HH:mm:ss}  {connection.DisplayName}: {message.Text.Trim()}";
                    DepartmentMessageReceived?.Invoke(line);
                    reply = NetworkMessage.Create(MessageTypes.Ack, $"Reception received your message at {DateTime.Now:HH:mm:ss}.", ServerName);
                    break;

                case MessageTypes.Echo:
                    reply = NetworkMessage.Create(MessageTypes.EchoReply, message.Text, ServerName);
                    break;

                default:
                    reply = ServerRequestHandler.Error($"Unknown request type '{message.Type}'.");
                    break;
            }
        }
        catch (AppException ex)
        {
            // Database problems are sent back to the client; the connection stays open.
            reply = ServerRequestHandler.Error(ex.UserMessage);
            AddLog($"Request {message.Type} from {connection.DisplayName} failed: {ex.UserMessage}");
        }

        await connection.SendAsync(reply, cancellationToken);
        AddLog($"Sent {reply.Type} to {connection.DisplayName}{(reply.Rows == null ? "" : $" ({reply.Rows.Count} rows)")}.");
    }

    // ----------------------------------------------------------------- sending

    /// <summary>Sends a notice to every connected client. Returns how many clients received it.</summary>
    public async Task<int> BroadcastAsync(NetworkMessage message, CancellationToken cancellationToken, int? exceptId = null)
    {
        // Copy the list inside the lock, then send outside the lock (never await inside a lock).
        var targets = SnapshotClients().Where(c => c.Id != exceptId).ToList();
        var results = await Task.WhenAll(targets.Select(c => TrySendAsync(c, message, cancellationToken)));
        return results.Count(ok => ok);
    }

    /// <summary>Sends a notice from reception to all clients (button on the server screen).</summary>
    public async Task<int> SendNoticeToAllAsync(string text)
    {
        if (!IsRunning) throw new InvalidOperationException("The server is not running.");
        var count = await BroadcastAsync(NetworkMessage.Create(MessageTypes.Notice, text, "Reception"), CancellationToken.None);
        AddLog($"Broadcast sent to {count} client(s): {Shorten(text)}");
        return count;
    }

    /// <summary>Sends a notice from reception to one client.</summary>
    public async Task<bool> SendNoticeToClientAsync(int clientId, string text)
    {
        if (!IsRunning) throw new InvalidOperationException("The server is not running.");
        ClientConnection client;
        lock (_clientsLock) _clients.TryGetValue(clientId, out client);
        if (client == null) return false;
        var ok = await TrySendAsync(client, NetworkMessage.Create(MessageTypes.Notice, text, "Reception"), CancellationToken.None);
        AddLog(ok ? $"Notice sent to {client.DisplayName}: {Shorten(text)}" : $"Could not send the notice to {client.DisplayName}.");
        return ok;
    }

    private async Task<bool> TrySendAsync(ClientConnection client, NetworkMessage message, CancellationToken cancellationToken)
    {
        try
        {
            await client.SendAsync(message, cancellationToken);
            return true;
        }
        catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException or OperationCanceledException or InvalidOperationException)
        {
            // The receive loop of this client will detect the broken connection and remove it.
            AddLog($"Could not send {message.Type} to {client.DisplayName}: {ex.Message}");
            return false;
        }
    }

    private void OnAppointmentChanged(string text, string department)
    {
        if (!IsRunning) return;
        // Fire and forget: BroadcastAsync handles every send error itself.
        _ = Task.Run(async () =>
        {
            var count = await BroadcastAsync(NetworkMessage.Create(MessageTypes.AppointmentUpdate, text, ServerName, department), CancellationToken.None);
            AddLog($"Appointment update sent to {count} client(s): {text}");
        });
    }

    // ----------------------------------------------------------------- shared data for the GUI

    private List<ClientConnection> SnapshotClients()
    {
        lock (_clientsLock) return _clients.Values.ToList();
    }

    public List<ConnectedClientInfo> GetConnectedClients()
    {
        lock (_clientsLock)
            return _clients.Values
                .OrderBy(c => c.Id)
                .Select(c => new ConnectedClientInfo(c.Id, c.TerminalName, c.Department, c.RemoteEndPoint, c.ConnectedAt, c.MessagesReceived))
                .ToList();
    }

    public List<string> GetLogSnapshot()
    {
        lock (_logLock) return _log.ToList();
    }

    private void AddLog(string text)
    {
        var line = $"{DateTime.Now:HH:mm:ss}  {text}";
        lock (_logLock)
        {
            _log.Add(line);
            if (_log.Count > MaxLogLines) _log.RemoveAt(0);
        }
        Logger.Info("[Network] " + text);
        LogAdded?.Invoke(line);
    }

    private static string Shorten(string text) => text.Length <= 80 ? text : text[..77] + "...";
}
