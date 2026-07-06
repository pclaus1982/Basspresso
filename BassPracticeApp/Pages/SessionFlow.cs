using BassPracticeApp.Services;

namespace BassPracticeApp;

/// <summary>
/// After an exercise is logged (finished, rated, or skipped), goes straight to the next pending
/// exercise in the same session instead of bouncing back to Today - so a routine plays through
/// exercise by exercise like a single continuous workout. Falls back to Today once nothing is
/// left, or immediately for standalone runs (sessionId 0, e.g. inside a Challenge).
/// </summary>
public static class SessionFlow
{
    public static async Task AdvanceAsync(RoutineEngine routineEngine, int sessionId)
    {
        if (sessionId == 0)
        {
            await Shell.Current.GoToAsync("..");
            return;
        }

        var next = await routineEngine.GetNextPendingExerciseAsync(sessionId);
        if (next is null)
        {
            await Shell.Current.GoToAsync("..");
            return;
        }

        var route = DisplayHelpers.RouteForInteractionType(next.InteractionType);
        await Shell.Current.GoToAsync("..", false);
        await Shell.Current.GoToAsync($"{route}?exerciseId={next.Id}&sessionId={sessionId}");
    }
}
