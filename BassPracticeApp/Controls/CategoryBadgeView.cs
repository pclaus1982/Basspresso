using BassPracticeApp.Models;

namespace BassPracticeApp.Controls;

/// <summary>XAML-friendly wrapper around CategoryBadgeFactory so DataTemplates can bind a
/// Category value directly instead of needing a converter.</summary>
public class CategoryBadgeView : ContentView
{
    public static readonly BindableProperty CategoryProperty = BindableProperty.Create(
        nameof(Category), typeof(ExerciseCategory), typeof(CategoryBadgeView), ExerciseCategory.Technique,
        propertyChanged: (b, _, _) => ((CategoryBadgeView)b).Rebuild());

    public static readonly BindableProperty SizeProperty = BindableProperty.Create(
        nameof(Size), typeof(double), typeof(CategoryBadgeView), 30.0,
        propertyChanged: (b, _, _) => ((CategoryBadgeView)b).Rebuild());

    public ExerciseCategory Category
    {
        get => (ExerciseCategory)GetValue(CategoryProperty);
        set => SetValue(CategoryProperty, value);
    }

    public double Size
    {
        get => (double)GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    public CategoryBadgeView()
    {
        Rebuild();
    }

    private void Rebuild()
    {
        Content = CategoryBadgeFactory.Build(Category, Size);
    }
}
