using SQLite;

namespace BassPracticeApp.Models;

/// <summary>
/// Best-ever result on a single exercise, updated no matter where the attempt happened - a
/// regular routine or a standalone challenge run. Only exercises with objective precision
/// (FretboardInteractive, Quiz) can set a personal best; MetronomeGuided has no way to measure
/// one automatically.
/// </summary>
[Table("ExercisePersonalBests")]
public class ExercisePersonalBest
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed(Unique = true)]
    public int ExerciseId { get; set; }

    public int BestDurationSeconds { get; set; }

    public double BestPrecision { get; set; }

    public DateTime AchievedAt { get; set; }
}
