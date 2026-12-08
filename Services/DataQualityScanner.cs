using HospitalManagementSystem.Data;
using HospitalManagementSystem.Models;

namespace HospitalManagementSystem.Services;

/// <summary>
/// Patient data quality scan. It checks every patient record and compares every pair of patients
/// to find possible duplicate registrations (similar names with the same date of birth, or the same phone).
/// Comparing every pair is CPU-heavy (n*(n-1)/2 comparisons), so the work is split between several
/// worker tasks started with Task.Run.
///
/// Shared resources between the workers (protected with lock(_sync)):
///  - _issues         : the shared result list
///  - _completedUnits : the shared progress counter
///  - _lastPercent    : the last reported percentage
/// Without the lock, two workers could call List.Add at the same time (lost items or an exception)
/// and the counter could lose increments (wrong progress).
/// </summary>
public class DataQualityScanner
{
    private const double NameSimilarityLimit = 0.85;

    private readonly object _sync = new();
    private readonly List<DataQualityIssue> _issues = new();
    private long _completedUnits;
    private long _totalUnits;
    private int _lastPercent;

    public async Task<DataQualityScanResult> ScanAsync(int workerCount, IProgress<OperationProgress> progress, CancellationToken cancellationToken)
    {
        lock (_sync) { _issues.Clear(); _completedUnits = 0; _lastPercent = -1; }

        progress?.Report(new OperationProgress(0, "Loading patients from the database..."));
        // ADO.NET call is blocking, so it runs on a thread-pool thread.
        var patients = await Task.Run(() => new PatientRepository().GetAll(), cancellationToken);
        var n = patients.Count;
        if (n == 0) return new DataQualityScanResult { WorkersUsed = 0 };

        // Work unit for row i = 1 record check + (n - i - 1) pair comparisons.
        _totalUnits = (long)n * (n + 1) / 2;
        var normalizedNames = patients.Select(p => Normalize(p.FullName)).ToArray();
        var normalizedPhones = patients.Select(p => DigitsOnly(p.Phone)).ToArray();
        workerCount = Math.Clamp(workerCount, 1, Math.Max(1, n));

        progress?.Report(new OperationProgress(0, $"Scanning {n:N0} patients with {workerCount} worker(s)..."));

        // Interleaved split (worker w takes rows w, w+W, w+2W...) gives every worker a similar amount of work.
        var workers = Enumerable.Range(0, workerCount)
            .Select(w => Task.Run(() => Worker(w, workerCount, patients, normalizedNames, normalizedPhones, progress, cancellationToken), cancellationToken))
            .ToArray();
        await Task.WhenAll(workers);

        List<DataQualityIssue> issues;
        lock (_sync) issues = _issues.OrderBy(i => i.Severity == "High" ? 0 : i.Severity == "Medium" ? 1 : 2).ThenBy(i => i.PatientId).ToList();
        return new DataQualityScanResult
        {
            PatientsScanned = n,
            Comparisons = (long)n * (n - 1) / 2,
            WorkersUsed = workerCount,
            Issues = issues
        };
    }

    private void Worker(int workerIndex, int workerCount, List<Patient> patients, string[] names, string[] phones,
        IProgress<OperationProgress> progress, CancellationToken cancellationToken)
    {
        var n = patients.Count;
        for (var i = workerIndex; i < n; i += workerCount)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var found = new List<DataQualityIssue>(); // local list: no lock needed while working
            CheckRecord(patients[i], found);

            for (var j = i + 1; j < n; j++)
            {
                if ((j & 255) == 0) cancellationToken.ThrowIfCancellationRequested();
                ComparePair(patients[i], patients[j], names[i], names[j], phones[i], phones[j], found);
            }

            // Critical section: update the shared list and the shared counter together.
            // Report() is called inside the lock too, so the reports reach the UI in increasing order.
            // (Report only posts a message to the UI thread, so it is fast.)
            lock (_sync)
            {
                _issues.AddRange(found);
                _completedUnits += n - i;
                var percent = (int)(_completedUnits * 100 / _totalUnits);
                if (percent != _lastPercent)
                {
                    _lastPercent = percent;
                    progress?.Report(new OperationProgress(percent, $"Scanning patients... {percent}% done"));
                }
            }
        }
    }

    private static void CheckRecord(Patient p, List<DataQualityIssue> found)
    {
        var phoneError = Validator.Phone(p.Phone);
        if (phoneError != null) found.Add(Issue("High", "Invalid phone", p, $"Phone '{p.Phone}' is not valid."));
        var emailError = Validator.Email(p.Email);
        if (emailError != null) found.Add(Issue("Medium", "Invalid email", p, $"Email '{p.Email}' is not valid."));
        if (p.DateOfBirth.Date > DateTime.Today) found.Add(Issue("High", "Birth date in the future", p, p.DateOfBirth.ToString("yyyy-MM-dd")));
        else if (p.Age > 110) found.Add(Issue("Medium", "Unlikely age", p, $"Age {p.Age} (born {p.DateOfBirth:yyyy-MM-dd})."));
        if (string.IsNullOrWhiteSpace(p.Email) && string.IsNullOrWhiteSpace(p.Address))
            found.Add(Issue("Low", "Missing contact details", p, "No email and no address."));
    }

    private static void ComparePair(Patient a, Patient b, string nameA, string nameB, string phoneA, string phoneB, List<DataQualityIssue> found)
    {
        var samePhone = phoneA.Length > 0 && phoneA == phoneB;
        // Duplicate check first: a duplicate registration usually has the same phone too,
        // and it must be reported as a duplicate, not only as a shared phone.
        if (a.DateOfBirth.Date == b.DateOfBirth.Date)
        {
            var similarity = Similarity(nameA, nameB);
            if (similarity >= NameSimilarityLimit)
            {
                found.Add(Issue("High", "Possible duplicate patient", a,
                    $"Similar to #{b.Id} {b.FullName}, same birth date ({similarity:P0} name match){(samePhone ? ", same phone" : "")}."));
                return;
            }
        }
        if (samePhone)
            found.Add(Issue("Medium", "Shared phone number", a, $"Same phone as #{b.Id} {b.FullName} ({b.Phone})."));
    }

    /// <summary>Name similarity from 0 to 1, based on the Levenshtein edit distance.</summary>
    public static double Similarity(string a, string b)
    {
        if (a.Length == 0 && b.Length == 0) return 1;
        var previous = new int[b.Length + 1];
        var current = new int[b.Length + 1];
        for (var j = 0; j <= b.Length; j++) previous[j] = j;
        for (var i = 1; i <= a.Length; i++)
        {
            current[0] = i;
            for (var j = 1; j <= b.Length; j++)
            {
                var cost = a[i - 1] == b[j - 1] ? 0 : 1;
                current[j] = Math.Min(Math.Min(current[j - 1] + 1, previous[j] + 1), previous[j - 1] + cost);
            }
            (previous, current) = (current, previous);
        }
        return 1.0 - (double)previous[b.Length] / Math.Max(a.Length, b.Length);
    }

    private static DataQualityIssue Issue(string severity, string issue, Patient p, string details)
        => new() { Severity = severity, Issue = issue, PatientId = p.Id, PatientName = p.FullName, Details = details };

    private static string Normalize(string name) => string.Join(' ', (name ?? string.Empty).ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    private static string DigitsOnly(string phone) => new((phone ?? string.Empty).Where(char.IsDigit).ToArray());
}
