namespace HospitalManagementSystem.Forms;

partial class DataProcessingForm
{
    private System.ComponentModel.IContainer components;
    private TableLayoutPanel top;
    private GroupBox grpImport, grpScan, grpResults, grpLog;
    private FlowLayoutPanel importButtons, scanButtons, statusBar;
    private Label lblSampleRows, lblWorkers, lblImportHelp, lblScanHelp, lblStatus, lblPercent, lblElapsed;
    private NumericUpDown numSampleRows, numWorkers;
    private Button btnCreateSample, btnImport, btnScan, btnCancel;
    private ProgressBar progressBar;
    private SplitContainer split;
    private DataGridView gridResults;
    private ListBox listLog;
    private System.Windows.Forms.Timer elapsedTimer;

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        top = new TableLayoutPanel();
        grpImport = new GroupBox();
        grpScan = new GroupBox();
        grpResults = new GroupBox();
        grpLog = new GroupBox();
        importButtons = new FlowLayoutPanel();
        scanButtons = new FlowLayoutPanel();
        statusBar = new FlowLayoutPanel();
        lblSampleRows = new Label();
        lblWorkers = new Label();
        lblImportHelp = new Label();
        lblScanHelp = new Label();
        lblStatus = new Label();
        lblPercent = new Label();
        lblElapsed = new Label();
        numSampleRows = new NumericUpDown();
        numWorkers = new NumericUpDown();
        btnCreateSample = new Button();
        btnImport = new Button();
        btnScan = new Button();
        btnCancel = new Button();
        progressBar = new ProgressBar();
        split = new SplitContainer();
        gridResults = new DataGridView();
        listLog = new ListBox();
        elapsedTimer = new System.Windows.Forms.Timer(components);
        ((System.ComponentModel.ISupportInitialize)split).BeginInit();
        split.Panel1.SuspendLayout();
        split.Panel2.SuspendLayout();
        split.SuspendLayout();
        //
        // lblImportHelp
        //
        lblImportHelp.Name = "lblImportHelp";
        lblImportHelp.Dock = DockStyle.Top;
        lblImportHelp.Height = 50;
        lblImportHelp.Text = "Add many patients from a CSV file in one database transaction. Cancel = nothing is saved. Patient screens wait until the import ends.";
        //
        // lblSampleRows
        //
        lblSampleRows.Name = "lblSampleRows";
        lblSampleRows.Text = "Rows:";
        lblSampleRows.AutoSize = true;
        lblSampleRows.Margin = new Padding(3, 9, 0, 3);
        //
        // numSampleRows
        //
        numSampleRows.Name = "numSampleRows";
        numSampleRows.Minimum = 10;
        numSampleRows.Maximum = 50000;
        numSampleRows.Increment = 500;
        numSampleRows.Value = 2000;
        numSampleRows.Width = 70;
        numSampleRows.Margin = new Padding(3, 6, 3, 3);
        //
        // btnCreateSample
        //
        btnCreateSample.Name = "btnCreateSample";
        btnCreateSample.Text = "Create Sample CSV...";
        btnCreateSample.Width = 140;
        btnCreateSample.Height = 30;
        btnCreateSample.Click += btnCreateSample_Click;
        //
        // btnImport
        //
        btnImport.Name = "btnImport";
        btnImport.Text = "Import Patients CSV...";
        btnImport.Width = 150;
        btnImport.Height = 30;
        btnImport.Click += btnImport_Click;
        //
        // importButtons
        //
        importButtons.Name = "importButtons";
        importButtons.Dock = DockStyle.Fill;
        importButtons.WrapContents = false;
        importButtons.Controls.Add(lblSampleRows);
        importButtons.Controls.Add(numSampleRows);
        importButtons.Controls.Add(btnCreateSample);
        importButtons.Controls.Add(btnImport);
        //
        // grpImport
        //
        grpImport.Name = "grpImport";
        grpImport.Text = "1. Import patients (Thread + Task.Run + transaction)";
        grpImport.Dock = DockStyle.Fill;
        grpImport.Padding = new Padding(8);
        grpImport.Controls.Add(importButtons);
        grpImport.Controls.Add(lblImportHelp);
        //
        // lblScanHelp
        //
        lblScanHelp.Name = "lblScanHelp";
        lblScanHelp.Dock = DockStyle.Top;
        lblScanHelp.Height = 50;
        lblScanHelp.Text = "Check all patient records and compare every pair to find possible duplicates. Runs on parallel workers.";
        //
        // lblWorkers
        //
        lblWorkers.Name = "lblWorkers";
        lblWorkers.Text = "Workers:";
        lblWorkers.AutoSize = true;
        lblWorkers.Margin = new Padding(3, 9, 0, 3);
        //
        // numWorkers
        //
        numWorkers.Name = "numWorkers";
        numWorkers.Minimum = 1;
        numWorkers.Maximum = 16;
        numWorkers.Value = 4;
        numWorkers.Width = 50;
        numWorkers.Margin = new Padding(3, 6, 3, 3);
        //
        // btnScan
        //
        btnScan.Name = "btnScan";
        btnScan.Text = "Start Data Quality Scan";
        btnScan.Width = 165;
        btnScan.Height = 30;
        btnScan.Click += btnScan_Click;
        //
        // scanButtons
        //
        scanButtons.Name = "scanButtons";
        scanButtons.Dock = DockStyle.Fill;
        scanButtons.WrapContents = false;
        scanButtons.Controls.Add(lblWorkers);
        scanButtons.Controls.Add(numWorkers);
        scanButtons.Controls.Add(btnScan);
        //
        // grpScan
        //
        grpScan.Name = "grpScan";
        grpScan.Text = "2. Patient data quality scan (parallel tasks + lock)";
        grpScan.Dock = DockStyle.Fill;
        grpScan.Padding = new Padding(8);
        grpScan.Controls.Add(scanButtons);
        grpScan.Controls.Add(lblScanHelp);
        //
        // top
        //
        top.Name = "top";
        top.Dock = DockStyle.Top;
        top.Height = 126;
        top.ColumnCount = 2;
        top.RowCount = 1;
        top.Padding = new Padding(4);
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        top.Controls.Add(grpImport, 0, 0);
        top.Controls.Add(grpScan, 1, 0);
        //
        // btnCancel
        //
        btnCancel.Name = "btnCancel";
        btnCancel.Text = "Cancel Operation";
        btnCancel.Width = 130;
        btnCancel.Height = 30;
        btnCancel.Enabled = false;
        btnCancel.Click += btnCancel_Click;
        //
        // progressBar
        //
        progressBar.Name = "progressBar";
        progressBar.Width = 260;
        progressBar.Height = 24;
        progressBar.Margin = new Padding(8, 6, 3, 3);
        //
        // lblPercent
        //
        lblPercent.Name = "lblPercent";
        lblPercent.AutoSize = true;
        lblPercent.Text = "0%";
        lblPercent.Margin = new Padding(3, 9, 3, 3);
        //
        // lblStatus
        //
        lblStatus.Name = "lblStatus";
        lblStatus.AutoSize = true;
        lblStatus.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold, GraphicsUnit.Point);
        lblStatus.Text = "Status: Ready";
        lblStatus.Margin = new Padding(10, 9, 3, 3);
        //
        // lblElapsed
        //
        lblElapsed.Name = "lblElapsed";
        lblElapsed.AutoSize = true;
        lblElapsed.Margin = new Padding(10, 9, 3, 3);
        //
        // statusBar
        //
        statusBar.Name = "statusBar";
        statusBar.Dock = DockStyle.Top;
        statusBar.Height = 42;
        statusBar.Padding = new Padding(8, 4, 8, 0);
        statusBar.WrapContents = false;
        statusBar.Controls.Add(btnCancel);
        statusBar.Controls.Add(progressBar);
        statusBar.Controls.Add(lblPercent);
        statusBar.Controls.Add(lblStatus);
        statusBar.Controls.Add(lblElapsed);
        //
        // gridResults
        //
        gridResults.Name = "gridResults";
        gridResults.Dock = DockStyle.Fill;
        //
        // grpResults
        //
        grpResults.Name = "grpResults";
        grpResults.Text = "Results";
        grpResults.Dock = DockStyle.Fill;
        grpResults.Padding = new Padding(8);
        grpResults.Controls.Add(gridResults);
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
        grpLog.Text = "Activity log (thread id shown for each line)";
        grpLog.Dock = DockStyle.Fill;
        grpLog.Padding = new Padding(8);
        grpLog.Controls.Add(listLog);
        //
        // split
        //
        split.Name = "split";
        split.Dock = DockStyle.Fill;
        split.Orientation = Orientation.Horizontal;
        split.Panel1.Controls.Add(grpResults);
        split.Panel2.Controls.Add(grpLog);
        split.SplitterDistance = 260;
        //
        // elapsedTimer
        //
        elapsedTimer.Interval = 200;
        elapsedTimer.Tick += elapsedTimer_Tick;
        //
        // DataProcessingForm
        //
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(900, 600);
        Controls.Add(split);
        Controls.Add(statusBar);
        Controls.Add(top);
        FormBorderStyle = FormBorderStyle.None;
        Text = "Data Processing";
        split.Panel1.ResumeLayout(false);
        split.Panel2.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)split).EndInit();
        split.ResumeLayout(false);
    }
}
