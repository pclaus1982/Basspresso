using System.Text.Json;
using BassPracticeApp.Models;

namespace BassPracticeApp.Services;

/// <summary>
/// Maintains a rolling queue of pending practice sessions - never more than
/// <see cref="QueueLookahead"/> generated ahead, so the queue always reflects the user's latest
/// level rather than a plan made stale weeks ago. "Today's session" is simply the oldest pending
/// one; skipping a day leaves it at the front instead of losing it. Each session's exercises are
/// picked by rule: always opens with a warmup, then cycles categories - active objectives and
/// weaker categories first - picking exercises near the user's current level while avoiding
/// repeats from the last week.
/// </summary>
public class RoutineEngine
{
    private const int QueueLookahead = 7;
    private const int RecentDaysToAvoidRepeat = 7;
    private const double LevelWindow = 1.5;

    private readonly DatabaseService _db;

    public RoutineEngine(DatabaseService db)
    {
        _db = db;
    }

    /// <summary>The oldest pending session - what "today" shows - generating one if the queue is empty.</summary>
    public async Task<RoutineSession> GetNextSessionAsync()
    {
        await EnsureQueueFilledAsync();
        var queue = await GetQueueAsync();
        return queue[0];
    }

    /// <summary>The next exercise in this session that doesn't have an attempt logged yet, in the
    /// session's original order. Null once every exercise has been attempted (session is done).</summary>
    public async Task<Exercise?> GetNextPendingExerciseAsync(int sessionId)
    {
        await _db.InitializeAsync();
        var session = await _db.Connection.Table<RoutineSession>().FirstOrDefaultAsync(r => r.Id == sessionId);
        if (session is null) return null;

        var exerciseIds = JsonSerializer.Deserialize<List<int>>(session.ExerciseIdsJson) ?? new();
        var attempts = await _db.Connection.Table<ExerciseAttempt>()
            .Where(a => a.RoutineSessionId == sessionId)
            .ToListAsync();
        var doneIds = attempts.Select(a => a.ExerciseId).ToHashSet();

        var nextId = exerciseIds.FirstOrDefault(id => !doneIds.Contains(id));
        if (nextId == 0) return null;

        return await _db.Connection.Table<Exercise>().FirstOrDefaultAsync(e => e.Id == nextId);
    }

    /// <summary>Up to QueueLookahead pending sessions, oldest (soonest) first.</summary>
    public async Task<List<RoutineSession>> GetQueueAsync()
    {
        await _db.InitializeAsync();
        return await _db.Connection.Table<RoutineSession>()
            .Where(r => r.CompletedAt == null)
            .OrderBy(r => r.QueueOrder)
            .ToListAsync();
    }

    public async Task EnsureQueueFilledAsync()
    {
        await _db.InitializeAsync();
        var pending = await _db.Connection.Table<RoutineSession>()
            .Where(r => r.CompletedAt == null)
            .ToListAsync();

        var allSessions = await _db.Connection.Table<RoutineSession>().ToListAsync();
        int nextOrder = allSessions.Count > 0 ? allSessions.Max(r => r.QueueOrder) + 1 : 0;

        var profile = await _db.Connection.Table<UserProfile>().FirstOrDefaultAsync()
            ?? new UserProfile { DailyMinutesTarget = 20 };

        Plan? activePlan = profile.ActivePlanId is not null
            ? await _db.Connection.Table<Plan>().FirstOrDefaultAsync(p => p.Id == profile.ActivePlanId)
            : null;
        int planSessionsSoFar = activePlan is not null
            ? await _db.Connection.Table<RoutineSession>().CountAsync(r => r.PlanId == activePlan.Id)
            : 0;

        int toCreate = QueueLookahead - pending.Count;
        for (int i = 0; i < toCreate; i++)
        {
            bool tagWithPlan = activePlan is not null && planSessionsSoFar < activePlan.TotalSessions;
            List<ExerciseCategory>? allowedCategories = tagWithPlan
                ? ParseCategories(activePlan!.IncludedCategoriesCsv)
                : null;

            var exerciseIds = await BuildRoutineExerciseIdsAsync(profile, allowedCategories);
            var session = new RoutineSession
            {
                QueueOrder = nextOrder++,
                IntendedDate = DateTime.Today.AddDays(pending.Count + i),
                TargetMinutes = profile.DailyMinutesTarget,
                ExerciseIdsJson = JsonSerializer.Serialize(exerciseIds),
                PlanId = tagWithPlan ? activePlan!.Id : null,
                PlanSessionNumber = tagWithPlan ? ++planSessionsSoFar : 0
            };
            await _db.Connection.InsertAsync(session);
        }
    }

    private static List<ExerciseCategory> ParseCategories(string csv) =>
        csv.Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => Enum.TryParse<ExerciseCategory>(s.Trim(), true, out var c) ? c : (ExerciseCategory?)null)
            .Where(c => c.HasValue)
            .Select(c => c!.Value)
            .ToList();

    /// <summary>Call after logging an attempt. If every exercise in the session now has an
    /// attempt, marks it complete and tops the queue back up.</summary>
    public async Task<bool> MarkCompletedIfDoneAsync(int sessionId)
    {
        await _db.InitializeAsync();
        var session = await _db.Connection.Table<RoutineSession>().FirstOrDefaultAsync(r => r.Id == sessionId);
        if (session is null || session.CompletedAt is not null) return false;

        var exerciseIds = JsonSerializer.Deserialize<List<int>>(session.ExerciseIdsJson) ?? new();
        var attempts = await _db.Connection.Table<ExerciseAttempt>()
            .Where(a => a.RoutineSessionId == sessionId)
            .ToListAsync();
        var attemptedIds = attempts.Select(a => a.ExerciseId).ToHashSet();

        if (!exerciseIds.All(attemptedIds.Contains)) return false;

        session.CompletedAt = DateTime.UtcNow;
        await _db.Connection.UpdateAsync(session);
        await EnsureQueueFilledAsync();
        return true;
    }

    /// <summary>Moves a session to the front of the queue. Everything else keeps its relative
    /// order and simply becomes later - nothing is discarded.</summary>
    public async Task PromoteToFrontAsync(int sessionId)
    {
        await _db.InitializeAsync();
        var pending = await GetQueueAsync();
        if (pending.Count == 0) return;

        var target = pending.FirstOrDefault(r => r.Id == sessionId);
        if (target is null) return;

        int minOrder = pending.Min(r => r.QueueOrder);
        if (target.QueueOrder <= minOrder) return; // already at the front

        target.QueueOrder = minOrder - 1;
        await _db.Connection.UpdateAsync(target);
    }

    private async Task<List<int>> BuildRoutineExerciseIdsAsync(UserProfile profile, List<ExerciseCategory>? allowedCategories)
    {
        var allExercises = await _db.Connection.Table<Exercise>().ToListAsync();
        var levels = await _db.Connection.Table<CategoryLevel>().ToListAsync();
        var levelByCategory = levels.ToDictionary(l => l.Category, l => l.Level);

        var since = DateTime.UtcNow.AddDays(-RecentDaysToAvoidRepeat);
        var recentAttempts = await _db.Connection.Table<ExerciseAttempt>()
            .Where(a => a.AttemptedAt >= since)
            .ToListAsync();
        var recentExerciseIds = recentAttempts.Select(a => a.ExerciseId).ToHashSet();

        var objectives = (profile.ActiveObjectivesCsv ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => Enum.TryParse<ExerciseCategory>(s.Trim(), true, out var c) ? c : (ExerciseCategory?)null)
            .Where(c => c.HasValue)
            .Select(c => c!.Value)
            .ToHashSet();

        var categoryUniverse = allowedCategories ?? Enum.GetValues<ExerciseCategory>().ToList();

        var chosenIds = new List<int>();
        var usedInThisRoutine = new HashSet<int>();
        int remainingSeconds = profile.DailyMinutesTarget * 60;

        // 1. Warmup opens the session, but only when this plan (or ad-hoc mode) actually includes it.
        if (categoryUniverse.Contains(ExerciseCategory.Warmup))
        {
            var warmup = PickExercise(allExercises, ExerciseCategory.Warmup, 1.0, recentExerciseIds, usedInThisRoutine, remainingSeconds);
            if (warmup is not null)
            {
                chosenIds.Add(warmup.Id);
                usedInThisRoutine.Add(warmup.Id);
                remainingSeconds -= warmup.SuggestedDurationSeconds;
            }
        }

        // 2. Remaining categories ordered: active objectives first, then weakest level first.
        var rotation = categoryUniverse
            .Where(c => c != ExerciseCategory.Warmup)
            .OrderByDescending(c => objectives.Contains(c))
            .ThenBy(c => levelByCategory.GetValueOrDefault(c, 1.0))
            .ToList();

        // Keep cycling through the rotation, picking one exercise per pass, until time runs out
        // or nothing more fits.
        bool addedSomethingThisPass;
        do
        {
            addedSomethingThisPass = false;
            foreach (var category in rotation)
            {
                if (remainingSeconds <= 0) break;

                var level = levelByCategory.GetValueOrDefault(category, 1.0);
                var pick = PickExercise(allExercises, category, level, recentExerciseIds, usedInThisRoutine, remainingSeconds);
                if (pick is null) continue;

                chosenIds.Add(pick.Id);
                usedInThisRoutine.Add(pick.Id);
                remainingSeconds -= pick.SuggestedDurationSeconds;
                addedSomethingThisPass = true;
            }
        } while (addedSomethingThisPass && remainingSeconds > 0);

        return chosenIds;
    }

    private static Exercise? PickExercise(
        List<Exercise> all,
        ExerciseCategory category,
        double level,
        HashSet<int> recentExerciseIds,
        HashSet<int> usedInThisRoutine,
        int remainingSeconds)
    {
        var candidates = all
            .Where(e => e.Category == category)
            .Where(e => !usedInThisRoutine.Contains(e.Id))
            .Where(e => e.SuggestedDurationSeconds <= remainingSeconds)
            .ToList();

        if (candidates.Count == 0) return null;

        // Prefer exercises near the user's current level and not done in the last week;
        // fall back to level-closeness alone if everything nearby was recently practiced.
        var freshAndNearLevel = candidates
            .Where(e => !recentExerciseIds.Contains(e.Id) && Math.Abs(e.ObjectiveDifficulty - level) <= LevelWindow)
            .OrderBy(e => Math.Abs(e.ObjectiveDifficulty - level))
            .FirstOrDefault();
        if (freshAndNearLevel is not null) return freshAndNearLevel;

        var nearLevel = candidates
            .OrderBy(e => Math.Abs(e.ObjectiveDifficulty - level))
            .FirstOrDefault();
        return nearLevel;
    }
}
