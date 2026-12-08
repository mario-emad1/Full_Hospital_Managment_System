using System.Data;
using System.Media;
using System.Net.Sockets;
using HospitalManagementSystem.Shared;

namespace HospitalDepartmentClient;

/// <summary>
/// Department terminal (TCP client). A department (for example Cardiology) connects to the
/// reception server to get its appointment list, look up patients, send messages to reception
/// and receive notices and appointment updates.
/// Network events arrive on background threads; RunOnUiThread marshals them to the UI thread.
/// </summary>
public partial class DepartmentClientForm : Form
{
    private enum ConnectionUiState { Disconnected, Connecting, Connected }

    private static readonly Color Green = ColorTranslator.FromHtml("#0F766E");
    private static readonly Color Red = ColorTranslator.FromHtml("#B91C1C");

    private readonly ReceptionConnection _connection = new();
    private readonly CancellationTokenSource _formCts = new();
    private bool _closingAfterDisconnect;
    private bool _updatingDepartments;
    private bool _showingAppointments;

    public DepartmentClientForm()
    {
        InitializeComponent();
        _connection.MessageReceived += Connection_MessageReceived;
        _connection.Disconnected += Connection_Disconnected;
        cmbDepartment.SelectedIndexChanged += cmbDepartment_SelectedIndexChanged;
        txtMessage.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; btnSend.PerformClick(); } };
        txtPatient.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; btnFindPatient.PerformClick(); } };
        SetUiState(ConnectionUiState.Disconnected);
        AddHistory("Ready. Enter the server address and port, then press Connect.");
    }

    // ================================================================ connect / disconnect

    private async void btnConnect_Click(object sender, EventArgs e)
    {
        // ---- input validation before any network operation
        if (_connection.IsConnected) { ShowWarning("This terminal is already connected."); return; }
        var host = txtHost.Text.Trim();
        if (string.IsNullOrEmpty(host)) { ShowWarning("Enter the server address (for example 127.0.0.1)."); txtHost.Focus(); return; }
        if (Uri.CheckHostName(host) == UriHostNameType.Unknown) { ShowWarning($"'{host}' is not a valid IP address or host name."); txtHost.Focus(); return; }
        var port = (int)numPort.Value;
        if (port < 1024) { ShowWarning("Enter a port number between 1024 and 65535 (the server default is 5050)."); numPort.Focus(); return; }
        if (string.IsNullOrWhiteSpace(txtTerminal.Text)) { ShowWarning("Enter a terminal name, for example 'Cardiology Desk'."); txtTerminal.Focus(); return; }
        if (cmbDepartment.SelectedItem == null) { ShowWarning("Select a department."); return; }

        SetUiState(ConnectionUiState.Connecting);
        AddHistory($"Connecting to {host}:{port}...");
        try
        {
            await _connection.ConnectAsync(host, port, TimeSpan.FromSeconds(5), _formCts.Token);
            SetUiState(ConnectionUiState.Connected);
            AddHistory($"Connected to {_connection.RemoteEndPoint}.");
            await SendAsync(NetworkMessage.Create(MessageTypes.Hello, cmbDepartment.SelectedItem.ToString(), txtTerminal.Text.Trim()));
            await SendAsync(NetworkMessage.Create(MessageTypes.GetDepartments));
        }
        catch (SocketException ex)
        {
            SetUiState(ConnectionUiState.Disconnected);
            var message = ex.SocketErrorCode switch
            {
                SocketError.ConnectionRefused => $"Connection failed: no server is listening on {host}:{port}.\nCheck that the reception server is started and the port is correct.",
                SocketError.HostNotFound or SocketError.NoData or SocketError.TryAgain => $"Connection failed: the server address '{host}' could not be found.",
                SocketError.NetworkUnreachable or SocketError.HostUnreachable => "Connection failed: the server's network cannot be reached.",
                SocketError.TimedOut => "Connection failed: the server did not answer in time.",
                _ => $"Connection failed: {ex.Message} ({ex.SocketErrorCode})."
            };
            AddHistory(message.Replace('\n', ' '));
            ShowError(message);
        }
        catch (OperationCanceledException) when (!_formCts.IsCancellationRequested)
        {
            SetUiState(ConnectionUiState.Disconnected);
            AddHistory("Connection failed: timed out after 5 seconds.");
            ShowError($"Connection failed: the server at {host}:{port} did not answer within 5 seconds.\nCheck the server address.");
        }
        catch (OperationCanceledException)
        {
            // The window is closing.
        }
        catch (ArgumentException ex)
        {
            SetUiState(ConnectionUiState.Disconnected);
            ShowError("Invalid connection details: " + ex.Message);
        }
    }

    private async void btnDisconnect_Click(object sender, EventArgs e)
    {
        if (!_connection.IsConnected) { ShowWarning("This terminal is not connected."); return; }
        btnDisconnect.Enabled = false;
        AddHistory("Disconnecting...");
        await _connection.DisconnectAsync(); // the Disconnected event restores the GUI
    }

    private async void DepartmentClientForm_FormClosing(object sender, FormClosingEventArgs e)
    {
        if (_closingAfterDisconnect || !_connection.IsConnected)
        {
            _formCts.Cancel();
            return;
        }
        // Close the connection properly first (send BYE, stop the receive loop), then close.
        e.Cancel = true;
        Enabled = false;
        AddHistory("Closing: disconnecting from the server...");
        try { await _connection.DisconnectAsync(); }
        finally
        {
            _closingAfterDisconnect = true;
            _formCts.Cancel();
            BeginInvoke(new Action(Close));
        }
    }

    // ================================================================ requests

    private async void btnAppointments_Click(object sender, EventArgs e)
    {
        if (cmbDepartment.SelectedItem == null) { ShowWarning("Select a department first."); return; }
        _showingAppointments = true;
        await SendAsync(NetworkMessage.Create(MessageTypes.GetAppointments, cmbDepartment.SelectedItem.ToString(), argument: dtpDate.Value.ToString("yyyy-MM-dd")));
    }

    private async void btnFindPatient_Click(object sender, EventArgs e)
    {
        var text = txtPatient.Text.Trim();
        if (text.Length == 0 || (text.Length < 2 && !int.TryParse(text, out _))) { ShowWarning("Enter a patient ID, or at least 2 characters of the patient's name or phone."); txtPatient.Focus(); return; }
        _showingAppointments = false;
        await SendAsync(NetworkMessage.Create(MessageTypes.FindPatient, text));
    }

    private async void btnEcho_Click(object sender, EventArgs e)
        => await SendAsync(NetworkMessage.Create(MessageTypes.Echo, $"Echo test from {txtTerminal.Text.Trim()} at {DateTime.Now:HH:mm:ss}"));

    private async void btnSend_Click(object sender, EventArgs e)
    {
        var text = txtMessage.Text.Trim();
        if (string.IsNullOrEmpty(text)) { ShowWarning("Type a message first. Empty messages are not sent."); txtMessage.Focus(); return; }
        if (await SendAsync(NetworkMessage.Create(MessageTypes.MessageToReception, text, txtTerminal.Text.Trim())))
            txtMessage.Clear();
    }

    private async void cmbDepartment_SelectedIndexChanged(object sender, EventArgs e)
    {
        // Changing the department while connected registers the terminal again with the new department.
        if (_updatingDepartments || !_connection.IsConnected || cmbDepartment.SelectedItem == null) return;
        await SendAsync(NetworkMessage.Create(MessageTypes.Hello, cmbDepartment.SelectedItem.ToString(), txtTerminal.Text.Trim()));
        gridResults.DataSource = null;
        lblResultInfo.Text = "Department changed. Press 'Get Appointments' to load its list.";
    }

    /// <summary>Validates the connection, sends one message and handles send errors. Returns true when sent.</summary>
    private async Task<bool> SendAsync(NetworkMessage message)
    {
        if (!_connection.IsConnected)
        {
            ShowWarning("You are not connected to the server. Press Connect first.");
            return false;
        }
        try
        {
            message.Sender ??= txtTerminal.Text.Trim();
            await _connection.SendAsync(message, _formCts.Token);
            AddHistory($"Sent  > {message}");
            return true;
        }
        catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException or InvalidOperationException)
        {
            AddHistory("Send failed: " + ex.Message);
            ShowError("The message could not be sent. The connection to the server may be lost.\n" + ex.Message);
            return false;
        }
        catch (OperationCanceledException)
        {
            return false; // window closing
        }
    }

    // ================================================================ network events (background threads)

    private void Connection_MessageReceived(NetworkMessage message) => RunOnUiThread(() => HandleMessage(message));

    private void Connection_Disconnected(string reason) => RunOnUiThread(() =>
    {
        var wasUnexpected = btnDisconnect.Enabled && !_closingAfterDisconnect; // user did not press Disconnect
        SetUiState(ConnectionUiState.Disconnected);
        AddHistory(reason);
        if (wasUnexpected && reason != "Disconnected.")
            ShowWarning(reason + "\nYou can press Connect to connect again.");
    });

    /// <summary>
    /// Thread-safe GUI update: InvokeRequired is true on a background (network) thread, so BeginInvoke
    /// queues the work to the UI thread. BeginInvoke does not wait, so the receive loop keeps reading.
    /// </summary>
    private void RunOnUiThread(Action action)
    {
        if (IsDisposed || !IsHandleCreated) return;
        if (InvokeRequired)
        {
            try { BeginInvoke(action); }
            catch (InvalidOperationException ex)
            {
                System.Diagnostics.Debug.WriteLine("Skipped a GUI update while closing: " + ex.Message);
            }
        }
        else action();
    }

    // ================================================================ UI-thread helpers

    private void HandleMessage(NetworkMessage message)
    {
        switch (message.Type)
        {
            case MessageTypes.Welcome:
                AddHistory("Recv  < " + message.Text);
                lblStatus.Text = $"Status: Connected ({_connection.RemoteEndPoint})";
                break;

            case MessageTypes.Departments:
                AddHistory($"Recv  < Department list ({message.Rows?.Count ?? 0}).");
                ReloadDepartments(message.Rows?.Select(r => r[0]).ToList() ?? new List<string>());
                break;

            case MessageTypes.Appointments:
            case MessageTypes.Patients:
                AddHistory($"Recv  < {message.Text}");
                ShowTable(message);
                break;

            case MessageTypes.Ack:
            case MessageTypes.EchoReply:
                AddHistory($"Recv  < {message.Type}: {message.Text}");
                break;

            case MessageTypes.Notice:
                AddHistory($"NOTICE from {message.Sender}: {message.Text}");
                SystemSounds.Asterisk.Play();
                break;

            case MessageTypes.AppointmentUpdate:
                AddHistory($"UPDATE from reception: {message.Text}");
                var mine = string.IsNullOrEmpty(message.Argument) || string.Equals(message.Argument, cmbDepartment.SelectedItem?.ToString(), StringComparison.OrdinalIgnoreCase);
                if (mine && _showingAppointments && _connection.IsConnected)
                    btnAppointments.PerformClick(); // refresh the open appointment list automatically
                break;

            case MessageTypes.Error:
                AddHistory("Server error: " + message.Text);
                lblResultInfo.ForeColor = Red;
                lblResultInfo.Text = message.Text;
                break;

            case MessageTypes.ServerShutdown:
                AddHistory("The reception server is shutting down.");
                break;

            default:
                AddHistory($"Recv  < unknown message type {message.Type}");
                break;
        }
    }

    private void ShowTable(NetworkMessage message)
    {
        var table = new DataTable();
        foreach (var column in message.Columns ?? new List<string>()) table.Columns.Add(column);
        foreach (var row in message.Rows ?? new List<string[]>())
            if (row.Length == table.Columns.Count) table.Rows.Add(row);
        gridResults.DataSource = table;
        grpResults.Text = message.Type == MessageTypes.Appointments ? "Server response - appointments" : "Server response - patients";
        lblResultInfo.ForeColor = SystemColors.ControlText;
        lblResultInfo.Text = $"{message.Text} (received {DateTime.Now:HH:mm:ss})";
    }

    private void ReloadDepartments(List<string> departments)
    {
        if (departments.Count == 0) return;
        var current = cmbDepartment.SelectedItem?.ToString();
        _updatingDepartments = true;
        try
        {
            cmbDepartment.Items.Clear();
            cmbDepartment.Items.AddRange(departments.ToArray<object>());
            var index = departments.FindIndex(d => string.Equals(d, current, StringComparison.OrdinalIgnoreCase));
            cmbDepartment.SelectedIndex = index >= 0 ? index : 0;
        }
        finally { _updatingDepartments = false; }
        // If our old department does not exist on the server, register with the first one.
        if (!string.Equals(cmbDepartment.SelectedItem?.ToString(), current, StringComparison.OrdinalIgnoreCase))
            cmbDepartment_SelectedIndexChanged(cmbDepartment, EventArgs.Empty);
    }

    private void SetUiState(ConnectionUiState state)
    {
        var connected = state == ConnectionUiState.Connected;
        var disconnected = state == ConnectionUiState.Disconnected;
        txtHost.Enabled = numPort.Enabled = txtTerminal.Enabled = disconnected;
        btnConnect.Enabled = disconnected;
        btnDisconnect.Enabled = connected;
        btnAppointments.Enabled = btnFindPatient.Enabled = btnEcho.Enabled = btnSend.Enabled = connected;
        lblStatus.Text = state switch
        {
            ConnectionUiState.Connected => $"Status: Connected ({_connection.RemoteEndPoint})",
            ConnectionUiState.Connecting => "Status: Connecting...",
            _ => "Status: Disconnected"
        };
        lblStatus.ForeColor = connected ? Green : state == ConnectionUiState.Connecting ? Color.DarkOrange : Red;
        if (disconnected) _showingAppointments = false;
    }

    private void AddHistory(string text)
    {
        listHistory.Items.Add($"{DateTime.Now:HH:mm:ss}  {text}");
        if (listHistory.Items.Count > 1000) listHistory.Items.RemoveAt(0);
        listHistory.TopIndex = listHistory.Items.Count - 1;
    }

    private void ShowWarning(string text) => MessageBox.Show(this, text, "Department Client", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    private void ShowError(string text) => MessageBox.Show(this, text, "Department Client", MessageBoxButtons.OK, MessageBoxIcon.Error);
}
