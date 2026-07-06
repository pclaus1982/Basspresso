using SQLite;

namespace BassPracticeApp.Models;

/// <summary>
/// A single curated exercise. Content is authored by hand (seeded from JSON), never generated
/// at runtime. ObjectiveDifficulty is fixed at authoring time from the difficulty rubric
/// (tempo, fret span, note count, string crossings, rhythmic complexity) - it never changes,
/// unlike a user's dynamic CategoryLevel.
/// </summary>
[Table("Exercises")]
public class Exercise
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    /// <summary>Stable content id from the seed file, e.g. "scale-major-G". Used to detect
    /// new/changed seed entries on reseed without disturbing existing attempt history.</summary>
    [Indexed(Unique = true)]
    public string Key { get; set; } = "";

    public string Name { get; set; } = "";

    public ExerciseCategory Category { get; set; }

    public ExerciseInteractionType InteractionType { get; set; }

    /// <summary>Fixed 1-10 difficulty assigned from the objective rubric at authoring time.</summary>
    public int ObjectiveDifficulty { get; set; }

    public int SuggestedDurationSeconds { get; set; }

    public string Instructions { get; set; } = "";

    /// <summary>Interaction-specific payload (fretboard target positions, metronome pattern/BPM,
    /// quiz question/options) as JSON. Shape depends on InteractionType.</summary>
    public string PatternDataJson { get; set; } = "{}";
}
