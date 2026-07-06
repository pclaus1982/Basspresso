using SQLite;

namespace BassPracticeApp.Models;

/// <summary>
/// A named, finite training arc (like Freeletics' training plans) - a goal and a fixed session
/// count, but the exercises within each session stay dynamic (picked by RoutineEngine same as
/// always). A plan only biases which categories the queue draws from while it's active.
/// </summary>
[Table("Plans")]
public class Plan
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed(Unique = true)]
    public string Key { get; set; } = "";

    public string Name { get; set; } = "";

    public string Goal { get; set; } = "";

    public int TotalSessions { get; set; }

    /// <summary>Comma-separated ExerciseCategory names this plan draws from exclusively.</summary>
    public string IncludedCategoriesCsv { get; set; } = "";
}
