namespace WindowsISODownloader;

/// <summary>Preserve the desktop composition, fit both client axes, and expand the
/// design width to use the available window width. All units are WPF DIPs.</summary>
internal readonly record struct ViewportFitPlan(double DesignWidth, double DesignHeight, double Scale)
{
    internal const double MinimumDesignWidth = 1220;
    internal const double MaximumDesignWidth = 8192;
    internal double VisibleWidth => DesignWidth * Scale;
    internal double VisibleHeight => DesignHeight * Scale;

    internal static ViewportFitPlan Calculate(double viewportWidth, double viewportHeight, Func<double, double> naturalHeight)
    {
        if (!double.IsFinite(viewportWidth)) viewportWidth = 1300;
        if (!double.IsFinite(viewportHeight)) viewportHeight = 850;
        double width = Math.Max(1, viewportWidth), height = Math.Max(1, viewportHeight);
        double designWidth = Math.Clamp(width, MinimumDesignWidth, MaximumDesignWidth);
        // Expand the logical width only. A bounded, monotone series of measurements
        // cannot oscillate between breakpoints or between scrollbar states.
        for (int i = 0; i < 6; i++)
        {
            double designHeight = Math.Max(1, naturalHeight(designWidth));
            if (!double.IsFinite(designHeight)) designHeight = 850;
            double scale = Math.Min(1, Math.Min(width / designWidth, height / designHeight));
            double expanded = Math.Clamp(width / scale, MinimumDesignWidth, MaximumDesignWidth);
            if (i == 5 || expanded <= designWidth + 0.25)
                return new(designWidth, designHeight, scale);
            designWidth = expanded;
        }
        throw new InvalidOperationException("Unable to calculate a viewport fit.");
    }
}
