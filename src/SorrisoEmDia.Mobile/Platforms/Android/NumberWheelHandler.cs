using Android.Util;
using Android.Views;
using Android.Widget;
using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;
using SorrisoEmDia.Mobile.Controls;

namespace SorrisoEmDia.Mobile;

/// <summary>Draws <see cref="NumberWheel"/> with Android's NumberPicker.</summary>
public sealed class NumberWheelHandler() : ViewHandler<NumberWheel, NumberPicker>(Mapper)
{
    public static readonly PropertyMapper<NumberWheel, NumberWheelHandler> Mapper = new(ViewMapper)
    {
        [nameof(NumberWheel.Minimum)] = (handler, wheel) => handler.PlatformView.MinValue = wheel.Minimum,
        [nameof(NumberWheel.Maximum)] = (handler, wheel) => handler.PlatformView.MaxValue = wheel.Maximum,
        [nameof(NumberWheel.Value)] = (handler, wheel) =>
        {
            if (handler.PlatformView.Value != wheel.Value) handler.PlatformView.Value = wheel.Value;
        },
        [nameof(NumberWheel.TextColor)] = (handler, wheel) =>
        {
            if (OperatingSystem.IsAndroidVersionAtLeast(29)) handler.PlatformView.SetTextColor(wheel.TextColor.ToPlatform());
        },
    };

    protected override NumberPicker CreatePlatformView()
    {
        var wheel = new NumberPicker(Context)
        {
            WrapSelectorWheel = false,
            // Turning only: no keyboard popping up over the wheel.
            DescendantFocusability = DescendantFocusability.BlockDescendants,
        };
        // Large numbers, like the rest of the app's text.
        if (OperatingSystem.IsAndroidVersionAtLeast(29))
            wheel.TextSize = TypedValue.ApplyDimension(ComplexUnitType.Sp, 30, Context.Resources!.DisplayMetrics);

        return wheel;
    }

    /// <summary>
    /// NumberPicker centres its selected number on the width it last measured, and MAUI may have measured it
    /// narrower than the frame it gets: measuring it again at the frame's exact size keeps the number centred.
    /// </summary>
    public override void PlatformArrange(Rect frame)
    {
        var width = (int)Context.ToPixels(frame.Width);
        var height = (int)Context.ToPixels(frame.Height);
        PlatformView.Measure(
            Android.Views.View.MeasureSpec.MakeMeasureSpec(width, MeasureSpecMode.Exactly),
            Android.Views.View.MeasureSpec.MakeMeasureSpec(height, MeasureSpecMode.Exactly));
        base.PlatformArrange(frame);
    }

    protected override void ConnectHandler(NumberPicker platformView)
    {
        base.ConnectHandler(platformView);
        platformView.ValueChanged += OnValueChanged;
    }

    protected override void DisconnectHandler(NumberPicker platformView)
    {
        platformView.ValueChanged -= OnValueChanged;
        base.DisconnectHandler(platformView);
    }

    private void OnValueChanged(object? sender, NumberPicker.ValueChangeEventArgs e) => VirtualView.Value = e.NewVal;
}
