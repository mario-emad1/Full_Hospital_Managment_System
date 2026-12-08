using System.Globalization;
using System.Text;
using HospitalManagementSystem.Data;
using HospitalManagementSystem.Exceptions;
using HospitalManagementSystem.Models;

namespace HospitalManagementSystem.Services;

/// <summary>
/// Imports patients from a CSV file.
///  1. The file is read with asynchronous I/O (File.ReadAllLinesAsync).
///  2. Parsing, validation and the database transaction run on a worker thread (Task.Run),
///     so the UI thread is never blocked.
///  3. Progress is reported with IProgress&lt;OperationProgress&gt; after each row.
///  4. Cancellation is cooperative (CancellationToken); a cancelled import is rolled back.
/// </summary>
public class PatientImportService
{
    public static readonly string[] Columns = { "FullName", "DateOfBirth", "Gender", "Phone", "Email", "Address" };
    private readonly PatientImportRepository _repository = new();

    public async Task<PatientImportResult> ImportAsync(string path, IProgress<OperationProgress> progress, CancellationToken cancellationToken)
    {
        progress?.Report(new OperationProgress(0, "Reading the file..."));
        string[] lines;
        try
        {
            lines = await File.ReadAllLinesAsync(path, Encoding.UTF8, cancellationToken);
        }
        catch (IOException ex) { throw new AppException("The file could not be read. Close it in other programs and try again.", ex); }
        catch (UnauthorizedAccessException ex) { throw new AppException("You do not have permission to read this file.", ex); }

        return await Task.Run(() => Import(lines, progress, cancellationToken), cancellationToken);
    }

    private PatientImportResult Import(string[] lines, IProgress<OperationProgress> progress, CancellationToken cancellationToken)
    {
        if (lines.Length == 0) throw new AppException("The file is empty.");
        var header = ParseCsvLine(lines[0]);
        if (header.Count < Columns.Length || !Columns.Select((c, i) => string.Equals(header[i].Trim(), c, StringComparison.OrdinalIgnoreCase)).All(x => x))
            throw new AppException("The first line of the file must be: " + string.Join(",", Columns));

        var result = new PatientImportResult();
        var valid = new List<(int Line, Patient Patient)>();

        // Step 1 (0-20 %): parse and validate every row.
        var dataLines = lines.Length - 1;
        for (var i = 1; i < lines.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.IsNullOrWhiteSpace(lines[i])) continue;
            result.TotalRows++;
            var error = TryParsePatient(lines[i], out var patient);
            if (error == null) valid.Add((i + 1, patient));
            else result.RejectedRows.Add($"Line {i + 1}: {error}");
            if (i % 100 == 0 || i == lines.Length - 1)
                progress?.Report(new OperationProgress(i * 20 / Math.Max(1, dataLines), $"Validating rows... {i:N0} of {dataLines:N0}"));
        }

        if (valid.Count == 0)
        {
            progress?.Report(new OperationProgress(100, "No valid rows to import."));
            return result;
        }

        // Step 2 (20-100 %): insert inside one transaction.
        var lastPercent = -1;
        var (imported, duplicates) = _repository.ImportInTransaction(valid, done =>
        {
            var percent = 20 + done * 80 / valid.Count;
            if (percent == lastPercent && done != valid.Count) return; // avoid flooding the UI thread
            lastPercent = percent;
            progress?.Report(new OperationProgress(percent, $"Saving patients... {done:N0} of {valid.Count:N0}"));
        }, cancellationToken);

        result.Imported = imported;
        result.SkippedDuplicates = duplicates;
        return result;
    }

    private static string TryParsePatient(string line, out Patient patient)
    {
        patient = null;
        var f = ParseCsvLine(line);
        if (f.Count < Columns.Length) return $"expected {Columns.Length} values but found {f.Count}.";
        if (!DateTime.TryParseExact(f[1].Trim(), new[] { "yyyy-MM-dd", "yyyy/MM/dd", "dd/MM/yyyy" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out var dob))
            return $"invalid date of birth '{f[1]}' (use yyyy-MM-dd).";

        var candidate = new Patient
        {
            FullName = f[0],
            DateOfBirth = dob,
            Gender = f[2].Trim(),
            Phone = f[3],
            Email = string.IsNullOrWhiteSpace(f[4]) ? null : f[4],
            Address = string.IsNullOrWhiteSpace(f[5]) ? null : f[5]
        };
        try
        {
            PatientService.Validate(candidate); // the same rules as the Patient edit screen
        }
        catch (ValidationException ex)
        {
            return string.Join(" ", ex.Errors.Values);
        }
        if (candidate.FullName.Length > 100) return "full name cannot exceed 100 characters.";
        if (candidate.Phone.Length > 20) return "phone cannot exceed 20 characters.";
        if (candidate.Email?.Length > 100) return "email cannot exceed 100 characters.";
        patient = candidate;
        return null;
    }

    /// <summary>Splits one CSV line. Supports quoted values with commas and doubled quotes ("").</summary>
    public static List<string> ParseCsvLine(string line)
    {
        var values = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;
        for (var i = 0; i < line.Length; i++)
        {
            var ch = line[i];
            if (inQuotes)
            {
                if (ch == '"' && i + 1 < line.Length && line[i + 1] == '"') { current.Append('"'); i++; }
                else if (ch == '"') inQuotes = false;
                else current.Append(ch);
            }
            else if (ch == '"') inQuotes = true;
            else if (ch == ',') { values.Add(current.ToString()); current.Clear(); }
            else current.Append(ch);
        }
        values.Add(current.ToString());
        return values;
    }
}
