namespace HospitalManagementSystem.Infrastructure;

/// <summary>
/// Application-wide events. The appointment screen raises AppointmentChanged after a change is saved,
/// and the Reception Network Server sends it to the connected department terminals.
/// </summary>
public static class HospitalEvents
{
    /// <summary>Arguments: message text, department name (null when unknown).</summary>
    public static event Action<string, string> AppointmentChanged;

    public static void RaiseAppointmentChanged(string message, string departmentName = null)
        => AppointmentChanged?.Invoke(message, departmentName);
}
