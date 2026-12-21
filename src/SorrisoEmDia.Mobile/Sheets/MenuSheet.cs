using SorrisoEmDia.Mobile.ViewModels;

namespace SorrisoEmDia.Mobile.Sheets;

/// <summary>A menu with an icon before each line. Answers the line chosen, or null.</summary>
public sealed class MenuSheet : Sheet<MenuOption>
{
    private MenuSheet(string title, IReadOnlyList<MenuOption> options) : base(title)
    {
        foreach (var option in options)
        {
            if (option.StartsGroup)
                Body.Add(new BoxView { HeightRequest = 1, Color = Resource<Color>("Line"), Opacity = 0.5, Margin = new Thickness(24, 8) });
            Body.Add(Line(option));
        }
    }

    public static Task<MenuOption?> ShowAsync(INavigation navigation, string title, IReadOnlyList<MenuOption> options) =>
        new MenuSheet(title, options).AskAsync(navigation);

    private Grid Line(MenuOption option)
    {
        var line = new Grid
        {
            ColumnDefinitions = [new ColumnDefinition(56), new ColumnDefinition(GridLength.Star)],
            MinimumHeightRequest = 56,
            Padding = new Thickness(16, 0, 24, 0),
        };
        line.Add(new Image { Source = option.Icon, WidthRequest = 24, HeightRequest = 24, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center }, 0);
        line.Add(new Label { Text = option.Text, Style = Resource<Style>("Body"), VerticalOptions = LayoutOptions.Center }, 1);
        line.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => Close(option)) });
        SemanticProperties.SetDescription(line, option.Text);
        return line;
    }
}
