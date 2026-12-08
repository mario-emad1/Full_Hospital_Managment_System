using System.Data;
using Microsoft.Data.SqlClient;
using HospitalManagementSystem.Models;

namespace HospitalManagementSystem.Data;

/// <summary>
/// Inserts many patients inside ONE database transaction.
/// If the import is cancelled or fails, Rollback() removes every row of this import.
/// This method is blocking (ADO.NET), so the caller runs it on a worker thread with Task.Run.
/// </summary>
public class PatientImportRepository
{
    /// <param name="validRows">Already validated patients with their CSV line number.</param>
    /// <param name="onRowProcessed">Called after each row (from the worker thread) with the number of rows done.</param>
    public (int Imported, int Duplicates) ImportInTransaction(IReadOnlyList<(int Line, Patient Patient)> validRows,
        Action<int> onRowProcessed, CancellationToken cancellationToken)
    {
        const string existsSql = "SELECT COUNT(*) FROM Patients WHERE FullName=@FullName AND DateOfBirth=@DateOfBirth;";
        const string insertSql = "INSERT INTO Patients(FullName,DateOfBirth,Gender,Phone,Email,Address) VALUES(@FullName,@DateOfBirth,@Gender,@Phone,@Email,@Address);";

        using var connection = DbConnectionFactory.Create();
        SqlTransaction transaction = null;
        try
        {
            connection.Open();
            transaction = connection.BeginTransaction();

            using var exists = new SqlCommand(existsSql, connection, transaction);
            exists.Parameters.Add("@FullName", SqlDbType.NVarChar, 100);
            exists.Parameters.Add("@DateOfBirth", SqlDbType.Date);

            using var insert = new SqlCommand(insertSql, connection, transaction);
            insert.Parameters.Add("@FullName", SqlDbType.NVarChar, 100);
            insert.Parameters.Add("@DateOfBirth", SqlDbType.Date);
            insert.Parameters.Add("@Gender", SqlDbType.NVarChar, 10);
            insert.Parameters.Add("@Phone", SqlDbType.NVarChar, 20);
            insert.Parameters.Add("@Email", SqlDbType.NVarChar, 100);
            insert.Parameters.Add("@Address", SqlDbType.NVarChar, 200);

            int imported = 0, duplicates = 0;
            for (var i = 0; i < validRows.Count; i++)
            {
                // Cooperative cancellation: checked before every row.
                cancellationToken.ThrowIfCancellationRequested();
                var p = validRows[i].Patient;

                exists.Parameters["@FullName"].Value = p.FullName;
                exists.Parameters["@DateOfBirth"].Value = p.DateOfBirth.Date;
                if ((int)exists.ExecuteScalar() > 0)
                {
                    duplicates++;
                }
                else
                {
                    insert.Parameters["@FullName"].Value = p.FullName;
                    insert.Parameters["@DateOfBirth"].Value = p.DateOfBirth.Date;
                    insert.Parameters["@Gender"].Value = p.Gender;
                    insert.Parameters["@Phone"].Value = p.Phone;
                    insert.Parameters["@Email"].Value = (object)p.Email ?? DBNull.Value;
                    insert.Parameters["@Address"].Value = (object)p.Address ?? DBNull.Value;
                    insert.ExecuteNonQuery();
                    imported++;
                }
                onRowProcessed?.Invoke(i + 1);
            }

            transaction.Commit();
            return (imported, duplicates);
        }
        catch (Exception ex) when (ex is OperationCanceledException or SqlException or InvalidOperationException)
        {
            TryRollback(transaction);
            if (ex is SqlException sqlException) throw SqlErrorMapper.Map(sqlException);
            throw;
        }
        finally
        {
            transaction?.Dispose();
        }
    }

    private static void TryRollback(SqlTransaction transaction)
    {
        try { transaction?.Rollback(); }
        catch (Exception ex) when (ex is InvalidOperationException or SqlException)
        {
            // The transaction may already be closed (for example the connection was lost).
            Infrastructure.Logger.Error("Rollback of the patient import failed.", ex);
        }
    }
}
