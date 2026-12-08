using System.Diagnostics;
using HospitalManagementSystem.Exceptions;
using HospitalManagementSystem.Infrastructure;
using HospitalManagementSystem.Models;
using HospitalManagementSystem.Services;

namespace HospitalManagementSystem.Forms;

/// <summary>
/// Long-running background operations of the hospital system:
///  1. Create a sample patient CSV file   - runs on a dedicated Thread; GUI updated with InvokeRequired / Invoke.
///  2. Import patients from a CSV file    - async/await + Task.Run + database transaction; Progress&lt;T&gt;.
///  3. Patient data quality scan          - several Task.Run workers sharing results protected by lock.
/// Every operation reports real progress, can be cancelled, and restores the GUI when it ends.
/// The screen is kept alive by the main window, so an operation keeps running while the user
/// works on other screens.
/// </summary>
public partial class DataProcessingForm : Form
{
    private enum Outcome { Completed, Cancelled, Failed }

    private readonly PatientImportService _importService = new();
    private readonly Stopwatch _stopwatch = new();
    private CancellationTokenSource _cts;
    private string _operationName;

    public DataProcessingForm()
    {
        InitializeComponent();
        ApplyRuntimeSettings();
    }

    private void ApplyRuntimeSettings()
    {
        BackColor = Theme.ContentBackground;
        Theme.ApplyGridStyle(gridResults);
        numWorkers.Value = Math.Clamp(Environment.ProcessorCount, 1, 16);
        foreach (var button in new[] { btnCreateSample, btnImport, btnScan })
        {
            button.BackColor = Theme.Primary; button.ForeColor = Color.White; button.FlatStyle = FlatStyle.Flat;
        }
        SetStatus("Ready", Color.DimGray);
        AppendLog($"Screen opened on the UI thread (thread id {Environment.CurrentManagedThreadId}).");
    }

    public bool IsBusy => _cts != null;

    /// <summary>Called by the main window when the application closes.</summary>
    public void CancelRunningOperation() => _cts?.Cancel();

    // ================================================================ 1. sample file on a Thread

    private void btnCreateSample_Click(object sender, EventArgs e)
    {
        if (!CanStart()) return;
        using var dialog = new SaveFileDialog { Filter = "CSV files (*.csv)|*.csv", FileName = "sample-patients.csv" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        var path = dialog.FileName;
        var count = (int)numSampleRows.Value;
        var token = BeginOperation("Create sample file");

        // A dedicated worker thread (Lab 11: creating and starting a Thread).
        var worker = new Thread(() => CreateSampleFileWorker(path, count, token))
        {
            IsBackground = true,           // never keeps the application alive after the window closes
            Name = "SampleCsvWriter"
        };
        worker.Start();
        AppendLog($"Started worker thread '{worker.Name}' (thread id {worker.ManagedThreadId}).");
    }

    /// <summary>Runs on the worker thread. It must NOT touch controls directly.</summary>
    private void CreateSampleFileWorker(string path, int count, CancellationToken token)
    {
        AppendLogSafe($"Writing {count:N0} rows to {Path.GetFileName(path)}...");
        try
        {
            SamplePatientFileGenerator.WriteSampleFile(path, count, written =>
            {
                if (written % 250 == 0 || written == count)
                    UpdateProgressSafe(written * 100 / count, $"Writing row {written:N0} of {count:N0}");
            }, token);
            AppendLogSafe("Sample file finished.");
            RunOnUiThread(() => EndOperation(Outcome.Completed, $"Sample file created with {count:N0} rows: {path}"));
        }
        catch (OperationCanceledException)
        {
            TryDeleteFile(path);
            RunOnUiThread(() => EndOperation(Outcome.Cancelled, "Sample file cancelled. The incomplete file was deleted."));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Logger.Error("Sample file creation failed.", ex);
            RunOnUiThread(() => EndOperation(Outcome.Failed, "The file could not be written: " + ex.Message));
        }
    }

    // ================================================================ 2. CSV import with async/await

    private async void btnImport_Click(object sender, EventArgs e)
    {
        if (!CanStart()) return;
        using var dialog = new OpenFileDialog { Filter = "CSV files (*.csv)|*.csv", Title = "Select a patients CSV file" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        var token = BeginOperation("Import patients");
        gridResults.DataSource = null;
        try
        {
            var result = await _importService.ImportAsync(dialog.FileName, CreateProgress(), token);
            // Back on the UI thread here: controls can be updated directly.
            gridResults.DataSource = result.RejectedRows.Select(r => new { RejectedRow = r }).ToList();
            grpResults.Text = $"Results - {result.RejectedRows.Count} rejected rows";
            AppendLog($"Rows read: {result.TotalRows:N0}. Imported: {result.Imported:N0}. Already existed: {result.SkippedDuplicates:N0}. Rejected: {result.RejectedRows.Count:N0}.");
            EndOperation(Outcome.Completed, $"Import completed: {result.Imported:N0} patients added, {result.SkippedDuplicates:N0} skipped, {result.RejectedRows.Count:N0} rejected.");
        }
        catch (OperationCanceledException)
        {
            EndOperation(Outcome.Cancelled, "Import cancelled. The transaction was rolled back, so no patients were added.");
        }
        catch (AppException ex)
        {
            EndOperation(Outcome.Failed, "Import failed: " + ex.UserMessage + " Nothing was saved.");
        }
        catch (Exception ex)
        {
            Logger.Error("Unexpected patient import failure.", ex);
            EndOperation(Outcome.Failed, "Import failed because of an unexpected error. Nothing was saved. Details are in the log file.");
        }
    }

    // ================================================================ 3. parallel data quality scan

    private async void btnScan_Click(object sender, EventArgs e)
    {
        if (!CanStart()) return;
        var workers = (int)numWorkers.Value;
        var token = BeginOperation("Data quality scan");
        gridResults.DataSource = null;
        AppendLog($"Starting {workers} worker task(s) with Task.Run...");
        try
        {
            var scanner = new DataQualityScanner();
            var result = await scanner.ScanAsync(workers, CreateProgress(), token);
            gridResults.DataSource = result.Issues;
            grpResults.Text = $"Results - {result.Issues.Count} issues found";
            AppendLog($"Scanned {result.PatientsScanned:N0} patients, {result.Comparisons:N0} pair comparisons, {result.WorkersUsed} workers.");
            EndOperation(Outcome.Completed, $"Scan completed: {result.Issues.Count} issues in {result.PatientsScanned:N0} patients.");
        }
        catch (OperationCanceledException)
        {
            EndOperation(Outcome.Cancelled, "Scan cancelled by the user. Partial results were discarded.");
        }
        catch (AppException ex)
        {
            EndOperation(Outcome.Failed, "Scan failed: " + ex.UserMessage);
        }
        catch (Exception ex)
        {
            Logger.Error("Unexpected data quality scan failure.", ex);
            EndOperation(Outcome.Failed, "Scan failed because of an unexpected error. Details are in the log file.");
        }
    }

    // ================================================================ shared operation state (UI thread)

    private void btnCancel_Click(object sender, EventArgs e)
    {
        if (_cts == null || _cts.IsCancellationRequested) return;
        _cts.Cancel(); // cooperative: the worker stops at its next token check
        btnCancel.Enabled = false;
        SetStatus("Cancelling...", Color.DarkOrange);
        AppendLog($"Cancellation requested for '{_operationName}'.");
    }

    private bool CanStart()
    {
        if (!IsBusy) return true;
        MessageService.ShowWarning($"'{_operationName}' is still running. Wait for it to finish or cancel it first.");
        return false;
    }

    private CancellationToken BeginOperation(string name)
    {
        _cts = new CancellationTokenSource();
        _operationName = name;
        btnCreateSample.Enabled = btnImport.Enabled = btnScan.Enabled = false;
        numSampleRows.Enabled = numWorkers.Enabled = false;
        btnCancel.Enabled = true;
        progressBar.Value = 0;
        lblPercent.Text = "0%";
        SetStatus($"Processing - {name}", Theme.Primary);
        AppendLog($"'{name}' started.");
        _stopwatch.Restart();
        elapsedTimer.Start();
        return _cts.Token;
    }

    /// <summary>Restores the GUI after completion, cancellation or failure. UI thread only.</summary>
    private void EndOperation(Outcome outcome, string message)
    {
        if (IsDisposed) return;
        _stopwatch.Stop();
        elapsedTimer.Stop();
        UpdateElapsed();
        _cts?.Dispose();
        _cts = null;

        btnCreateSample.Enabled = btnImport.Enabled = btnScan.Enabled = true;
        numSampleRows.Enabled = numWorkers.Enabled = true;
        btnCancel.Enabled = false;
        if (outcome == Outcome.Completed) { progressBar.Value = 100; lblPercent.Text = "100%"; }

        var color = outcome switch { Outcome.Completed => Color.ForestGreen, Outcome.Cancelled => Color.DarkOrange, _ => Theme.Danger };
        SetStatus(outcome.ToString(), color);
        AppendLog($"{outcome}: {message}");
        if (outcome == Outcome.Failed) MessageService.ShowError(message);
    }

    /// <summary>Progress&lt;T&gt; is created on the UI thread, so its callback always runs on the UI thread.</summary>
    private IProgress<OperationProgress> CreateProgress() => new Progress<OperationProgress>(p =>
    {
        if (IsDisposed || _cts == null || _cts.IsCancellationRequested) return;
        progressBar.Value = Math.Clamp(p.Percent, 0, 100);
        lblPercent.Text = $"{progressBar.Value}%";
        SetStatus($"In Progress - {p.Message}", Theme.Primary);
    });

    private void SetStatus(string text, Color color)
    {
        lblStatus.Text = "Status: " + text;
        lblStatus.ForeColor = color;
    }

    private void elapsedTimer_Tick(object sender, EventArgs e) => UpdateElapsed();
    private void UpdateElapsed() => lblElapsed.Text = $"Elapsed: {_stopwatch.Elapsed:mm\\:ss\\.f}";

    private void AppendLog(string text)
    {
        listLog.Items.Add($"{DateTime.Now:HH:mm:ss} [thread {Environment.CurrentManagedThreadId,2}] {text}");
        if (listLog.Items.Count > 500) listLog.Items.RemoveAt(0);
        listLog.TopIndex = listLog.Items.Count - 1;
    }

    // ================================================================ thread-safe helpers for the worker Thread

    /// <summary>Adds a log line from any thread. The thread id is read on the calling (worker) thread.</summary>
    private void AppendLogSafe(string text)
    {
        var line = $"{DateTime.Now:HH:mm:ss} [thread {Environment.CurrentManagedThreadId,2}] {text}";
        RunOnUiThread(() =>
        {
            listLog.Items.Add(line);
            listLog.TopIndex = listLog.Items.Count - 1;
        });
    }

    private void UpdateProgressSafe(int percent, string message) => RunOnUiThread(() =>
    {
        if (_cts == null || _cts.IsCancellationRequested) return;
        progressBar.Value = Math.Clamp(percent, 0, 100);
        lblPercent.Text = $"{progressBar.Value}%";
        SetStatus($"In Progress - {message}", Theme.Primary);
    });

    /// <summary>
    /// Classic Windows Forms pattern: if the caller is not the UI thread (InvokeRequired),
    /// Invoke() runs the action on the UI thread; otherwise it runs directly.
    /// </summary>
    private void RunOnUiThread(Action action)
    {
        if (IsDisposed || !IsHandleCreated) return;
        if (InvokeRequired)
        {
            try { Invoke(action); }
            catch (Exception ex) when (ex is ObjectDisposedException or InvalidOperationException)
            {
                // The screen was closed while the worker was still running.
                Debug.WriteLine("Skipped a GUI update because the screen is closed: " + ex.Message);
            }
        }
        else
        {
            action();
        }
    }

    private static void TryDeleteFile(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Logger.Error("Could not delete the incomplete sample file.", ex);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _cts?.Cancel(); // stop any running worker; it checks the token and exits
            components?.Dispose();
        }
        base.Dispose(disposing);
    }
}
