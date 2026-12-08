namespace HospitalManagementSystem.Forms;

partial class NetworkServerForm
{
    private System.ComponentModel.IContainer components;
    private FlowLayoutPanel top, bottom;
    private TableLayoutPanel body, right;
    private GroupBox grpClients, grpLog, grpMessages;
    private Label lblPort, lblState, lblAddresses, lblNotice;
    private NumericUpDown numPort;
    private Button btnStart, btnStop, btnBroadcast, btnSendSelected, btnClearLog;
    private DataGridView gridClients;
    private ListBox listLog, listMessages;
    private TextBox txtNotice;

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        top = new FlowLayoutPanel();
        bottom = new FlowLayoutPanel();
        body = new TableLayoutPanel();
        right = new TableLayoutPanel();
        grpClients = new GroupBox();
        grpLog = new GroupBox();
        grpMessages = new GroupBox();
        lblPort = new Label();
        lblState = new Label();
        lblAddresses = new Label();
        lblNotice = new Label();
        numPort = new NumericUpDown();
        btnStart = new Button();
        btnStop = new Button();
        btnBroadcast = new Button();
        btnSendSelected = new Button();
        btnClearLog = new Button();
        gridClients = new DataGridView();
        listLog = new ListBox();
        listMessages = new ListBox();
        txtNotice = new TextBox();
        //
        // lblPort
        //
        lblPort.Name = "lblPort";
        lblPort.Text = "TCP port:";
        lblPort.AutoSize = true;
        lblPort.Margin = new Padding(3, 9, 3, 3);
        //
        // numPort
        //
        numPort.Name = "numPort";
        numPort.Minimum = 1024;
        numPort.Maximum = 65535;
        numPort.Value = 5050;
        numPort.Width = 80;
        numPort.Margin = new Padding(3, 6, 10, 3);
        //
        // btnStart
        //
        btnStart.Name = "btnStart";
        btnStart.Text = "Start Server";
        btnStart.Width = 110;
        btnStart.Height = 30;
        btnStart.Click += btnStart_Click;
        //
        // btnStop
        //
        btnStop.Name = "btnStop";
        btnStop.Text = "Stop Server";
        btnStop.Width = 110;
        btnStop.Height = 30;
        btnStop.Enabled = false;
        btnStop.Click += btnStop_Click;
        //
        // lblState
        //
        lblState.Name = "lblState";
        lblState.AutoSize = true;
        lblState.Font = new Font("Segoe UI", 10F, FontStyle.Bold, GraphicsUnit.Point);
        lblState.Margin = new Padding(15, 8, 3, 3);
        lblState.Text = "Server status: Stopped";
        //
        // lblAddresses
        //
        lblAddresses.Name = "lblAddresses";
        lblAddresses.AutoSize = true;
        lblAddresses.Margin = new Padding(15, 10, 3, 3);
        //
        // top
        //
        top.Name = "top";
        top.Dock = DockStyle.Top;
        top.Height = 48;
        top.Padding = new Padding(8, 6, 8, 0);
        top.WrapContents = false;
        top.Controls.Add(lblPort);
        top.Controls.Add(numPort);
        top.Controls.Add(btnStart);
        top.Controls.Add(btnStop);
        top.Controls.Add(lblState);
        top.Controls.Add(lblAddresses);
        //
        // gridClients
        //
        gridClients.Name = "gridClients";
        gridClients.Dock = DockStyle.Fill;
        //
        // grpClients
        //
        grpClients.Name = "grpClients";
        grpClients.Text = "Connected department terminals (0)";
        grpClients.Dock = DockStyle.Fill;
        grpClients.Padding = new Padding(8);
        grpClients.Controls.Add(gridClients);
        //
        // listLog
        //
        listLog.Name = "listLog";
        listLog.Dock = DockStyle.Fill;
        listLog.IntegralHeight = false;
        listLog.HorizontalScrollbar = true;
        listLog.Font = new Font("Consolas", 9F, FontStyle.Regular, GraphicsUnit.Point);
        //
        // grpLog
        //
        grpLog.Name = "grpLog";
        grpLog.Text = "Server activity log";
        grpLog.Dock = DockStyle.Fill;
        grpLog.Padding = new Padding(8);
        grpLog.Controls.Add(listLog);
        //
        // listMessages
        //
        listMessages.Name = "listMessages";
        listMessages.Dock = DockStyle.Fill;
        listMessages.IntegralHeight = false;
        listMessages.HorizontalScrollbar = true;
        //
        // grpMessages
        //
        grpMessages.Name = "grpMessages";
        grpMessages.Text = "Messages from departments";
        grpMessages.Dock = DockStyle.Fill;
        grpMessages.Padding = new Padding(8);
        grpMessages.Controls.Add(listMessages);
        //
        // right
        //
        right.Name = "right";
        right.Dock = DockStyle.Fill;
        right.ColumnCount = 1;
        right.RowCount = 2;
        right.Margin = new Padding(0);
        right.RowStyles.Add(new RowStyle(SizeType.Percent, 62F));
        right.RowStyles.Add(new RowStyle(SizeType.Percent, 38F));
        right.Controls.Add(grpLog, 0, 0);
        right.Controls.Add(grpMessages, 0, 1);
        //
        // body
        //
        body.Name = "body";
        body.Dock = DockStyle.Fill;
        body.ColumnCount = 2;
        body.RowCount = 1;
        body.Padding = new Padding(4);
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        body.Controls.Add(grpClients, 0, 0);
        body.Controls.Add(right, 1, 0);
        //
        // lblNotice
        //
        lblNotice.Name = "lblNotice";
        lblNotice.Text = "Notice to departments:";
        lblNotice.AutoSize = true;
        lblNotice.Margin = new Padding(3, 9, 3, 3);
        //
        // txtNotice
        //
        txtNotice.Name = "txtNotice";
        txtNotice.Width = 330;
        txtNotice.MaxLength = 500;
        txtNotice.Margin = new Padding(3, 6, 3, 3);
        txtNotice.PlaceholderText = "e.g. Dr. Khalid is late today. Please inform waiting patients.";
        //
        // btnBroadcast
        //
        btnBroadcast.Name = "btnBroadcast";
        btnBroadcast.Text = "Broadcast to All";
        btnBroadcast.Width = 125;
        btnBroadcast.Height = 30;
        btnBroadcast.Enabled = false;
        btnBroadcast.Click += btnBroadcast_Click;
        //
        // btnSendSelected
        //
        btnSendSelected.Name = "btnSendSelected";
        btnSendSelected.Text = "Send to Selected";
        btnSendSelected.Width = 125;
        btnSendSelected.Height = 30;
        btnSendSelected.Enabled = false;
        btnSendSelected.Click += btnSendSelected_Click;
        //
        // btnClearLog
        //
        btnClearLog.Name = "btnClearLog";
        btnClearLog.Text = "Clear View";
        btnClearLog.Width = 90;
        btnClearLog.Height = 30;
        btnClearLog.Click += btnClearLog_Click;
        //
        // bottom
        //
        bottom.Name = "bottom";
        bottom.Dock = DockStyle.Bottom;
        bottom.Height = 48;
        bottom.Padding = new Padding(8, 6, 8, 0);
        bottom.WrapContents = false;
        bottom.Controls.Add(lblNotice);
        bottom.Controls.Add(txtNotice);
        bottom.Controls.Add(btnBroadcast);
        bottom.Controls.Add(btnSendSelected);
        bottom.Controls.Add(btnClearLog);
        //
        // NetworkServerForm
        //
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(900, 600);
        Controls.Add(body);
        Controls.Add(bottom);
        Controls.Add(top);
        FormBorderStyle = FormBorderStyle.None;
        Text = "Reception Network Server";
    }
}
