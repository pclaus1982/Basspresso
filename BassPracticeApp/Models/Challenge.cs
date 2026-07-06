using SQLite;

namespace BassPracticeApp.Models;

/// <summary>
/// A curated, fixed-order bundle of existing exercises (never random) so a full run can be
/// timed and compared against past attempts. Coffee-named, like Freeletics names challenges
/// after gods.
/// </summary>
[Table("Challenges")]
public class Challenge
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed(Unique = true)]
    public string Key { get; set; } = "";

    public string Name { get; set; } = "";

    public string Description { get; set; } = "";

    /// <summary>Ordered Exercise.Key values - always the same set and order for a given challenge.</summary>
    public string ExerciseKeysJson { get; set; } = "[]";
}
