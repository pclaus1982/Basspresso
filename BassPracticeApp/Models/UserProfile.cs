using SQLite;

namespace BassPracticeApp.Models;

/// <summary>Single-row table: this app has exactly one local user profile.</summary>
[Table("UserProfile")]
public class UserProfile
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    public string Name { get; set; } = "";

    public bool OnboardingCompleted { get; set; }

    public int DailyMinutesTarget { get; set; } = 20;

    /// <summary>Comma-separated ExerciseCategory names the user is currently prioritizing.</summary>
    public string ActiveObjectivesCsv { get; set; } = "";

    /// <summary>Comma-separated System.DayOfWeek ints (0=Sunday..6=Saturday) the user plans to
    /// practice. Defaults to every day.</summary>
    public string ActiveDaysCsv { get; set; } = "0,1,2,3,4,5,6";

    /// <summary>The Plan currently biasing queue generation, if any.</summary>
    public int? ActivePlanId { get; set; }

    public DateTime CreatedAt { get; set; }
}
