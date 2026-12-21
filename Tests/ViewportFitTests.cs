using WindowsISODownloader;

internal static class ViewportFitTests
{
    internal static void Run()
    {
        int checks = 0;
        void Check(bool condition, string detail)
        {
            if (!condition) throw new Exception(detail);
            checks++;
        }
        // Physical pixels converted to DIPs; subtract an allowance for non-client
        // chrome and the Windows taskbar. Both idle and completed-content heights.
        var resolutions = new[] { (1024,768), (1280,720), (1366,768), (1440,900),
            (1600,900), (1920,1080), (2560,1440), (3440,1440), (3840,2160) };
        foreach (var (px, py) in resolutions)
        foreach (double dpi in new[] { 1.0, 1.25, 1.5, 1.75, 2.0, 2.5 })
        foreach (double natural in new[] { 680d, 920d, 1100d })
        {
            double w = px / dpi - 24, h = py / dpi - 64;
            var plan = ViewportFitPlan.Calculate(w, h, _ => natural);
            Check(plan.VisibleWidth <= w + 0.01 && plan.VisibleHeight <= h + 0.01, $"Fit {px}x{py} {dpi:P0} height={natural}");
            Check(plan.Scale > 0 && plan.Scale <= 1, "Uniform down-only scale");
            Check(plan.DesignWidth >= ViewportFitPlan.MinimumDesignWidth, "Desktop template never rearranged");
            Check(Math.Abs(plan.VisibleWidth - w) < 0.3 || plan.DesignWidth >= ViewportFitPlan.MaximumDesignWidth, "Fill the width without overflowing");
        }
        // Continuous drags from left, right, top, and bottom, including extreme
        // aspect ratios and changing content size while downloading/completing.
        foreach (int w in new[]{320,480,720,900,1100,1280,1500,1920,2560,3840})
        foreach (int h in new[]{200,300,450,540,650,720,850,1080,1440})
        foreach (int natural in new[]{680,930})
        {
            int calls = 0;
            var plan = ViewportFitPlan.Calculate(w, h, designWidth =>
            {
                calls++;
                return natural + (designWidth < 1450 ? 34 : 0); // conservative extra wrapping
            });
            Check(plan.VisibleWidth <= w + 0.01 && plan.VisibleHeight <= h + 0.01, $"Drag {w}x{h}");
            Check(calls <= 6, "Bounded, non-oscillating layout");
            Check(plan.DesignHeight >= natural, "Complete content measured");
        }
        var max = ViewportFitPlan.Calculate(1980, 1000, _ => 680);
        Check(max.Scale == 1 && max.DesignWidth == 1980, "Full width at maximized size without magnifying controls");
        var shortWide = ViewportFitPlan.Calculate(1280, 652, _ => 920);
        Check(shortWide.Scale < 1 && shortWide.VisibleHeight <= 652 && Math.Abs(shortWide.VisibleWidth - 1280) < 0.3, "Screenshot-size completed page fits");
        Console.WriteLine($"PASS: {checks} uniform viewport fit / resize / resolution / DPI assertions.");
    }
}
