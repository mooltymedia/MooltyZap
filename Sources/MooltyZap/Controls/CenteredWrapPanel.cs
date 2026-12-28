using System.Windows;
using System.Windows.Controls;

namespace MooltyZap.Controls;

public sealed class CenteredWrapPanel : Panel
{
    public double Spacing { get; set; } = 10;

    protected override Size MeasureOverride(Size availableSize)
    {
        foreach (UIElement child in InternalChildren)
        {
            child.Measure(new Size(availableSize.Width, double.PositiveInfinity));
        }

        var lines = BreakLines(availableSize.Width);
        return new Size(lines.Count == 0 ? 0 : lines.Max(line => line.Width), HeightOf(lines));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var lines = BreakLines(finalSize.Width);
        var top = Math.Max(0, (finalSize.Height - HeightOf(lines)) / 2);

        foreach (var line in lines)
        {
            var left = Math.Max(0, (finalSize.Width - line.Width) / 2);
            foreach (var child in line.Children)
            {
                child.Arrange(new Rect(left, top, child.DesiredSize.Width, line.Height));
                left += child.DesiredSize.Width + Spacing;
            }

            top += line.Height + Spacing;
        }

        return finalSize;
    }

    private double HeightOf(List<Line> lines) => lines.Sum(line => line.Height) + (Spacing * Math.Max(0, lines.Count - 1));

    private List<Line> BreakLines(double width)
    {
        var lines = new List<Line>();
        foreach (UIElement child in InternalChildren)
        {
            if (child.Visibility == Visibility.Collapsed)
            {
                continue;
            }

            if (lines.Count == 0 || lines[^1].Width + Spacing + child.DesiredSize.Width > width + 0.1)
            {
                lines.Add(new Line { Width = child.DesiredSize.Width });
            }
            else
            {
                lines[^1].Width += Spacing + child.DesiredSize.Width;
            }

            lines[^1].Height = Math.Max(lines[^1].Height, child.DesiredSize.Height);
            lines[^1].Children.Add(child);
        }

        return lines;
    }

    private sealed class Line
    {
        public List<UIElement> Children { get; } = [];

        public double Width { get; set; }

        public double Height { get; set; }
    }
}
