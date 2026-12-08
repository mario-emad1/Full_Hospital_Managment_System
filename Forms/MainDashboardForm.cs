using HospitalManagementSystem.Infrastructure;
using HospitalManagementSystem.Models;
using HospitalManagementSystem.Network;

namespace HospitalManagementSystem.Forms;

/// <summary>Main application shell with role-aware navigation.</summary>
public partial class MainDashboardForm : Form
{
    private Form _currentScreen;
    // These two screens run long operations / a network server, so they are kept alive
    // while the user visits other screens (they are hidden, not disposed).
    private DataProcessingForm _dataProcessingScreen;
    private NetworkServerForm _networkServerScreen;
    private bool _shutdownDone;

    public MainDashboardForm() { InitializeComponent(); ApplyRuntimeSettings(); ApplyRoleAccess(); Navigate("Dashboard"); }

    /// <summary>Theme colors, header text and navigation wiring that the designer cannot express.</summary>
    private void ApplyRuntimeSettings()
    {
        pnlSidebar.BackColor = Theme.Sidebar;
        pnlContent.BackColor = Theme.ContentBackground;
        foreach (var button in new[] { btnDashboard, btnPatients, btnDoctors, btnDepartments, btnAppointments, btnPatientHistory, btnReports, btnDataProcessing, btnNetworkServer, btnConnection, btnLogout }) button.BackColor = Theme.Sidebar;
        lblHeader.Text = $"Hospital Management System   |   Logged in as: {Session.CurrentUser?.Username} ({Session.CurrentUser?.Role})";
        btnDashboard.Click += (_, _) => Navigate("Dashboard"); btnPatients.Click += (_, _) => Navigate("Patients"); btnDoctors.Click += (_, _) => Navigate("Doctors"); btnDepartments.Click += (_, _) => Navigate("Departments"); btnAppointments.Click += (_, _) => Navigate("Appointments"); btnReports.Click += (_, _) => Navigate("Reports"); btnPatientHistory.Click += (_, _) => Navigate("Patient History");
        btnDataProcessing.Click += (_, _) => Navigate("Data Processing");
        btnNetworkServer.Click += (_, _) => Navigate("Network Server");
        FormClosing += MainDashboardForm_FormClosing;
    }

    private void ApplyRoleAccess()
    {
        var role = Session.CurrentUser?.Role;
        btnReports.Visible = role == AppRoles.Admin;
        btnConnection.Visible = role == AppRoles.Admin;
        btnPatients.Visible = role != AppRoles.Doctor;
        btnPatientHistory.Visible = role != AppRoles.Doctor;
        btnDoctors.Visible = role != AppRoles.Doctor;
        btnDepartments.Visible = role != AppRoles.Doctor;
        btnDataProcessing.Visible = role != AppRoles.Doctor;
        btnNetworkServer.Visible = role != AppRoles.Doctor;
    }

    private void btnConnection_Click(object sender, EventArgs e)
    {
        using var form = new ConnectionSettingsForm();
        form.ShowDialog(this);
    }

    private void btnLogout_Click(object sender, EventArgs e)
    {
        if (!MessageService.Confirm("Are you sure you want to log out?")) return;
        Close(); // FormClosing stops background work and the server, then clears the session
    }

    /// <summary>
    /// Graceful shutdown: cancel background operations and stop the TCP server before the window closes.
    /// The close is postponed, the async shutdown is awaited (UI stays responsive), then Close() is called again.
    /// </summary>
    private async void MainDashboardForm_FormClosing(object sender, FormClosingEventArgs e)
    {
        if (_shutdownDone) return;

        var server = HospitalServer.Instance;
        if (_dataProcessingScreen?.IsBusy == true &&
            !MessageService.Confirm("A background operation is still running. Cancel it and close?"))
        {
            e.Cancel = true;
            return;
        }

        // Background workers stop at their next cancellation check (the import is rolled back).
        _dataProcessingScreen?.CancelRunningOperation();

        if (server.State == ServerState.Stopped)
        {
            _shutdownDone = true;
            Session.Clear();
            return; // nothing asynchronous to wait for: let the window close now
        }

        e.Cancel = true;
        Enabled = false;
        lblHeader.Text = "Closing... stopping the network server and disconnecting clients.";
        try
        {
            await server.StopAsync();
        }
        catch (Exception ex)
        {
            Logger.Error("Error during application shutdown.", ex);
        }
        finally
        {
            _shutdownDone = true;
            Session.Clear();
            BeginInvoke(new Action(Close)); // close again, outside this event handler
        }
    }

    private void Navigate(string title)
    {
        Form screen = title switch
        {
            "Dashboard" => new DashboardHostForm(),
            "Patients" => new PatientForm(),
            "Doctors" => new DoctorForm(Session.CurrentUser?.Role != AppRoles.Admin),
            "Departments" => new DepartmentForm(Session.CurrentUser?.Role != AppRoles.Admin),
            "Appointments" => new AppointmentForm(Session.CurrentUser?.Role == AppRoles.Doctor),
            "Patient History" => new PatientHistoryForm(),
            "Reports" => new ReportsForm(),
            "Data Processing" => _dataProcessingScreen ??= new DataProcessingForm(),
            "Network Server" => _networkServerScreen ??= new NetworkServerForm(),
            _ => null
        };
        if (screen == null)
        {
            lblContent.Text = title + Environment.NewLine + "This feature is not available for the current role.";
            return;
        }
        if (_currentScreen == screen) return;
        if (_currentScreen != null)
        {
            pnlContent.Controls.Remove(_currentScreen);
            if (IsPersistent(_currentScreen)) _currentScreen.Hide();
            else _currentScreen.Dispose();
        }
        pnlContent.Controls.Remove(lblContent);
        screen.TopLevel = false;
        screen.FormBorderStyle = FormBorderStyle.None;
        screen.Dock = DockStyle.Fill;
        pnlContent.Controls.Add(screen);
        screen.BringToFront();
        screen.Show();
        _currentScreen = screen;
    }

    private bool IsPersistent(Form screen) => screen == _dataProcessingScreen || screen == _networkServerScreen;

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        // Persistent screens that are not on the panel are not disposed automatically.
        if (_dataProcessingScreen != null && _dataProcessingScreen != _currentScreen) _dataProcessingScreen.Dispose();
        if (_networkServerScreen != null && _networkServerScreen != _currentScreen) _networkServerScreen.Dispose();
        base.OnFormClosed(e);
    }
}
