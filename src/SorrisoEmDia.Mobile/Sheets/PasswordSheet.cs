using SorrisoEmDia.Infrastructure;

namespace SorrisoEmDia.Mobile.Sheets;

/// <summary>Asks for a password, typed twice when it is a new one. Answers the password, or null.</summary>
public sealed class PasswordSheet : Sheet<string>
{
    private PasswordSheet(string title, string message, string confirm, bool isNew) : base(title, message)
    {
        var first = Field(isNew ? "Nova palavra-passe" : "Palavra-passe");
        var second = isNew ? Field("Repetir a palavra-passe") : null;
        var problem = new Label { Style = Resource<Style>("ErrorText"), Margin = new Thickness(24, 4), IsVisible = false };

        Body.Add(first);
        if (second is not null) Body.Add(second);
        Body.Add(problem);
        Body.Add(Buttons(confirm, Confirm));

        // The keyboard covers the buttons: its Enter key goes to the next field, then confirms.
        first.ReturnType = second is null ? ReturnType.Done : ReturnType.Next;
        first.Completed += (_, _) => { if (second is null) Confirm(); else second.Focus(); };
        if (second is not null) second.Completed += (_, _) => Confirm();

        Loaded += (_, _) => first.Focus();

        void Confirm()
        {
            var password = first.Text ?? string.Empty;
            var mistake =
                isNew && password.Length < BackupFile.MinPasswordLength ? $"Use pelo menos {BackupFile.MinPasswordLength} caracteres." :
                second is not null && second.Text != password ? "As duas palavras-passe não são iguais." :
                password.Length == 0 ? "Escreva a palavra-passe." :
                null;

            problem.Text = mistake;
            problem.IsVisible = mistake is not null;
            if (mistake is null) Close(password);
        }
    }

    public static Task<string?> ShowAsync(INavigation navigation, string title, string message, string confirm, bool isNew) =>
        new PasswordSheet(title, message, confirm, isNew).AskAsync(navigation);

    private static Entry Field(string placeholder) => new()
    {
        Placeholder = placeholder,
        IsPassword = true,
        IsSpellCheckEnabled = false,
        IsTextPredictionEnabled = false,
        Style = Resource<Style>("Field"),
        Keyboard = Keyboard.Plain, // The style's keyboard is numeric.
        Margin = new Thickness(24, 4),
    };
}
