using BassPracticeApp.Models;
using BassPracticeApp.Services;

namespace BassPracticeApp;

public partial class ProgressPage : ContentPage
{
    private static readonly Color[] Intensity =
    {
        Color.FromArgb("#271F16"), // none
        Color.FromArgb("#4C4128"),
        Color.FromArgb("#7A6330"),
        Color.FromArgb("#A67A34"),
        Color.FromArgb("#C98A3A"), // heaviest
    };

    private readonly DatabaseService _db;

    public ProgressPage(DatabaseService db)
    {
        InitializeComponent();
        _db = db;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        await _db.InitializeAsync();
        var attempts = await _db.Connection.Table<ExerciseAttempt>().ToListAsync();

        LoadStats(attempts);
        LoadCalendar(attempts);
        await LoadLevelsAsync();
    }

    private void LoadStats(List<ExerciseAttempt> attempts)
    {
        var practicedDates = attempts.Select(a => a.AttemptedAt.Date).ToHashSet();
        int streak = 0;
        var day = DateTime.Today;
        while (practicedDates.Contains(day))
        {
            streak++;
            day = day.AddDays(-1);
        }
        StreakStat.Text = streak.ToString();

        var totalSeconds = attempts.Sum(a => a.DurationSeconds);
        var hours = totalSeconds / 3600;
        var minutes = (totalSeconds % 3600) / 60;
        TotalTimeStat.Text = hours > 0 ? $"{hours}h {minutes}m" : $"{minutes}m";

        ExerciseCountStat.Text = attempts.Count.ToString();
    }

    private void LoadCalendar(List<ExerciseAttempt> attempts)
    {
        CalendarRow.Children.Clear();
        var secondsByDay = attempts
            .GroupBy(a => a.AttemptedAt.Date)
            .ToDictionary(g => g.Key, g => g.Sum(a => a.DurationSeconds));

        for (int i = 13; i >= 0; i--)
        {
            var day = DateTime.Today.AddDays(-i);
            var seconds = secondsByDay.GetValueOrDefault(day, 0);
            int bucket = seconds switch
            {
                0 => 0,
                < 300 => 1,
                < 600 => 2,
                < 1200 => 3,
                _ => 4
            };

            var cell = new BoxView
            {
                WidthRequest = 18,
                HeightRequest = 18,
                CornerRadius = 3,
                Color = Intensity[bucket]
            };
            CalendarRow.Children.Add(cell);
        }
    }

    private async Task LoadLevelsAsync()
    {
        var levels = await _db.Connection.Table<CategoryLevel>().ToListAsync();

        LevelsList.ItemsSource = levels
            .Where(l => DisplayHelpers.IsLevelableCategory(l.Category))
            .OrderBy(l => l.Category)
            .Select(l =>
            {
                var (filled, empty) = DisplayHelpers.StarRating(l.Level);
                return new CategoryLevelVm { Category = l.Category, CategoryLabel = DisplayHelpers.CategoryLabel(l.Category), FilledStars = filled, EmptyStars = empty };
            })
            .ToList();
    }
}
