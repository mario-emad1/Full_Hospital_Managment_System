using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using HospitalManagementSystem.Infrastructure;
using HospitalManagementSystem.Network;

namespace HospitalManagementSystem.Forms;

/// <summary>
/// GUI for the Reception Network Server. The server raises its events on background threads,
/// so every control update goes through RunOnUiThread (InvokeRequired + BeginInvoke).
/// </summary>
public partial class NetworkServerForm : Form
{
    private const int MaxVisibleLogLines = 500;
    private readonly HospitalServer _server = HospitalServer.Instance;

    public NetworkServerForm()
    {
        InitializeComponent();
        ApplyRuntimeSettings();
    }

    private void ApplyRuntimeSettings()
    {
        BackColor = Theme.ContentBackground;
        Theme.ApplyGridStyle(gridClients);
        btnStart.BackColor = Theme.Primary; btnStart.ForeColor = Color.White; btnStart.FlatStyle = FlatStyle.Flat;
        lblAddresses.Text = "Clients connect to: " + string.Join(", ", GetLocalAddresses());
        txtNotice.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; btnBroadcast.PerformClick(); } };
        gridClients.SelectionChanged += (_, _) => UpdateButtons();

        // The server lives longer than this screen, so show what already happened.
        numPort.Value = _server.Port;
        listLog.Items.AddRange(_server.GetLogSnapshot().ToArray<object>());
        ScrollToEnd(listLog);

        _server.LogAdded += Server_LogAdded;
        _server.ClientsChanged += Server_ClientsChanged;
        _server.StateChanged += Server_StateChanged;
        _server.DepartmentMessageReceived += Server_DepartmentMessageReceived;
        ShowState(_server.State);
        RefreshClients();
    }

    // ----------------------------------------------------------------- buttons

    private void btnStart_Click(object sender, EventArgs e)
    {
        // Input validation before the network operation.
        if (_server.IsRunning) { MessageService.ShowWarning("The server is already running."); return; }
        var port = (int)numPort.Value;
        try
        {
            _server.Start(port); // TcpListener.Start() returns at once; accepting runs asynchronously.
        }
        catch (SocketException ex) when (ex.SocketErrorCode == SocketError.AddressAlreadyInUse)
        {
            AppendLog($"{DateTime.Now:HH:mm:ss}  Connection failed: port {port} is already in use.");
            MessageService.ShowError($"Port {port} is already in use by another program (or another copy of this server).\nChoose a different port.");
        }
        catch (SocketException ex)
        {
            Logger.Error("Server start failed.", ex);
            MessageService.ShowError("The server could not start: " + ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            MessageService.ShowWarning(ex.Message);
        }
    }

    private async void btnStop_Click(object sender, EventArgs e)
    {
        if (!_server.IsRunning) { MessageService.ShowWarning("The server is not running."); return; }
        if (_server.GetConnectedClients().Count > 0 &&
            !MessageService.Confirm("Department terminals are still connected. Stop the server and disconnect them?"))
            return;
        btnStop.Enabled = false;
        await _server.StopAsync(); // awaits the shutdown without freezing the window
    }

    private async void btnBroadcast_Click(object sender, EventArgs e)
    {
        var text = txtNotice.Text.Trim();
        if (!ValidateNotice(text)) return;
        btnBroadcast.Enabled = false;
        try
        {
            var count = await _server.SendNoticeToAllAsync(text);
            if (count == 0) MessageService.ShowWarning("No department terminal is connected. The notice was not delivered.");
            else txtNotice.Clear();
        }
        catch (InvalidOperationException ex) { MessageService.ShowWarning(ex.Message); }
        finally { if (!IsDisposed) UpdateButtons(); }
    }

    private async void btnSendSelected_Click(object sender, EventArgs e)
    {
        var text = txtNotice.Text.Trim();
        if (!ValidateNotice(text)) return;
        if (gridClients.CurrentRow?.DataBoundItem is not ConnectedClientInfo client)
        {
            MessageService.ShowWarning("Select a connected terminal in the list first.");
            return;
        }
        btnSendSelected.Enabled = false;
        try
        {
            if (await _server.SendNoticeToClientAsync(client.Id, text)) txtNotice.Clear();
            else MessageService.ShowWarning($"{client.Terminal} is no longer connected.");
        }
        catch (InvalidOperationException ex) { MessageService.ShowWarning(ex.Message); }
        finally { if (!IsDisposed) UpdateButtons(); }
    }

    private void btnClearLog_Click(object sender, EventArgs e)
    {
        listLog.Items.Clear();
        listMessages.Items.Clear();
    }

    private bool ValidateNotice(string text)
    {
        if (!_server.IsRunning) { MessageService.ShowWarning("Start the server first."); return false; }
        if (string.IsNullOrWhiteSpace(text)) { MessageService.ShowWarning("Type a notice first. Empty notices are not sent."); txtNotice.Focus(); return false; }
        return true;
    }

    // ----------------------------------------------------------------- server events (background threads)

    private void Server_LogAdded(string line) => RunOnUiThread(() => AppendLog(line));
    private void Server_ClientsChanged() => RunOnUiThread(RefreshClients);
    private void Server_StateChanged(ServerState state) => RunOnUiThread(() => ShowState(state));
    private void Server_DepartmentMessageReceived(string line) => RunOnUiThread(() =>
    {
        listMessages.Items.Add(line);
        ScrollToEnd(listMessages);
    });

    /// <summary>
    /// Thread-safe GUI update. If we are on a worker thread (InvokeRequired), the action is
    /// queued to the UI thread with BeginInvoke (does not wait, so the network task is not blocked).
    /// </summary>
    private void RunOnUiThread(Action action)
    {
        if (IsDisposed || !IsHandleCreated) return;
        if (InvokeRequired)
        {
            try { BeginInvoke(action); }
            catch (InvalidOperationException ex)
            {
                // The window handle was destroyed between the check and the call (screen is closing).
                System.Diagnostics.Debug.WriteLine("Skipped a server GUI update: " + ex.Message);
            }
        }
        else
        {
            action();
        }
    }

    // ----------------------------------------------------------------- UI helpers (UI thread only)

    private void AppendLog(string line)
    {
        listLog.Items.Add(line);
        while (listLog.Items.Count > MaxVisibleLogLines) listLog.Items.RemoveAt(0);
        ScrollToEnd(listLog);
    }

    private void RefreshClients()
    {
        var selectedId = (gridClients.CurrentRow?.DataBoundItem as ConnectedClientInfo)?.Id;
        var clients = _server.GetConnectedClients();
        gridClients.DataSource = clients;
        grpClients.Text = $"Connected department terminals ({clients.Count})";
        if (selectedId != null)
        {
            var index = clients.FindIndex(c => c.Id == selectedId);
            if (index >= 0 && index < gridClients.Rows.Count) gridClients.CurrentCell = gridClients.Rows[index].Cells[0];
        }
        UpdateButtons();
    }

    private void ShowState(ServerState state)
    {
        lblState.Text = state switch
        {
            ServerState.Listening => $"Server status: Listening on port {_server.Port}",
            ServerState.Stopping => "Server status: Stopping...",
            _ => "Server status: Stopped"
        };
        lblState.ForeColor = state == ServerState.Listening ? Theme.Primary : state == ServerState.Stopping ? Color.DarkOrange : Theme.Danger;
        numPort.Enabled = state == ServerState.Stopped;
        btnStart.Enabled = state == ServerState.Stopped;
        btnStop.Enabled = state == ServerState.Listening;
        UpdateButtons();
    }

    private void UpdateButtons()
    {
        var running = _server.IsRunning;
        btnBroadcast.Enabled = running;
        btnSendSelected.Enabled = running && gridClients.CurrentRow != null;
    }

    private static void ScrollToEnd(ListBox list)
    {
        if (list.Items.Count > 0) list.TopIndex = list.Items.Count - 1;
    }

    private static IEnumerable<string> GetLocalAddresses()
    {
        var addresses = new List<string> { "127.0.0.1 (this computer)" };
        try
        {
            addresses.AddRange(NetworkInterface.GetAllNetworkInterfaces()
                .Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                .SelectMany(n => n.GetIPProperties().UnicastAddresses)
                .Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a.Address))
                .Select(a => a.Address.ToString())
                .Distinct()
                .Take(3));
        }
        catch (NetworkInformationException ex)
        {
            Logger.Error("Could not read the local IP addresses.", ex);
        }
        return addresses;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            // Stop receiving server events. The server itself keeps running until it is stopped
            // or the main window closes.
            _server.LogAdded -= Server_LogAdded;
            _server.ClientsChanged -= Server_ClientsChanged;
            _server.StateChanged -= Server_StateChanged;
            _server.DepartmentMessageReceived -= Server_DepartmentMessageReceived;
            components?.Dispose();
        }
        base.Dispose(disposing);
    }
}
