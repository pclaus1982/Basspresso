namespace BassPracticeApp;

public class CategoryLevelVm
{
    public BassPracticeApp.Models.ExerciseCategory Category { get; set; }
    public string CategoryLabel { get; set; } = "";
    public string FilledStars { get; set; } = "";
    public string EmptyStars { get; set; } = "";
}
