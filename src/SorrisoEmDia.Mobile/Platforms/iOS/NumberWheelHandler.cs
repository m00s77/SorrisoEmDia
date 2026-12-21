using Microsoft.Maui.Handlers;
using Microsoft.Maui.Platform;
using SorrisoEmDia.Mobile.Controls;
using UIKit;

namespace SorrisoEmDia.Mobile;

/// <summary>Draws <see cref="NumberWheel"/> with iOS's own picker wheel.</summary>
public sealed class NumberWheelHandler() : ViewHandler<NumberWheel, UIPickerView>(Mapper)
{
    public static readonly PropertyMapper<NumberWheel, NumberWheelHandler> Mapper = new(ViewMapper)
    {
        [nameof(NumberWheel.Minimum)] = (handler, _) => handler.Reload(),
        [nameof(NumberWheel.Maximum)] = (handler, _) => handler.Reload(),
        [nameof(NumberWheel.TextColor)] = (handler, _) => handler.Reload(),
        [nameof(NumberWheel.Value)] = (handler, wheel) => handler.Select(wheel.Value),
    };

    protected override UIPickerView CreatePlatformView() => new() { Model = new Numbers(this) };

    private void Reload()
    {
        PlatformView.ReloadAllComponents();
        Select(VirtualView.Value);
    }

    private void Select(int value)
    {
        var row = Math.Clamp(value - VirtualView.Minimum, 0, Math.Max(0, VirtualView.Maximum - VirtualView.Minimum));
        if (PlatformView.SelectedRowInComponent(0) != row) PlatformView.Select(row, 0, animated: false);
    }

    private sealed class Numbers(NumberWheelHandler handler) : UIPickerViewModel
    {
        private NumberWheel Wheel => handler.VirtualView;

        public override nint GetComponentCount(UIPickerView pickerView) => 1;

        public override nint GetRowsInComponent(UIPickerView pickerView, nint component) =>
            Math.Max(0, Wheel.Maximum - Wheel.Minimum + 1);

        public override nfloat GetRowHeight(UIPickerView pickerView, nint component) => 48;

        public override UIView GetView(UIPickerView pickerView, nint row, nint component, UIView? view) => new UILabel
        {
            Text = (Wheel.Minimum + (int)row).ToString(),
            TextAlignment = UITextAlignment.Center,
            TextColor = Wheel.TextColor.ToPlatform(),
            // Large numbers, like the rest of the app's text.
            Font = UIFont.SystemFontOfSize(30),
        };

        public override void Selected(UIPickerView pickerView, nint row, nint component) =>
            Wheel.Value = Wheel.Minimum + (int)row;
    }
}
