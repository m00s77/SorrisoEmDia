using System.Diagnostics;
using SorrisoEmDia.Infrastructure;
using SorrisoEmDia.Mobile.Sheets;

namespace SorrisoEmDia.Mobile.Services;

/// <summary>What happened, worded for the screen.</summary>
public sealed record BackupOutcome(bool Succeeded, string Message);

/// <summary>
/// The steps of making and restoring a backup, with the questions they ask. Shared by the settings and the
/// setup, where a new phone starts.
/// </summary>
public sealed class BackupFlow(BackupService backups, IBackupFileSaver saver, IFilePicker picker, TimeProvider time)
{
    /// <returns>Null when the user stopped along the way.</returns>
    public async Task<BackupOutcome?> CreateAsync(INavigation navigation)
    {
        var password = await PasswordSheet.ShowAsync(
            navigation,
            "Criar cópia de segurança",
            "Escolha uma palavra-passe. Sem ela, ninguém abre a cópia, nem a app: guarde-a num sítio seguro.",
            "Criar",
            isNew: true);
        if (password is null) return null;

        try
        {
            var backup = await backups.CreateAsync(password);
            var name = $"sorriso-em-dia-{time.GetLocalNow():yyyy-MM-dd}.sorriso";
            if (!await saver.SaveAsync(name, backup)) return null;
            return new BackupOutcome(true, $"Cópia guardada ({Size(backup.Length)}). Guarde também a palavra-passe.");
        }
        catch (BackupException e)
        {
            return new BackupOutcome(false, Message(e.Error));
        }
        catch (Exception e)
        {
            Debug.WriteLine(e);
            return new BackupOutcome(false, "Não foi possível guardar a cópia. Tente outro sítio.");
        }
    }

    /// <param name="replacing">True when there is data on the phone that the backup will replace.</param>
    /// <returns>Null when the user stopped along the way.</returns>
    public async Task<BackupOutcome?> RestoreAsync(INavigation navigation, bool replacing)
    {
        FileResult? picked;
        try
        {
            picked = await picker.PickAsync(new PickOptions { PickerTitle = "Escolha a cópia de segurança" });
        }
        catch (Exception e)
        {
            Debug.WriteLine(e);
            return new BackupOutcome(false, "Não foi possível abrir a escolha de ficheiros.");
        }

        if (picked is null) return null;

        var password = await PasswordSheet.ShowAsync(
            navigation, "Repor cópia de segurança", "Escreva a palavra-passe com que a cópia foi criada.", "Abrir", isNew: false);
        if (password is null) return null;

        if (replacing && !await ConfirmSheet.ShowAsync(
                navigation,
                "Repor cópia de segurança",
                "O tratamento, os contactos e os documentos deste telemóvel passam a ser os da cópia. Os atuais deixam de existir.",
                "Repor"))
            return null;

        try
        {
            await using var stream = await picked.OpenReadAsync();
            using var buffer = new MemoryStream();
            await stream.CopyToAsync(buffer);
            await backups.RestoreAsync(buffer.ToArray(), password);
            return new BackupOutcome(true, "Cópia reposta.");
        }
        catch (BackupException e)
        {
            return new BackupOutcome(false, Message(e.Error));
        }
        catch (Exception e)
        {
            Debug.WriteLine(e);
            return new BackupOutcome(false, "Não foi possível ler a cópia.");
        }
    }

    private static string Message(BackupError error) => error switch
    {
        BackupError.WeakPassword => $"A palavra-passe tem de ter pelo menos {BackupFile.MinPasswordLength} caracteres.",
        BackupError.WrongPassword => "A palavra-passe não abre esta cópia.",
        BackupError.NewerVersion => "Esta cópia foi feita por uma versão mais recente da app. Atualize a app e tente de novo.",
        _ => "Este ficheiro não é uma cópia de segurança do Sorriso em Dia, ou está danificado.",
    };

    private static string Size(long bytes) => bytes < 1024 * 1024
        ? $"{Math.Max(1, bytes / 1024)} KB"
        : $"{bytes / (1024.0 * 1024):0.0} MB".Replace('.', ',');
}
