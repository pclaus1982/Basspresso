using SQLite;

namespace BassPracticeApp.Models;

/// <summary>One completed full run of a Challenge, start to finish.</summary>
[Table("ChallengeRuns")]
public class ChallengeRun
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int ChallengeId { get; set; }

    public DateTime CompletedAt { get; set; }

    public int TotalDurationSeconds { get; set; }

    public double OverallPrecision { get; set; }
}
