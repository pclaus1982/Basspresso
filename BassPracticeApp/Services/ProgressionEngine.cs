using BassPracticeApp.Models;

namespace BassPracticeApp.Services;

/// <summary>
/// Weekly, rule-based level review per category - no black-box ML. Compares the last 7 days of
/// ExerciseAttempts against a threshold and nudges CategoryLevel up, down, or leaves it alone.
/// Objective attempts (FretboardInteractive/Quiz precision) are trusted signal; MetronomeGuided
/// self-ratings are mapped to an equivalent score since there's no way to measure them directly.
/// </summary>
public class ProgressionEngine
{
    private const int ReviewIntervalDays = 7;
    private const int MinAttemptsToReview = 3;
    private const double LevelUpThreshold = 0.8;
    private const double LevelDownThreshold = 0.4;
    private const double LevelStep = 0.5;
    private const double MinLevel = 1.0;
    private const double MaxLevel = 10.0;

    private readonly DatabaseService _db;

    public ProgressionEngine(DatabaseService db)
    {
        _db = db;
    }

    /// <summary>Runs the review for any category whose last review is 7+ days old (or has never
    /// been reviewed but has enough history). Safe to call on every app start.</summary>
    public async Task RunDueReviewsAsync()
    {
        await _db.InitializeAsync();
        var levels = await _db.Connection.Table<CategoryLevel>().ToListAsync();
        var now = DateTime.UtcNow;

        foreach (var level in levels.Where(l => DisplayHelpers.IsLevelableCategory(l.Category)))
        {
            var due = level.LastReviewedAt is null || (now - level.LastReviewedAt.Value).TotalDays >= ReviewIntervalDays;
            if (!due) continue;

            await ReviewCategoryAsync(level, now);
        }
    }

    private async Task ReviewCategoryAsync(CategoryLevel level, DateTime now)
    {
        var since = now.AddDays(-ReviewIntervalDays);
        var attempts = await _db.Connection.Table<ExerciseAttempt>()
            .Where(a => a.AttemptedAt >= since)
            .ToListAsync();

        if (attempts.Count == 0)
        {
            level.LastReviewedAt = now;
            level.UpdatedAt = now;
            await _db.Connection.UpdateAsync(level);
            return;
        }

        var exercises = await _db.Connection.Table<Exercise>()
            .Where(e => e.Category == level.Category)
            .ToListAsync();
        var exerciseIds = exercises.Select(e => e.Id).ToHashSet();

        var categoryAttempts = attempts.Where(a => exerciseIds.Contains(a.ExerciseId)).ToList();
        if (categoryAttempts.Count < MinAttemptsToReview)
        {
            level.LastReviewedAt = now;
            level.UpdatedAt = now;
            await _db.Connection.UpdateAsync(level);
            return;
        }

        var scores = categoryAttempts.Select(ScoreAttempt).ToList();
        var avgScore = scores.Average();

        if (avgScore >= LevelUpThreshold)
            level.Level = Math.Min(MaxLevel, level.Level + LevelStep);
        else if (avgScore <= LevelDownThreshold)
            level.Level = Math.Max(MinLevel, level.Level - LevelStep);
        // else: stays the same - solid but unremarkable performance doesn't move the needle.

        level.LastReviewedAt = now;
        level.UpdatedAt = now;
        await _db.Connection.UpdateAsync(level);
    }

    private static double ScoreAttempt(ExerciseAttempt attempt)
    {
        if (attempt.ObjectivePrecision.HasValue)
            return attempt.ObjectivePrecision.Value;

        return attempt.SelfRating switch
        {
            SelfRating.Easy => 1.0,
            SelfRating.JustRight => 0.7,
            SelfRating.Hard => 0.3,
            _ => 0.5
        };
    }
}
