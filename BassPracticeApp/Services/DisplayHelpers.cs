using BassPracticeApp.Models;

namespace BassPracticeApp.Services;

public static class DisplayHelpers
{
    /// <summary>Warmup isn't a skill you level up at - it's prep. Excluded from level tracking
    /// and the progression review, everywhere that concept surfaces.</summary>
    public static bool IsLevelableCategory(ExerciseCategory category) => category != ExerciseCategory.Warmup;


    public static string CategoryLabel(ExerciseCategory category) => category switch
    {
        ExerciseCategory.Warmup => "Calentamiento",
        ExerciseCategory.Technique => "Técnica",
        ExerciseCategory.Fretboard => "Fretboard",
        ExerciseCategory.Scales => "Escalas",
        ExerciseCategory.Arpeggios => "Arpegios",
        ExerciseCategory.Harmony => "Armonía",
        ExerciseCategory.Rhythm => "Ritmo",
        _ => category.ToString()
    };

    public static string CategoryIcon(ExerciseCategory category) => category switch
    {
        ExerciseCategory.Warmup => "🔥",
        ExerciseCategory.Technique => "🎸",
        ExerciseCategory.Fretboard => "🎯",
        ExerciseCategory.Scales => "🎼",
        ExerciseCategory.Arpeggios => "🎶",
        ExerciseCategory.Harmony => "🎵",
        ExerciseCategory.Rhythm => "🥁",
        _ => "•"
    };

    /// <summary>Distinct accent color per category, so icon badges read apart from each other at
    /// a glance instead of everything sharing the one app accent color.</summary>
    public static string CategoryColorHex(ExerciseCategory category) => category switch
    {
        ExerciseCategory.Warmup => "#E8734A",
        ExerciseCategory.Technique => "#C98A3A",
        ExerciseCategory.Fretboard => "#6F93A8",
        ExerciseCategory.Scales => "#8A6FA8",
        ExerciseCategory.Arpeggios => "#7A9D5E",
        ExerciseCategory.Harmony => "#5E85A8",
        ExerciseCategory.Rhythm => "#A85E7A",
        _ => "#C98A3A"
    };

    /// <summary>Maps a 1-10 CategoryLevel to a 5-star rating (PES-style), rounded to the nearest star.</summary>
    public static (string filled, string empty) StarRating(double level)
    {
        int filled = Math.Clamp((int)Math.Round(level / 2.0), 0, 5);
        return (new string('★', filled), new string('☆', 5 - filled));
    }

    /// <summary>Route name for the runner page that handles this interaction type. Matches the
    /// route names registered via nameof(...) in AppShell.</summary>
    public static string RouteForInteractionType(ExerciseInteractionType type) => type switch
    {
        ExerciseInteractionType.FretboardInteractive => "FretboardExercisePage",
        ExerciseInteractionType.MetronomeGuided => "MetronomeExercisePage",
        ExerciseInteractionType.Quiz => "QuizExercisePage",
        _ => "FretboardExercisePage"
    };

    public static string DurationLabel(int seconds)
    {
        var minutes = seconds / 60.0;
        return minutes >= 1 ? $"{Math.Round(minutes)} min" : $"{seconds} s";
    }
}
