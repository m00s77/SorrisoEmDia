using System.Text;
using SorrisoEmDia.Application;
using SorrisoEmDia.Domain;
using SorrisoEmDia.Infrastructure;
using SorrisoEmDia.Mobile.Reminders;
using SorrisoEmDia.Mobile.Services;
using UserNotifications;

namespace SorrisoEmDia.Mobile;

/// <summary>
/// Checks, inside the iPhone simulator, the parts that only iOS can prove: the encrypted database's native
/// library, the Keychain, backups and local notifications. Runs only when .github/workflows/ios.yml starts the
/// app with SORRISO_SMOKE_TEST=1, on throwaway files, and writes what it found to Documents/smoke-test.txt.
/// </summary>
internal static class SmokeTest
{
    public static bool Requested => Environment.GetEnvironmentVariable("SORRISO_SMOKE_TEST") == "1";

    public static async Task RunAsync()
    {
        var report = new StringBuilder();
        var folder = Path.Combine(FileSystem.CacheDirectory, "smoke-test");
        try
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
            Directory.CreateDirectory(folder);

            var details = new ContactDetails(
                new UserProfile("Teste Simulador", "910 000 000", "teste@example.com"),
                new ClinicContact("Clínica de Teste", "Rua do Teste 1", "Dra. Teste", "210 000 000", "clinica@example.com"));

            // Keychain: the real provider, as the app uses it.
            await using var database = new EncryptedDatabase(Path.Combine(folder, "a.db3"), new SecureStorageKeyProvider(SecureStorage.Default));
            await new SqliteContactsRepository(database).SaveAsync(details);
            Check(report, "encrypted database and Keychain", await new SqliteContactsRepository(database).LoadAsync() == details);
            Check(report, "file is encrypted", !File.ReadAllText(Path.Combine(folder, "a.db3"), Encoding.Latin1).Contains("Teste Simulador"));

            var backup = await new BackupService(database).CreateAsync("palavra-de-teste");
            await using var other = new EncryptedDatabase(Path.Combine(folder, "b.db3"), new MemoryKey());
            await new BackupService(other).RestoreAsync(backup, "palavra-de-teste");
            Check(report, "backup restored", await new SqliteContactsRepository(other).LoadAsync() == details);

            var scheduler = new IosNotificationScheduler();
            var at = DateTime.Now.AddDays(1);
            await scheduler.ReplaceAllAsync([new PlannedNotification(at, new Alert(AlertKind.AlignerChangeDue, DateOnly.FromDateTime(at), DateOnly.FromDateTime(at)))], at.AddDays(1));
            // The simulator starts without permission: then nothing is planned, and nothing fails.
            var allowed = await new IosNotificationPermission().IsAllowedAsync();
            var pending = await UNUserNotificationCenter.Current.GetPendingNotificationRequestsAsync();
            Check(report, allowed ? "notification planned" : "no permission: nothing planned, no error", pending.Length == (allowed ? 1 : 0));
            UNUserNotificationCenter.Current.RemoveAllPendingNotificationRequests();

            Check(report, "calendar file", CalendarFile.For(at, TimeSpan.FromHours(1), "Consulta", "Clínica").Contains("BEGIN:VEVENT"));

            report.AppendLine(report.ToString().Contains("FAIL") ? "RESULT: FAIL" : "RESULT: PASS");
        }
        catch (Exception e)
        {
            report.AppendLine($"ERROR: {e}").AppendLine("RESULT: FAIL");
        }
        finally
        {
            try { Directory.Delete(folder, recursive: true); } catch (IOException) { }
        }

        await File.WriteAllTextAsync(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "smoke-test.txt"), report.ToString());
    }

    private static void Check(StringBuilder report, string what, bool passed) =>
        report.AppendLine($"{(passed ? "PASS" : "FAIL")}: {what}");

    private sealed class MemoryKey : IDatabaseKeyProvider
    {
        private byte[] _key = System.Security.Cryptography.RandomNumberGenerator.GetBytes(32);

        public Task<byte[]> GetOrCreateKeyAsync(CancellationToken cancellationToken = default) => Task.FromResult(_key);

        public Task ReplaceKeyAsync(byte[] key, CancellationToken cancellationToken = default)
        {
            _key = key;
            return Task.CompletedTask;
        }
    }
}
