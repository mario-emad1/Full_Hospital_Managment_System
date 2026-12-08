namespace HospitalManagementSystem.Models;

/// <summary>Progress information sent from a background operation to the UI thread with IProgress&lt;T&gt;.</summary>
public sealed record OperationProgress(int Percent, string Message);

/// <summary>Result of a patient CSV import.</summary>
public sealed class PatientImportResult
{
    public int TotalRows { get; set; }
    public int Imported { get; set; }
    public int SkippedDuplicates { get; set; }
    public List<string> RejectedRows { get; } = new();
}

/// <summary>One problem found by the patient data quality scan.</summary>
public sealed class DataQualityIssue
{
    public string Severity { get; init; }
    public string Issue { get; init; }
    public int PatientId { get; init; }
    public string PatientName { get; init; }
    public string Details { get; init; }
}

/// <summary>Result of the patient data quality scan.</summary>
public sealed class DataQualityScanResult
{
    public int PatientsScanned { get; init; }
    public long Comparisons { get; init; }
    public int WorkersUsed { get; init; }
    public List<DataQualityIssue> Issues { get; init; } = new();
}
