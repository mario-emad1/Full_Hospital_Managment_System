using System.Net.Sockets;
using HospitalManagementSystem.Shared;

namespace HospitalDepartmentClient;

/// <summary>
/// TCP connection from a department terminal to the Reception Network Server.
///  - ConnectAsync / GetStream to connect.
///  - A continuous asynchronous receive loop (ReadAsync) runs in the background for the whole session.
///  - SendAsync uses WriteAsync; a SemaphoreSlim makes sure two sends never mix their bytes.
///  - Events are raised on background threads: the form must marshal them to the UI thread.
/// </summary>
public sealed class ReceptionConnection : IDisposable
{
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private readonly object _stateLock = new();
    private TcpClient _tcpClient;
    private NetworkStream _stream;
    private CancellationTokenSource _cts;
    private Task _receiveTask;
    private bool _userDisconnect;

    public event Action<NetworkMessage> MessageReceived;
    /// <summary>Raised once when the connection ends. Argument = reason shown to the user.</summary>
    public event Action<string> Disconnected;

    public bool IsConnected { get { lock (_stateLock) return _tcpClient?.Connected == true && _cts is { IsCancellationRequested: false }; } }
    public string RemoteEndPoint { get; private set; }

    /// <summary>Connects with a time limit. Throws SocketException / OperationCanceledException on failure.</summary>
    public async Task ConnectAsync(string host, int port, TimeSpan timeout, CancellationToken cancellationToken)
    {
        if (IsConnected) throw new InvalidOperationException("Already connected.");

        var tcpClient = new TcpClient();
        try
        {
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(timeout);
            await tcpClient.ConnectAsync(host, port, timeoutCts.Token);
        }
        catch
        {
            tcpClient.Dispose(); // release the socket when the connection fails
            throw;
        }

        lock (_stateLock)
        {
            _tcpClient = tcpClient;
            _stream = tcpClient.GetStream();
            _cts?.Dispose();
            _cts = new CancellationTokenSource();
            _userDisconnect = false;
            RemoteEndPoint = tcpClient.Client.RemoteEndPoint?.ToString();
            var stream = _stream;
            var token = _cts.Token;
            _receiveTask = Task.Run(() => ReceiveLoopAsync(tcpClient, stream, token));
        }
    }

    /// <summary>Continuous receive loop: one connection, many messages.</summary>
    private async Task ReceiveLoopAsync(TcpClient owner, NetworkStream stream, CancellationToken cancellationToken)
    {
        var reason = "Disconnected from the server.";
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var message = await FramedProtocol.ReadMessageAsync(stream, cancellationToken);
                if (message == null) { reason = "The server closed the connection."; break; }
                MessageReceived?.Invoke(message);
                if (message.Type == MessageTypes.ServerShutdown) { reason = "The server was shut down."; break; }
            }
        }
        catch (OperationCanceledException) { reason = "Disconnected."; }
        catch (IOException) { reason = _userDisconnect ? "Disconnected." : "Connection to the server was lost unexpectedly."; }
        catch (ObjectDisposedException) { reason = "Disconnected."; }
        catch (SocketException ex) { reason = $"Network error: {ex.SocketErrorCode}."; }
        catch (InvalidDataException ex) { reason = "Invalid data received from the server: " + ex.Message; }
        finally
        {
            // Release this loop's own socket. Only reset the shared fields if they still belong to it
            // (after a quick reconnect they already point to the new connection).
            lock (_stateLock)
            {
                if (_tcpClient == owner) CloseSocket();
            }
            owner.Dispose();
            Disconnected?.Invoke(reason);
        }
    }

    public async Task SendAsync(NetworkMessage message, CancellationToken cancellationToken = default)
    {
        NetworkStream stream;
        lock (_stateLock) stream = IsConnected ? _stream : null;
        if (stream == null) throw new InvalidOperationException("You are not connected to the server.");

        await _writeLock.WaitAsync(cancellationToken);
        try
        {
            await FramedProtocol.WriteMessageAsync(stream, message, cancellationToken);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    /// <summary>Says goodbye to the server (best effort), cancels the receive loop and waits for it to end.</summary>
    public async Task DisconnectAsync()
    {
        Task receiveTask;
        lock (_stateLock)
        {
            if (_tcpClient == null) return;
            _userDisconnect = true;
            receiveTask = _receiveTask;
        }
        try
        {
            using var byeTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(1));
            await SendAsync(NetworkMessage.Create(MessageTypes.Bye, "Disconnecting"), byeTimeout.Token);
        }
        catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException or OperationCanceledException or InvalidOperationException)
        {
            System.Diagnostics.Debug.WriteLine("BYE could not be sent: " + ex.Message);
        }

        lock (_stateLock) _cts?.Cancel();
        CloseSocket();
        if (receiveTask != null)
        {
            try { await receiveTask.WaitAsync(TimeSpan.FromSeconds(3)); }
            catch (TimeoutException) { System.Diagnostics.Debug.WriteLine("Receive loop did not stop in time."); }
        }
    }

    private void CloseSocket()
    {
        lock (_stateLock)
        {
            _cts?.Cancel();
            _stream?.Dispose();
            _tcpClient?.Dispose();
            _stream = null;
            _tcpClient = null;
        }
    }

    public void Dispose()
    {
        CloseSocket();
        lock (_stateLock)
        {
            _cts?.Dispose();
            _cts = null;
        }
    }
}
