using System.Text;

namespace HospitalManagementSystem.Services;

/// <summary>
/// Creates a test CSV file of patients for the import feature.
/// About 3% of the rows have an invalid phone (rejected by the import), and about 2% are
/// near-duplicates of an earlier row (found later by the data quality scan).
/// This method is synchronous; the Data Processing screen runs it on its own Thread.
/// </summary>
public static class SamplePatientFileGenerator
{
    private static readonly string[] MaleNames = { "Ahmed", "Mohamed", "Omar", "Youssef", "Karim", "Mostafa", "Hassan", "Ali", "Tarek", "Khaled", "Mahmoud", "Ibrahim", "Amr", "Hossam", "Sherif" };
    private static readonly string[] FemaleNames = { "Sara", "Mona", "Hana", "Nour", "Laila", "Yasmin", "Salma", "Mariam", "Aya", "Dina", "Rana", "Heba", "Farah", "Reem", "Nada" };
    private static readonly string[] FamilyNames = { "Hassan", "Mahmoud", "Ibrahim", "Saleh", "Fathy", "Nabil", "Adel", "Samir", "Gamal", "Mansour", "Ragab", "Zaki", "Kamel", "Ashraf", "Fouad", "Sabry", "Lotfy", "Hamdy", "Wahba", "Shawky" };
    private static readonly string[] Cities = { "Cairo", "Giza", "Alexandria", "Fayoum", "Mansoura", "Tanta", "Aswan", "Luxor", "Suez", "Ismailia" };

    public static void WriteSampleFile(string path, int count, Action<int> onRowWritten, CancellationToken cancellationToken)
    {
        var random = new Random();
        var written = new List<string[]>();
        using var writer = new StreamWriter(path, false, new UTF8Encoding(false));
        writer.WriteLine(string.Join(",", PatientImportService.Columns));

        for (var i = 0; i < count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            string[] row;
            var roll = random.Next(100);
            if (roll < 2 && written.Count > 0)
                row = MakeNearDuplicate(written[random.Next(written.Count)], random);
            else
                row = MakeRandomPatient(random, invalidPhone: roll is >= 2 and < 5);

            written.Add(row);
            writer.WriteLine(string.Join(",", row.Select(Quote)));
            onRowWritten?.Invoke(i + 1);
        }
    }

    private static string[] MakeRandomPatient(Random random, bool invalidPhone)
    {
        var male = random.Next(2) == 0;
        var first = male ? MaleNames[random.Next(MaleNames.Length)] : FemaleNames[random.Next(FemaleNames.Length)];
        var family = FamilyNames[random.Next(FamilyNames.Length)];
        var second = MaleNames[random.Next(MaleNames.Length)];
        var name = $"{first} {second} {family}";
        var dob = DateTime.Today.AddDays(-random.Next(365, 365 * 85));
        var phone = invalidPhone ? $"01{random.Next(100, 999)}-AB" : $"01{random.Next(0, 3)}{random.Next(10000000, 99999999)}";
        var email = random.Next(4) == 0 ? "" : $"{first}.{family}{random.Next(1, 999)}@mail.com".ToLowerInvariant();
        var address = random.Next(10) == 0 ? "" : Cities[random.Next(Cities.Length)];
        return new[] { name, dob.ToString("yyyy-MM-dd"), male ? "Male" : "Female", phone, email, address };
    }

    /// <summary>Same patient typed again with a small spelling mistake (one letter changed or removed).</summary>
    private static string[] MakeNearDuplicate(string[] original, Random random)
    {
        var name = original[0];
        var pos = random.Next(1, name.Length - 1);
        name = name[pos] == ' ' ? name.Remove(pos - 1, 1) : name.Remove(pos, 1).Insert(pos, name[pos] == 'a' ? "e" : "a");
        var copy = (string[])original.Clone();
        copy[0] = name;
        return copy;
    }

    private static string Quote(string value) => $"\"{(value ?? string.Empty).Replace("\"", "\"\"")}\"";
}
