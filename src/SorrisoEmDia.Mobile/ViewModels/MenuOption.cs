namespace SorrisoEmDia.Mobile.ViewModels;

/// <summary>One line of a menu the page shows. The view model decides which lines there are.</summary>
/// <param name="Submenu">When set, the page shows these lines instead of running anything.</param>
public sealed record MenuOption(string Text, Func<Task>? Run = null, IReadOnlyList<MenuOption>? Submenu = null);
