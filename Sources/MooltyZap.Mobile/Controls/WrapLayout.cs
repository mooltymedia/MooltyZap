using Microsoft.Maui.Layouts;

namespace MooltyZap.Mobile.Controls;

public sealed class WrapLayout : Layout
{
    public static readonly BindableProperty SpacingProperty = BindableProperty.Create(
        nameof(Spacing), typeof(double), typeof(WrapLayout), 8.0, propertyChanged: (view, _, _) => ((WrapLayout)view).InvalidateMeasure());

    public double Spacing
    {
        get => (double)GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    protected override ILayoutManager CreateLayoutManager() => new WrapLayoutManager(this);
}

public sealed class WrapLayoutManager(WrapLayout layout) : LayoutManager(layout)
{
    private const double Tolerance = 0.5;

    public override Size Measure(double widthConstraint, double heightConstraint)
    {
        var padding = layout.Padding;
        var width = widthConstraint - padding.HorizontalThickness;
        foreach (var child in layout.Where<IView>(IsShown))
        {
            child.Measure(width, double.PositiveInfinity);
        }

        var lines = Split(width);
        var height = lines.Sum(line => line.Height) + (Math.Max(0, lines.Count - 1) * layout.Spacing);
        var widest = lines.Count == 0 ? 0 : lines.Max(line => line.Width);
        var view = (IView)layout;
        var measuredWidth = double.IsInfinity(widthConstraint) ? widest + padding.HorizontalThickness : widthConstraint;
        return new Size(
            ResolveConstraints(widthConstraint, view.Width, measuredWidth, view.MinimumWidth, view.MaximumWidth),
            ResolveConstraints(heightConstraint, view.Height, height + padding.VerticalThickness, view.MinimumHeight, view.MaximumHeight));
    }

    public override Size ArrangeChildren(Rect bounds)
    {
        var padding = layout.Padding;
        var width = bounds.Width - padding.HorizontalThickness;
        var top = bounds.Top + padding.Top;
        foreach (var line in Split(width))
        {
            var left = bounds.Left + padding.Left + ((width - line.Width) / 2);
            foreach (var child in line.Children)
            {
                var size = child.DesiredSize;
                child.Arrange(new Rect(left, top + ((line.Height - size.Height) / 2), size.Width, size.Height));
                left += size.Width + layout.Spacing;
            }

            top += line.Height + layout.Spacing;
        }

        return bounds.Size;
    }

    private static bool IsShown(IView child) => child.Visibility != Visibility.Collapsed;

    private List<Line> Split(double width)
    {
        var lines = new List<Line>();
        foreach (var child in layout.Where<IView>(IsShown))
        {
            var size = child.DesiredSize;
            if (lines.Count == 0 || lines[^1].Width + layout.Spacing + size.Width > width + Tolerance)
            {
                lines.Add(new Line());
            }

            var line = lines[^1];
            line.Width += size.Width + (line.Children.Count == 0 ? 0 : layout.Spacing);
            line.Height = Math.Max(line.Height, size.Height);
            line.Children.Add(child);
        }

        return lines;
    }

    private sealed class Line
    {
        public List<IView> Children { get; } = [];

        public double Width { get; set; }

        public double Height { get; set; }
    }
}
