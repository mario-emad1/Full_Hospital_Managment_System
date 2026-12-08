namespace HospitalDepartmentClient;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => ShowUnexpectedError(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => ShowUnexpectedError(e.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, e) => { System.Diagnostics.Debug.WriteLine(e.Exception); e.SetObserved(); };
        Application.Run(new DepartmentClientForm());
    }

    private static void ShowUnexpectedError(Exception exception)
    {
        System.Diagnostics.Debug.WriteLine(exception);
        MessageBox.Show("An unexpected error happened: " + exception?.Message, "Department Client", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
