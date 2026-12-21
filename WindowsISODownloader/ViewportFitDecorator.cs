using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace WindowsISODownloader;

/// <summary>A single uniformly transformed surface; no page scrollbar, no
/// independent horizontal/vertical scale, no resize-driven row rearrangements.</summary>
public sealed class ViewportFitDecorator : Decorator
{
    private ViewportFitPlan _plan;
    private Size _measuredViewport;
    private UIElement? _transformedChild;
    private readonly ScaleTransform _scale = new(1, 1);

    private void MeasureFor(Size viewport)
    {
        if (Child == null) return;
        _plan = ViewportFitPlan.Calculate(viewport.Width, viewport.Height, designWidth =>
        {
            Child.Measure(new Size(designWidth, double.PositiveInfinity));
            return Child.DesiredSize.Height;
        });
        _measuredViewport = viewport;
    }

    protected override Size MeasureOverride(Size constraint)
    {
        if (Child == null) return new Size(0, 0);
        var viewport = new Size(
            double.IsFinite(constraint.Width) ? Math.Max(0, constraint.Width) : 1300,
            double.IsFinite(constraint.Height) ? Math.Max(0, constraint.Height) : 850);
        MeasureFor(viewport);
        // Report the *viewport*, never the larger logical child size. This
        // lets the window shrink without demanding an off-screen area.
        return viewport;
    }

    protected override Size ArrangeOverride(Size arrangeSize)
    {
        if (Child == null) return arrangeSize;
        if (Math.Abs(arrangeSize.Width - _measuredViewport.Width) > 0.1 ||
            Math.Abs(arrangeSize.Height - _measuredViewport.Height) > 0.1)
            MeasureFor(arrangeSize);

        if (!ReferenceEquals(_transformedChild, Child))
        {
            _transformedChild = Child;
            Child.RenderTransformOrigin = new Point(0, 0);
            Child.RenderTransform = _scale;
        }
        if (Math.Abs(_scale.ScaleX - _plan.Scale) > 0.000001)
        {
            _scale.ScaleX = _plan.Scale;
            _scale.ScaleY = _plan.Scale;
        }
        // Keep header at the top and footer immediately after the content.
        // In normal windows the design uses the whole width; on very small
        // or extremely wide windows left-aligned clipping is explicitly avoided.
        Child.Arrange(new Rect(0, 0, _plan.DesignWidth, _plan.DesignHeight));
        return arrangeSize;
    }
}
