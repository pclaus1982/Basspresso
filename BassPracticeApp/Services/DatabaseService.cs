using System.Text.Json;
using BassPracticeApp.Models;
using SQLite;

namespace BassPracticeApp.Services;

/// <summary>
/// Owns the local SQLite connection, schema creation, and one-time/incremental content seeding
/// from Resources/Raw/Seed/exercises.json. All exercise content is authored by hand in that file
/// - nothing here generates exercises at runtime.
/// </summary>
public class DatabaseService
{
    private readonly SQLiteAsyncConnection _db;
    private bool _initialized;

    public DatabaseService()
    {
        var dbPath = Path.Combine(FileSystem.AppDataDirectory, "bass_practice.db3");
        _db = new SQLiteAsyncConnection(dbPath);
    }

    public async Task InitializeAsync()
    {
        if (_initialized) return;

        await _db.CreateTableAsync<Exercise>();
        await _db.CreateTableAsync<UserProfile>();
        await _db.CreateTableAsync<CategoryLevel>();
        await _db.CreateTableAsync<RoutineSession>();
        await _db.CreateTableAsync<ExerciseAttempt>();
        await _db.CreateTableAsync<Challenge>();
        await _db.CreateTableAsync<ExercisePersonalBest>();
        await _db.CreateTableAsync<ChallengeRun>();
        await _db.CreateTableAsync<Plan>();

        await SeedExercisesAsync();
        await SeedChallengesAsync();
        await SeedPlansAsync();
        await EnsureUserProfileAsync();
        await EnsureCategoryLevelsAsync();

        _initialized = true;
    }

    private async Task SeedExercisesAsync()
    {
        using var stream = await FileSystem.OpenAppPackageFileAsync("Seed/exercises.json");
        using var reader = new StreamReader(stream);
        var json = await reader.ReadToEndAsync();

        var seedItems = JsonSerializer.Deserialize<List<SeedExerciseDto>>(json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();

        foreach (var item in seedItems)
        {
            var existing = await _db.Table<Exercise>().FirstOrDefaultAsync(e => e.Key == item.Key);

            var category = Enum.Parse<ExerciseCategory>(item.Category, ignoreCase: true);
            var interactionType = Enum.Parse<ExerciseInteractionType>(item.InteractionType, ignoreCase: true);
            var patternJson = item.Pattern.GetRawText();

            if (existing is null)
            {
                await _db.InsertAsync(new Exercise
                {
                    Key = item.Key,
                    Name = item.Name,
                    Category = category,
                    InteractionType = interactionType,
                    ObjectiveDifficulty = item.ObjectiveDifficulty,
                    SuggestedDurationSeconds = item.SuggestedDurationSeconds,
                    Instructions = item.Instructions,
                    PatternDataJson = patternJson
                });
            }
            else
            {
                existing.Name = item.Name;
                existing.Category = category;
                existing.InteractionType = interactionType;
                existing.ObjectiveDifficulty = item.ObjectiveDifficulty;
                existing.SuggestedDurationSeconds = item.SuggestedDurationSeconds;
                existing.Instructions = item.Instructions;
                existing.PatternDataJson = patternJson;
                await _db.UpdateAsync(existing);
            }
        }
    }

    private async Task SeedChallengesAsync()
    {
        using var stream = await FileSystem.OpenAppPackageFileAsync("Seed/challenges.json");
        using var reader = new StreamReader(stream);
        var json = await reader.ReadToEndAsync();

        var seedItems = JsonSerializer.Deserialize<List<ChallengeSeedDto>>(json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();

        foreach (var item in seedItems)
        {
            var existing = await _db.Table<Challenge>().FirstOrDefaultAsync(c => c.Key == item.Key);
            var keysJson = JsonSerializer.Serialize(item.ExerciseKeys);

            if (existing is null)
            {
                await _db.InsertAsync(new Challenge
                {
                    Key = item.Key,
                    Name = item.Name,
                    Description = item.Description,
                    ExerciseKeysJson = keysJson
                });
            }
            else
            {
                existing.Name = item.Name;
                existing.Description = item.Description;
                existing.ExerciseKeysJson = keysJson;
                await _db.UpdateAsync(existing);
            }
        }
    }

    private async Task SeedPlansAsync()
    {
        using var stream = await FileSystem.OpenAppPackageFileAsync("Seed/plans.json");
        using var reader = new StreamReader(stream);
        var json = await reader.ReadToEndAsync();

        var seedItems = JsonSerializer.Deserialize<List<PlanSeedDto>>(json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? new();

        foreach (var item in seedItems)
        {
            var existing = await _db.Table<Plan>().FirstOrDefaultAsync(p => p.Key == item.Key);
            var categoriesCsv = string.Join(",", item.IncludedCategories);

            if (existing is null)
            {
                await _db.InsertAsync(new Plan
                {
                    Key = item.Key,
                    Name = item.Name,
                    Goal = item.Goal,
                    TotalSessions = item.TotalSessions,
                    IncludedCategoriesCsv = categoriesCsv
                });
            }
            else
            {
                existing.Name = item.Name;
                existing.Goal = item.Goal;
                existing.TotalSessions = item.TotalSessions;
                existing.IncludedCategoriesCsv = categoriesCsv;
                await _db.UpdateAsync(existing);
            }
        }
    }

    private async Task EnsureUserProfileAsync()
    {
        var existing = await _db.Table<UserProfile>().FirstOrDefaultAsync();
        if (existing is null)
        {
            await _db.InsertAsync(new UserProfile
            {
                DailyMinutesTarget = 20,
                ActiveObjectivesCsv = "",
                CreatedAt = DateTime.UtcNow
            });
        }
    }

    private async Task EnsureCategoryLevelsAsync()
    {
        foreach (var category in Enum.GetValues<ExerciseCategory>().Where(DisplayHelpers.IsLevelableCategory))
        {
            var existing = await _db.Table<CategoryLevel>().FirstOrDefaultAsync(c => c.Category == category);
            if (existing is null)
            {
                await _db.InsertAsync(new CategoryLevel
                {
                    Category = category,
                    Level = 1.0,
                    LastReviewedAt = null,
                    UpdatedAt = DateTime.UtcNow
                });
            }
        }
    }

    public SQLiteAsyncConnection Connection => _db;
}
