using SorrisoEmDia.Domain;
using SorrisoEmDia.Mobile.Controls;

namespace SorrisoEmDia.Mobile.Sheets;

/// <summary>
/// Asks how many bags of elastics came, and how many each bag holds, with two wheels side by side.
/// Answers both numbers, or null.
/// </summary>
public sealed class BagsSheet : Sheet<(int Bags, int PerBag)?>
{
    private BagsSheet(string title, string message, string confirm, int perBag) : base(title, message)
    {
        var bags = Wheel(1, ElasticsPlan.MostBags, 1, "Saquetas");
        var each = Wheel(1, ElasticsPlan.MostPerBag, perBag, "Elásticos por saqueta");

        var wheels = new Grid
        {
            ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star)],
            RowDefinitions = [new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Auto)],
            Margin = new Thickness(24, 8),
        };
        wheels.Add(Caption("Saquetas"), 0, 0);
        wheels.Add(Caption("Elásticos por saqueta"), 1, 0);
        wheels.Add(Framed(bags), 0, 1);
        wheels.Add(Framed(each), 1, 1);

        Body.Add(wheels);
        Body.Add(Buttons(confirm, () => Close((bags.Value, each.Value))));
    }

    /// <param name="perBag">The last bag size, so a usual delivery is only a confirmation.</param>
    public static Task<(int Bags, int PerBag)?> ShowAsync(INavigation navigation, string title, string message, string confirm, int perBag) =>
        new BagsSheet(title, message, confirm, perBag).AskAsync(navigation);

    private static NumberWheel Wheel(int minimum, int maximum, int initial, string description)
    {
        var wheel = new NumberWheel
        {
            Minimum = minimum,
            Maximum = maximum,
            Value = Math.Clamp(initial, minimum, maximum),
            TextColor = Resource<Color>("Ink"),
        };
        SemanticProperties.SetDescription(wheel, description);
        return wheel;
    }

    private static Label Caption(string text) => new()
    {
        Text = text,
        Style = Resource<Style>("Caption"),
        FontSize = 15,
        HorizontalTextAlignment = TextAlignment.Center,
    };

    // As in NumberSheet: Android's wheel draws its selection lines from its offset in the parent, so each
    // wheel sits alone in a frame of its own width.
    private static Grid Framed(NumberWheel wheel) => new()
    {
        WidthRequest = 120,
        HeightRequest = 180,
        HorizontalOptions = LayoutOptions.Center,
        Children = { wheel },
    };
}
