using SQLite;

namespace BassPracticeApp.Models;

/// <summary>
/// The user's current dynamic skill level (1-10) per category. This is the axis that moves;
/// Exercise.ObjectiveDifficulty never does. The weekly progression engine reads recent
/// ExerciseAttempts and adjusts Level up, down, or leaves it unchanged.
/// </summary>
[Table("CategoryLevels")]
public class CategoryLevel
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed(Unique = true)]
    public ExerciseCategory Category { get; set; }

    public double Level { get; set; } = 1.0;

    public DateTime? LastReviewedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
