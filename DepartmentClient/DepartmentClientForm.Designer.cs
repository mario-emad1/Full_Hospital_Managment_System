namespace HospitalDepartmentClient;

partial class DepartmentClientForm
{
    private System.ComponentModel.IContainer components;
    private GroupBox grpConnection, grpRequests, grpResults, grpHistory;
    private TableLayoutPanel connectionLayout, body;
    private FlowLayoutPanel requestsLayout, bottom;
    private Label lblHost, lblPort, lblTerminal, lblDepartment, lblStatus, lblDate, lblPatient, lblMessage, lblResultInfo;
    private TextBox txtHost, txtTerminal, txtPatient, txtMessage;
    private NumericUpDown numPort;
    private ComboBox cmbDepartment;
    private Button btnConnect, btnDisconnect, btnAppointments, btnFindPatient, btnEcho, btnSend;
    private DateTimePicker dtpDate;
    private DataGridView gridResults;
    private ListBox listHistory;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _connection.Dispose();
            components?.Dispose();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        grpConnection = new GroupBox();
        grpRequests = new GroupBox();
        grpResults = new GroupBox();
        grpHistory = new GroupBox();
        connectionLayout = new TableLayoutPanel();
        body = new TableLayoutPanel();
        requestsLayout = new FlowLayoutPanel();
        bottom = new FlowLayoutPanel();
        lblHost = new Label();
        lblPort = new Label();
        lblTerminal = new Label();
        lblDepartment = new Label();
        lblStatus = new Label();
        lblDate = new Label();
        lblPatient = new Label();
        lblMessage = new Label();
        lblResultInfo = new Label();
        txtHost = new TextBox();
        txtTerminal = new TextBox();
        txtPatient = new TextBox();
        txtMessage = new TextBox();
        numPort = new NumericUpDown();
        cmbDepartment = new ComboBox();
        btnConnect = new Button();
        btnDisconnect = new Button();
        btnAppointments = new Button();
        btnFindPatient = new Button();
        btnEcho = new Button();
        btnSend = new Button();
        dtpDate = new DateTimePicker();
        gridResults = new DataGridView();
        listHistory = new ListBox();
        //
        // labels in the connection box
        //
        lblHost.Text = "Server address:"; lblHost.AutoSize = true; lblHost.Anchor = AnchorStyles.Left;
        lblPort.Text = "Port:"; lblPort.AutoSize = true; lblPort.Anchor = AnchorStyles.Left;
        lblTerminal.Text = "Terminal name:"; lblTerminal.AutoSize = true; lblTerminal.Anchor = AnchorStyles.Left;
        lblDepartment.Text = "Department:"; lblDepartment.AutoSize = true; lblDepartment.Anchor = AnchorStyles.Left;
        //
        // txtHost
        //
        txtHost.Name = "txtHost";
        txtHost.Text = "127.0.0.1";
        txtHost.Dock = DockStyle.Fill;
        //
        // numPort
        //
        numPort.Name = "numPort";
        numPort.Minimum = 1;
        numPort.Maximum = 65535;
        numPort.Value = 5050;
        numPort.Dock = DockStyle.Fill;
        //
        // txtTerminal
        //
        txtTerminal.Name = "txtTerminal";
        txtTerminal.Text = "Cardiology Desk";
        txtTerminal.MaxLength = 40;
        txtTerminal.Dock = DockStyle.Fill;
        //
        // cmbDepartment
        //
        cmbDepartment.Name = "cmbDepartment";
        cmbDepartment.DropDownStyle = ComboBoxStyle.DropDownList;
        cmbDepartment.Dock = DockStyle.Fill;
        cmbDepartment.Items.AddRange(new object[] { "Cardiology", "Pediatrics", "Orthopedics", "Dermatology", "General Medicine" });
        cmbDepartment.SelectedIndex = 0;
        //
        // btnConnect
        //
        btnConnect.Name = "btnConnect";
        btnConnect.Text = "Connect";
        btnConnect.Dock = DockStyle.Fill;
        btnConnect.Click += btnConnect_Click;
        //
        // btnDisconnect
        //
        btnDisconnect.Name = "btnDisconnect";
        btnDisconnect.Text = "Disconnect";
        btnDisconnect.Dock = DockStyle.Fill;
        btnDisconnect.Enabled = false;
        btnDisconnect.Click += btnDisconnect_Click;
        //
        // lblStatus
        //
        lblStatus.Name = "lblStatus";
        lblStatus.AutoSize = true;
        lblStatus.Anchor = AnchorStyles.Left;
        lblStatus.Font = new Font("Segoe UI", 10F, FontStyle.Bold, GraphicsUnit.Point);
        lblStatus.Text = "Status: Disconnected";
        //
        // connectionLayout
        //
        connectionLayout.Name = "connectionLayout";
        connectionLayout.Dock = DockStyle.Fill;
        connectionLayout.ColumnCount = 6;
        connectionLayout.RowCount = 2;
        connectionLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 105F));
        connectionLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        connectionLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 95F));
        connectionLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        connectionLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110F));
        connectionLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110F));
        connectionLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
        connectionLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
        connectionLayout.Controls.Add(lblHost, 0, 0);
        connectionLayout.Controls.Add(txtHost, 1, 0);
        connectionLayout.Controls.Add(lblPort, 2, 0);
        connectionLayout.Controls.Add(numPort, 3, 0);
        connectionLayout.Controls.Add(btnConnect, 4, 0);
        connectionLayout.Controls.Add(btnDisconnect, 5, 0);
        connectionLayout.Controls.Add(lblTerminal, 0, 1);
        connectionLayout.Controls.Add(txtTerminal, 1, 1);
        connectionLayout.Controls.Add(lblDepartment, 2, 1);
        connectionLayout.Controls.Add(cmbDepartment, 3, 1);
        connectionLayout.Controls.Add(lblStatus, 4, 1);
        connectionLayout.SetColumnSpan(lblStatus, 2);
        //
        // grpConnection
        //
        grpConnection.Name = "grpConnection";
        grpConnection.Text = "Connection to the reception server";
        grpConnection.Dock = DockStyle.Top;
        grpConnection.Height = 98;
        grpConnection.Padding = new Padding(8);
        grpConnection.Controls.Add(connectionLayout);
        //
        // request controls
        //
        lblDate.Text = "Appointments on:"; lblDate.AutoSize = true; lblDate.Margin = new Padding(3, 9, 3, 3);
        dtpDate.Name = "dtpDate";
        dtpDate.Format = DateTimePickerFormat.Short;
        dtpDate.Width = 110;
        dtpDate.Margin = new Padding(3, 6, 3, 3);
        btnAppointments.Name = "btnAppointments";
        btnAppointments.Text = "Get Appointments";
        btnAppointments.Width = 130;
        btnAppointments.Height = 30;
        btnAppointments.Click += btnAppointments_Click;
        lblPatient.Text = "Find patient:"; lblPatient.AutoSize = true; lblPatient.Margin = new Padding(20, 9, 3, 3);
        txtPatient.Name = "txtPatient";
        txtPatient.Width = 150;
        txtPatient.Margin = new Padding(3, 6, 3, 3);
        txtPatient.PlaceholderText = "name, phone or ID";
        btnFindPatient.Name = "btnFindPatient";
        btnFindPatient.Text = "Search";
        btnFindPatient.Width = 80;
        btnFindPatient.Height = 30;
        btnFindPatient.Click += btnFindPatient_Click;
        btnEcho.Name = "btnEcho";
        btnEcho.Text = "Test Connection (Echo)";
        btnEcho.Width = 160;
        btnEcho.Height = 30;
        btnEcho.Margin = new Padding(20, 3, 3, 3);
        btnEcho.Click += btnEcho_Click;
        //
        // requestsLayout
        //
        requestsLayout.Name = "requestsLayout";
        requestsLayout.Dock = DockStyle.Fill;
        requestsLayout.WrapContents = false;
        requestsLayout.Controls.Add(lblDate);
        requestsLayout.Controls.Add(dtpDate);
        requestsLayout.Controls.Add(btnAppointments);
        requestsLayout.Controls.Add(lblPatient);
        requestsLayout.Controls.Add(txtPatient);
        requestsLayout.Controls.Add(btnFindPatient);
        requestsLayout.Controls.Add(btnEcho);
        //
        // grpRequests
        //
        grpRequests.Name = "grpRequests";
        grpRequests.Text = "Requests to reception";
        grpRequests.Dock = DockStyle.Top;
        grpRequests.Height = 64;
        grpRequests.Padding = new Padding(8, 4, 8, 4);
        grpRequests.Controls.Add(requestsLayout);
        //
        // gridResults
        //
        gridResults.Name = "gridResults";
        gridResults.Dock = DockStyle.Fill;
        gridResults.ReadOnly = true;
        gridResults.AllowUserToAddRows = false;
        gridResults.AllowUserToDeleteRows = false;
        gridResults.RowHeadersVisible = false;
        gridResults.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        gridResults.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        //
        // lblResultInfo
        //
        lblResultInfo.Name = "lblResultInfo";
        lblResultInfo.Dock = DockStyle.Bottom;
        lblResultInfo.Height = 22;
        lblResultInfo.Text = "No data yet.";
        //
        // grpResults
        //
        grpResults.Name = "grpResults";
        grpResults.Text = "Server response";
        grpResults.Dock = DockStyle.Fill;
        grpResults.Padding = new Padding(8);
        grpResults.Controls.Add(gridResults);
        grpResults.Controls.Add(lblResultInfo);
        //
        // listHistory
        //
        listHistory.Name = "listHistory";
        listHistory.Dock = DockStyle.Fill;
        listHistory.IntegralHeight = false;
        listHistory.HorizontalScrollbar = true;
        //
        // grpHistory
        //
        grpHistory.Name = "grpHistory";
        grpHistory.Text = "Communication history and notices";
        grpHistory.Dock = DockStyle.Fill;
        grpHistory.Padding = new Padding(8);
        grpHistory.Controls.Add(listHistory);
        //
        // body
        //
        body.Name = "body";
        body.Dock = DockStyle.Fill;
        body.ColumnCount = 2;
        body.RowCount = 1;
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58F));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F));
        body.Controls.Add(grpResults, 0, 0);
        body.Controls.Add(grpHistory, 1, 0);
        //
        // bottom (message to reception)
        //
        lblMessage.Text = "Message to reception:"; lblMessage.AutoSize = true; lblMessage.Margin = new Padding(3, 9, 3, 3);
        txtMessage.Name = "txtMessage";
        txtMessage.Width = 480;
        txtMessage.MaxLength = 500;
        txtMessage.Margin = new Padding(3, 6, 3, 3);
        txtMessage.PlaceholderText = "e.g. Patient in room 4 is ready for discharge.";
        btnSend.Name = "btnSend";
        btnSend.Text = "Send";
        btnSend.Width = 90;
        btnSend.Height = 30;
        btnSend.Click += btnSend_Click;
        bottom.Name = "bottom";
        bottom.Dock = DockStyle.Bottom;
        bottom.Height = 44;
        bottom.Padding = new Padding(8, 4, 8, 0);
        bottom.WrapContents = false;
        bottom.Controls.Add(lblMessage);
        bottom.Controls.Add(txtMessage);
        bottom.Controls.Add(btnSend);
        //
        // DepartmentClientForm
        //
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1000, 640);
        MinimumSize = new Size(900, 520);
        Controls.Add(body);
        Controls.Add(bottom);
        Controls.Add(grpRequests);
        Controls.Add(grpConnection);
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Hospital Department Terminal - Client";
        FormClosing += DepartmentClientForm_FormClosing;
    }
}
