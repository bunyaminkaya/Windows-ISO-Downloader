using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;

namespace WindowsISODownloader;

public partial class MainWindow
{
    private ToolTip? _productHelp;
    private DispatcherTimer? _resizeSettled;

    private void InitializeViewportBehaviour()
    {
        // Keep the informative product tooltip, but give it a bounded themed
        // surface and a direct source binding (not a popup namescope lookup).
        _productHelp = new ToolTip { MaxWidth = 420, Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom };
        _productHelp.SetBinding(ContentControl.ContentProperty, new Binding(nameof(TextBlock.Text)) { Source = ProductInfoText });
        ProductCombo.ToolTip = _productHelp;
        ToolTipService.SetInitialShowDelay(ProductCombo, 700);
        ToolTipService.SetShowDuration(ProductCombo, 9000);

        _resizeSettled = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(220) };
        _resizeSettled.Tick += (_, _) =>
        {
            _resizeSettled.Stop();
            ToolTipService.SetIsEnabled(ProductCombo, true);
        };
        SizeChanged += (_, _) => CloseTransientSurfaces();
        LocationChanged += (_, _) => CloseTransientSurfaces();
        StateChanged += (_, _) => CloseTransientSurfaces();
        DpiChanged += (_, _) => CloseTransientSurfaces();
        Deactivated += (_, _) => CloseTransientSurfaces();
        Closed += (_, _) => { _resizeSettled.Stop(); if (_productHelp != null) _productHelp.IsOpen = false; };
    }

    private void CloseTransientSurfaces()
    {
        // Native Popup HWNDs cannot remain in their old screen coordinates
        // while the owner is moving or changing size/DPI.
        foreach (var combo in new[] { ProductCombo, VersionCombo, ArchitectureCombo, LanguageCombo, UiLanguageCombo, ThemeCombo })
            if (combo.IsDropDownOpen) combo.IsDropDownOpen = false;
        if (_productHelp?.IsOpen == true) _productHelp.IsOpen = false;
        ToolTipService.SetIsEnabled(ProductCombo, false);
        _resizeSettled?.Stop();
        _resizeSettled?.Start();
    }
}
