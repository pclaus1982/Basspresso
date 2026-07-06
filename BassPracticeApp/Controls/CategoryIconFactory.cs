using BassPracticeApp.Models;
using Microsoft.Maui.Controls.Shapes;

namespace BassPracticeApp.Controls;

/// <summary>
/// Simple line-art (outline, stroke-only) vector icon per category, built from plain MAUI shapes
/// on a 24x24 virtual grid - no bitmaps, no emoji. Each icon is deliberately abstract/geometric
/// rather than literal, so it reads cleanly at small badge sizes.
/// </summary>
public static class CategoryIconFactory
{
    public static View Build(ExerciseCategory category, double iconSize, Color strokeColor)
    {
        var grid = new Grid
        {
            WidthRequest = iconSize,
            HeightRequest = iconSize,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center
        };
        double S(double v) => v / 24.0 * iconSize;
        double strokeWidth = Math.Max(1.2, iconSize * 0.07);

        void Place(Shape shape, double x, double y, double w, double h)
        {
            shape.Stroke = strokeColor;
            shape.StrokeThickness = strokeWidth;
            if (shape.Fill is null) shape.Fill = Colors.Transparent;
            shape.WidthRequest = S(w);
            shape.HeightRequest = S(h);
            shape.HorizontalOptions = LayoutOptions.Start;
            shape.VerticalOptions = LayoutOptions.Start;
            shape.Margin = new Thickness(S(x), S(y), 0, 0);
            grid.Children.Add(shape);
        }

        Polygon PolygonAt(params (double x, double y)[] points)
        {
            var collection = new PointCollection();
            foreach (var (x, y) in points) collection.Add(new Point(S(x), S(y)));
            return new Polygon { Points = collection, Stroke = strokeColor, StrokeThickness = strokeWidth, Fill = Colors.Transparent };
        }

        Line LineAt(double x1, double y1, double x2, double y2) => new()
        {
            X1 = S(x1), Y1 = S(y1), X2 = S(x2), Y2 = S(y2),
            Stroke = strokeColor, StrokeThickness = strokeWidth
        };

        switch (category)
        {
            case ExerciseCategory.Warmup:
                grid.Children.Add(PolygonAt((12, 2), (18, 10), (16, 18), (12, 22), (8, 18), (6, 10)));
                break;

            case ExerciseCategory.Technique:
                grid.Children.Add(PolygonAt((12, 2), (20, 13), (12, 22), (4, 13)));
                break;

            case ExerciseCategory.Fretboard:
                Place(new Ellipse(), 2, 2, 20, 20);
                Place(new Ellipse(), 7, 7, 10, 10);
                Place(new Ellipse { Fill = strokeColor }, 10.5, 10.5, 3, 3);
                break;

            case ExerciseCategory.Scales:
                Place(new Microsoft.Maui.Controls.Shapes.Rectangle(), 3, 16, 4, 8);
                Place(new Microsoft.Maui.Controls.Shapes.Rectangle(), 10, 10, 4, 14);
                Place(new Microsoft.Maui.Controls.Shapes.Rectangle(), 17, 4, 4, 20);
                break;

            case ExerciseCategory.Arpeggios:
                grid.Children.Add(LineAt(5, 19, 19, 5));
                Place(new Ellipse(), 3, 17, 4, 4);
                Place(new Ellipse(), 10, 11, 4, 4);
                Place(new Ellipse(), 17, 3, 4, 4);
                break;

            case ExerciseCategory.Harmony:
                Place(new Ellipse(), 4, 6, 12, 12);
                Place(new Ellipse(), 10, 6, 12, 12);
                Place(new Ellipse(), 7, 13, 12, 12);
                break;

            case ExerciseCategory.Rhythm:
                grid.Children.Add(PolygonAt((12, 3), (19, 21), (5, 21)));
                grid.Children.Add(LineAt(12, 7, 16, 15));
                Place(new Ellipse(), 14.5, 13.5, 3, 3);
                break;

            default:
                Place(new Ellipse(), 4, 4, 16, 16);
                break;
        }

        return grid;
    }
}
