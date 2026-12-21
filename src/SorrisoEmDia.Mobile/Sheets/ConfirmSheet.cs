namespace SorrisoEmDia.Mobile.Sheets;

/// <summary>A yes-or-no question. Answers true only when the user confirms.</summary>
public sealed class ConfirmSheet : Sheet<bool>
{
    private ConfirmSheet(string title, string message, string confirm) : base(title, message) =>
        Body.Add(Buttons(confirm, () => Close(true)));

    public static Task<bool> ShowAsync(INavigation navigation, string title, string message, string confirm = "Confirmar") =>
        new ConfirmSheet(title, message, confirm).AskAsync(navigation);
}
