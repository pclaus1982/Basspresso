using System.Text.Json;
using BassPracticeApp.Models;

namespace BassPracticeApp.Services;

/// <summary>
/// Resolves curated Challenge bundles to their fixed Exercise sequence, and tracks the two
/// levels of personal best: per-exercise (updated anywhere an attempt happens) and per-challenge
/// full-run (only counts if overall precision clears the threshold, so a fast-but-careless run
/// can't set a record).
/// </summary>
public class ChallengeService
{
    public const double MinPrecisionForRecord = 0.85;

    private readonly DatabaseService _db;

    public ChallengeService(DatabaseService db)
    {
        _db = db;
    }

    public async Task<List<Challenge>> GetChallengesAsync()
    {
        await _db.InitializeAsync();
        return await _db.Connection.Table<Challenge>().ToListAsync();
    }

    public async Task<Challenge?> GetChallengeAsync(int challengeId)
    {
        await _db.InitializeAsync();
        return await _db.Connection.Table<Challenge>().FirstOrDefaultAsync(c => c.Id == challengeId);
    }

    public async Task<List<Exercise>> GetChallengeExercisesAsync(Challenge challenge)
    {
        var keys = JsonSerializer.Deserialize<List<string>>(challenge.ExerciseKeysJson) ?? new();
        var all = await _db.Connection.Table<Exercise>().ToListAsync();
        var byKey = all.ToDictionary(e => e.Key);
        return keys.Where(byKey.ContainsKey).Select(k => byKey[k]).ToList();
    }

    /// <summary>Call after recording any ExerciseAttempt that has objective precision. No-ops for
    /// attempts below the record threshold or without a measurable precision.</summary>
    public async Task UpdatePersonalBestAsync(ExerciseAttempt attempt)
    {
        if (attempt.ObjectivePrecision is null || attempt.ObjectivePrecision < MinPrecisionForRecord)
            return;

        await _db.InitializeAsync();
        var existing = await _db.Connection.Table<ExercisePersonalBest>()
            .FirstOrDefaultAsync(p => p.ExerciseId == attempt.ExerciseId);

        if (existing is null)
        {
            await _db.Connection.InsertAsync(new ExercisePersonalBest
            {
                ExerciseId = attempt.ExerciseId,
                BestDurationSeconds = attempt.DurationSeconds,
                BestPrecision = attempt.ObjectivePrecision.Value,
                AchievedAt = attempt.AttemptedAt
            });
        }
        else if (attempt.DurationSeconds < existing.BestDurationSeconds)
        {
            existing.BestDurationSeconds = attempt.DurationSeconds;
            existing.BestPrecision = attempt.ObjectivePrecision.Value;
            existing.AchievedAt = attempt.AttemptedAt;
            await _db.Connection.UpdateAsync(existing);
        }
    }

    public async Task<ExercisePersonalBest?> GetPersonalBestAsync(int exerciseId)
    {
        await _db.InitializeAsync();
        return await _db.Connection.Table<ExercisePersonalBest>().FirstOrDefaultAsync(p => p.ExerciseId == exerciseId);
    }

    public async Task RecordChallengeRunAsync(int challengeId, int totalDurationSeconds, double overallPrecision)
    {
        await _db.InitializeAsync();
        await _db.Connection.InsertAsync(new ChallengeRun
        {
            ChallengeId = challengeId,
            CompletedAt = DateTime.UtcNow,
            TotalDurationSeconds = totalDurationSeconds,
            OverallPrecision = overallPrecision
        });
    }

    /// <summary>Fastest run whose precision cleared the record threshold, or null if none has yet.</summary>
    public async Task<ChallengeRun?> GetBestRunAsync(int challengeId)
    {
        await _db.InitializeAsync();
        var runs = await _db.Connection.Table<ChallengeRun>()
            .Where(r => r.ChallengeId == challengeId && r.OverallPrecision >= MinPrecisionForRecord)
            .ToListAsync();
        return runs.OrderBy(r => r.TotalDurationSeconds).FirstOrDefault();
    }
}
