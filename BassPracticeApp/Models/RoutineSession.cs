using SQLite;

namespace BassPracticeApp.Models;

/// <summary>
/// One entry in the practice queue. Sessions are consumed in QueueOrder, not by calendar date -
/// skipping a day never loses a session, it just stays at the front of the queue. IntendedDate is
/// purely informational (lets the UI say "this one was planned for Monday"); it never drives
/// which session counts as "today's".
/// </summary>
[Table("RoutineSessions")]
public class RoutineSession
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    /// <summary>Position in the practice queue. Lower = sooner. Not necessarily contiguous -
    /// promoting a session to the front just assigns it a value below the current minimum.</summary>
    [Indexed]
    public int QueueOrder { get; set; }

    /// <summary>The calendar date this session was generated for - display only.</summary>
    public DateTime IntendedDate { get; set; }

    public int TargetMinutes { get; set; }

    /// <summary>Ordered exercise ids assembled for this session, as a JSON int array.</summary>
    public string ExerciseIdsJson { get; set; } = "[]";

    public DateTime? CompletedAt { get; set; }

    /// <summary>Optional Plan this session belongs to (null for ad-hoc sessions).</summary>
    public int? PlanId { get; set; }

    /// <summary>1-based position within the plan, e.g. "session 7 of 24". 0 for ad-hoc sessions.</summary>
    public int PlanSessionNumber { get; set; }
}
