namespace SorrisoEmDia.Mobile.ViewModels;

/// <summary>One line of a menu the page shows. The view model decides which lines there are.</summary>
/// <param name="Icon">An image in Resources/Images, shown before the text.</param>
/// <param name="StartsGroup">Draws a line above this one, to set it apart from the lines before.</param>
public sealed record MenuOption(string Text, string Icon, Func<Task> Run, bool StartsGroup = false);
