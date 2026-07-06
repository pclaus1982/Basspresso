using SQLite;

namespace BassPracticeApp.Models;

/// <summary>
/// One completed exercise. Carries whichever performance signal its InteractionType produces:
/// objective (ObjectivePrecision/ObjectiveAttempts) for FretboardInteractive and Quiz, or
/// subjective (SelfRating) for MetronomeGuided. The progression engine weighs objective signal
/// more heavily since it doesn't depend on the user's own perception.
/// </summary>
[Table("ExerciseAttempts")]
public class ExerciseAttempt
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int RoutineSessionId { get; set; }

    [Indexed]
    public int ExerciseId { get; set; }

    public DateTime AttemptedAt { get; set; }

    public int DurationSeconds { get; set; }

    /// <summary>0-1 accuracy. Null for MetronomeGuided exercises (no automatic validation).</summary>
    public double? ObjectivePrecision { get; set; }

    public int? ObjectiveAttempts { get; set; }

    /// <summary>Null for FretboardInteractive/Quiz (they have objective signal instead).</summary>
    public SelfRating? SelfRating { get; set; }
}
