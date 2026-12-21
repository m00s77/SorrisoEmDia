using SorrisoEmDia.Mobile.Controls;

namespace SorrisoEmDia.Mobile.Sheets;

/// <summary>Asks for a whole number with a wheel, like the time picker. Answers the number, or null.</summary>
public sealed class NumberSheet : Sheet<int?>
{
    private NumberSheet(string title, string message, string confirm, int minimum, int maximum, int initial) : base(title, message)
    {
        var wheel = new NumberWheel
        {
            Minimum = minimum,
            Maximum = maximum,
            Value = Math.Clamp(initial, minimum, maximum),
            TextColor = Resource<Color>("Ink"),
        };
        SemanticProperties.SetDescription(wheel, title);

        // Android's NumberPicker draws its selection lines from its offset in the parent, so they slide
        // sideways unless it sits at the parent's left edge: a frame of its own width keeps it there.
        Body.Add(new Grid
        {
            WidthRequest = 120,
            HeightRequest = 180,
            HorizontalOptions = LayoutOptions.Center,
            Margin = new Thickness(0, 8),
            Children = { wheel },
        });
        Body.Add(Buttons(confirm, () => Close(wheel.Value)));
    }

    public static Task<int?> ShowAsync(INavigation navigation, string title, string message, string confirm, int minimum, int maximum, int initial) =>
        new NumberSheet(title, message, confirm, minimum, maximum, initial).AskAsync(navigation);
}
