using HospitalManagementSystem.Data;
using HospitalManagementSystem.Models;
using HospitalManagementSystem.Shared;

namespace HospitalManagementSystem.Network;

/// <summary>
/// Answers department requests with data from the hospital database.
/// The repositories use blocking ADO.NET calls, so they run inside Task.Run.
/// </summary>
public class ServerRequestHandler
{
    private const int MaxPatientResults = 50;

    public async Task<NetworkMessage> GetDepartmentsAsync(CancellationToken cancellationToken)
    {
        var departments = await Task.Run(() => new DepartmentRepository().GetAll(), cancellationToken);
        return new NetworkMessage
        {
            Type = MessageTypes.Departments,
            Text = $"{departments.Count} departments",
            Columns = new List<string> { "Department", "Doctors" },
            Rows = departments.Select(d => new[] { d.Name, d.NumberOfDoctors.ToString() }).ToList()
        };
    }

    public async Task<NetworkMessage> GetAppointmentsAsync(string departmentName, string dateText, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(departmentName))
            return Error("Select a department first.");
        if (!DateTime.TryParse(dateText, out var date))
            date = DateTime.Today;

        var appointments = await Task.Run(() =>
        {
            var department = new DepartmentRepository().GetAll()
                .FirstOrDefault(d => string.Equals(d.Name, departmentName.Trim(), StringComparison.OrdinalIgnoreCase));
            if (department == null) return null;
            return new AppointmentRepository().Search(new AppointmentFilter { DepartmentId = department.Id, FromDate = date, ToDate = date });
        }, cancellationToken);

        if (appointments == null)
            return Error($"Department '{departmentName}' was not found.");

        return new NetworkMessage
        {
            Type = MessageTypes.Appointments,
            Text = $"{appointments.Count} appointments for {departmentName} on {date:yyyy-MM-dd}",
            Argument = departmentName,
            Columns = new List<string> { "Id", "Time", "Patient", "Doctor", "Reason", "Status" },
            Rows = appointments.Select(a => new[]
            {
                a.Id.ToString(), $"{a.AppointmentTime:hh\\:mm}", a.PatientName, a.DoctorName, a.Reason, a.Status
            }).ToList()
        };
    }

    public async Task<NetworkMessage> FindPatientAsync(string search, CancellationToken cancellationToken)
    {
        // A patient ID may be one digit ("5"); a name or phone needs at least 2 characters.
        if (string.IsNullOrWhiteSpace(search) || (search.Trim().Length < 2 && !int.TryParse(search.Trim(), out _)))
            return Error("Enter a patient ID, or at least 2 characters of the name or phone.");

        var patients = await Task.Run(() => new PatientRepository().Search(search.Trim(), null), cancellationToken);
        var shown = patients.Take(MaxPatientResults).ToList();
        return new NetworkMessage
        {
            Type = MessageTypes.Patients,
            Text = patients.Count > shown.Count
                ? $"{patients.Count} patients found (first {shown.Count} shown)"
                : $"{patients.Count} patients found",
            Columns = new List<string> { "Id", "Full name", "Gender", "Age", "Phone" },
            Rows = shown.Select(p => new[] { p.Id.ToString(), p.FullName, p.Gender, p.Age.ToString(), p.Phone }).ToList()
        };
    }

    public static NetworkMessage Error(string text) => NetworkMessage.Create(MessageTypes.Error, text, "Reception Server");
}
