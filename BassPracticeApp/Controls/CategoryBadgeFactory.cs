using BassPracticeApp.Models;
using BassPracticeApp.Services;
using Microsoft.Maui.Controls.Shapes;

namespace BassPracticeApp.Controls;

/// <summary>Builds the round, category-colored icon badge used everywhere an exercise's category
/// needs to read at a glance (session bullets, category level rows, etc.) instead of a bare emoji.</summary>
public static class CategoryBadgeFactory
{
    public static Border Build(ExerciseCategory category, double size = 32)
    {
        var color = Color.FromArgb(DisplayHelpers.CategoryColorHex(category));
        return new Border
        {
            WidthRequest = size,
            HeightRequest = size,
            StrokeShape = new RoundRectangle { CornerRadius = size / 2 },
            StrokeThickness = 0,
            BackgroundColor = color.WithAlpha(0.22f),
            Content = CategoryIconFactory.Build(category, size * 0.56, color)
        };
    }
}
