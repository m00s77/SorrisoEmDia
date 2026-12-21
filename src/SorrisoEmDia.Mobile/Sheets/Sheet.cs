using Microsoft.Maui.Controls.Shapes;

namespace SorrisoEmDia.Mobile.Sheets;

/// <summary>
/// A panel that rises from the bottom of the screen, in the app's colours, over a dimmed page.
/// Every question the app asks looks the same this way. Tapping above it, or going back, closes it
/// with the default answer.
/// </summary>
/// <typeparam name="T">The answer. Its default value means "closed without answering".</typeparam>
public abstract class Sheet<T> : ContentPage
{
    private readonly TaskCompletionSource<T?> _answer = new();

    protected Sheet(string title, string? message = null)
    {
        BackgroundColor = Color.FromRgba(0, 0, 0, 0.45);
        Shell.SetPresentationMode(this, PresentationMode.ModalAnimated);

        var heading = new Label { Text = title, Style = Resource<Style>("Section"), Margin = new Thickness(24, 0, 24, 4) };
        SemanticProperties.SetHeadingLevel(heading, SemanticHeadingLevel.Level2);
        Body.Add(heading);
        if (message is not null)
            Body.Add(new Label { Text = message, Style = Resource<Style>("Body"), Margin = new Thickness(24, 4, 24, 8) });

        var panel = new Border
        {
            BackgroundColor = Resource<Color>("GroundDeep"),
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = new CornerRadius(28, 28, 0, 0) },
            Padding = new Thickness(0, 24, 0, 28),
            Content = Body,
        };

        var outside = new BoxView { Color = Colors.Transparent };
        outside.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => Close(default)) });

        var page = new Grid { RowDefinitions = [new RowDefinition(GridLength.Star), new RowDefinition(GridLength.Auto)] };
        page.Add(outside, 0, 0);
        page.Add(panel, 0, 1);
        Content = page;
    }

    /// <summary>What the sheet shows under its title.</summary>
    protected VerticalStackLayout Body { get; } = new() { Spacing = 0 };

    /// <summary>Shows the sheet and waits for the answer.</summary>
    protected async Task<T?> AskAsync(INavigation navigation)
    {
        await navigation.PushModalAsync(this);
        return await _answer.Task;
    }

    protected override bool OnBackButtonPressed()
    {
        Close(default);
        return true;
    }

    protected async void Close(T? answer)
    {
        if (_answer.Task.IsCompleted) return;

        await Navigation.PopModalAsync();
        _answer.TrySetResult(answer);
    }

    /// <summary>A confirm button and a cancel button side by side, as at the foot of every question.</summary>
    protected Grid Buttons(string confirm, Action confirmed, string cancel = "Cancelar")
    {
        var buttons = new Grid { ColumnDefinitions = [new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star)], ColumnSpacing = 12, Margin = new Thickness(24, 16, 24, 0) };
        buttons.Add(new Button { Text = cancel, Style = Resource<Style>("Secondary"), HeightRequest = 52, Command = new Command(() => Close(default)) }, 0);
        buttons.Add(new Button { Text = confirm, Style = Resource<Style>("Primary"), Command = new Command(confirmed) }, 1);
        return buttons;
    }

    protected static TResource Resource<TResource>(string key) => (TResource)Microsoft.Maui.Controls.Application.Current!.Resources[key];
}
