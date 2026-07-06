using BassPracticeApp.Models;

namespace BassPracticeApp.Services;

/// <summary>
/// Starts/stops the active Plan and reports progress. Only one plan can be active at a time.
/// Starting a plan discards untouched pending queue entries (nothing with attempts already
/// logged) so the bias takes effect on the very next sessions rather than after the existing
/// week-ahead buffer drains.
/// </summary>
public class PlanService
{
    private readonly DatabaseService _db;
    private readonly RoutineEngine _routineEngine;

    public PlanService(DatabaseService db, RoutineEngine routineEngine)
    {
        _db = db;
        _routineEngine = routineEngine;
    }

    public async Task<List<Plan>> GetPlansAsync()
    {
        await _db.InitializeAsync();
        return await _db.Connection.Table<Plan>().ToListAsync();
    }

    public async Task<Plan?> GetActivePlanAsync()
    {
        await _db.InitializeAsync();
        var profile = await _db.Connection.Table<UserProfile>().FirstOrDefaultAsync();
        if (profile?.ActivePlanId is null) return null;
        return await _db.Connection.Table<Plan>().FirstOrDefaultAsync(p => p.Id == profile.ActivePlanId);
    }

    /// <summary>Completed sessions logged so far for this plan, out of plan.TotalSessions.</summary>
    public async Task<int> GetCompletedSessionCountAsync(int planId)
    {
        await _db.InitializeAsync();
        return await _db.Connection.Table<RoutineSession>()
            .CountAsync(r => r.PlanId == planId && r.CompletedAt != null);
    }

    public async Task StartPlanAsync(int planId)
    {
        await _db.InitializeAsync();
        var profile = await _db.Connection.Table<UserProfile>().FirstOrDefaultAsync()
            ?? new UserProfile { CreatedAt = DateTime.UtcNow };

        profile.ActivePlanId = planId;
        if (profile.Id == 0)
            await _db.Connection.InsertAsync(profile);
        else
            await _db.Connection.UpdateAsync(profile);

        // Untouched pending sessions (no attempts yet) get regenerated under the new plan bias;
        // anything with progress already logged is left alone.
        var pending = await _db.Connection.Table<RoutineSession>()
            .Where(r => r.CompletedAt == null)
            .ToListAsync();
        foreach (var session in pending)
        {
            var hasAttempts = await _db.Connection.Table<ExerciseAttempt>()
                .CountAsync(a => a.RoutineSessionId == session.Id) > 0;
            if (!hasAttempts)
                await _db.Connection.DeleteAsync(session);
        }

        await _routineEngine.EnsureQueueFilledAsync();
    }

    public async Task StopPlanAsync()
    {
        await _db.InitializeAsync();
        var profile = await _db.Connection.Table<UserProfile>().FirstOrDefaultAsync();
        if (profile is null) return;

        profile.ActivePlanId = null;
        await _db.Connection.UpdateAsync(profile);
    }
}
