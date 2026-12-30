using System.Windows;
using System.Windows.Interop;
using AutoReplyTyper.Services;

namespace AutoReplyTyper.Views;

/// <summary>Shared behaviour of the dialogs: style, size limits, and a title bar in the current theme.</summary>
public class DialogWindow : Window
{
    protected DialogWindow()
    {
        SetResourceReference(StyleProperty, "Dialog");
        WindowStartupLocation = WindowStartupLocation.CenterScreen; // not a dependency property, so not in the style
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        MaxHeight = SystemParameters.WorkArea.Height;
        Native.DwmSetWindowAttribute(new WindowInteropHelper(this).Handle,
            Native.DWMWA_USE_IMMERSIVE_DARK_MODE, App.IsDark ? 1 : 0, sizeof(int));
    }

    protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
    {
        base.OnRenderSizeChanged(sizeInfo);
        // Stay centred when a message makes the dialog taller, so that its buttons do not leave the screen.
        if (IsLoaded) Top -= (sizeInfo.NewSize.Height - sizeInfo.PreviousSize.Height) / 2;
    }
}
