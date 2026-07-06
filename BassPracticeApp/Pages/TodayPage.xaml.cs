using System.Text.Json;
using BassPracticeApp.Models;
using BassPracticeApp.Services;
using Microsoft.Maui.Controls.Shapes;

namespace BassPracticeApp;

public partial class TodayPage : ContentPage
{
    private static readonly Color Accent = Color.FromArgb("#C98A3A");
    private static readonly Color AccentDim = Color.FromArgb("#332E2013");
    private static readonly Color Surface2 = Color.FromArgb("#271F16");
    private static readonly Color BorderColor = Color.FromArgb("#3A2F22");
    private static readonly Color TextColor = Color.FromArgb("#EFE8DB");
    private static readonly Color TextMuted = Color.FromArgb("#A89A84");
    private static readonly Color Transparent = Color.FromArgb("#00000000");
    private static readonly Color Good = Color.FromArgb("#7A9D5E");

    private static readonly TimeSpan MinLoadingVisible = TimeSpan.FromMilliseconds(450);

    private static readonly Dictionary<DayOfWeek, string> DayLetters = new()
    {
        [DayOfWeek.Sunday] = "D",
        [DayOfWeek.Monday] = "L",
        [DayOfWeek.Tuesday] = "M",
        [DayOfWeek.Wednesday] = "M",
        [DayOfWeek.Thursday] = "J",
        [DayOfWeek.Friday] = "V",
        [DayOfWeek.Saturday] = "S",
    };

    private readonly DatabaseService _db;
    private readonly RoutineEngine _routineEngine;
    private readonly ProgressionEngine _progressionEngine;
    private readonly PlanService _planService;

    private RoutineSession? _session;
    private List<Exercise> _exercises = new();
    private HashSet<int> _completedIds = new();
    private Dictionary<int, Exercise> _byId = new();
    private readonly List<(DateTime Date, RoutineSession? Session)> _weekDays = new();
    private int _previewIndex;
    private bool _forcePractice;

    public TodayPage(DatabaseService db, RoutineEngine routineEngine, ProgressionEngine progressionEngine, PlanService planService)
    {
        InitializeComponent();
        _db = db;
        _routineEngine = routineEngine;
        _progressionEngine = progressionEngine;
        _planService = planService;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _previewIndex = 0;
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        LoadingOverlay.IsVisible = true;
        var started = DateTime.UtcNow;

        await LoadCoreAsync();

        var elapsed = DateTime.UtcNow - started;
        if (elapsed < MinLoadingVisible)
            await Task.Delay(MinLoadingVisible - elapsed);

        LoadingOverlay.IsVisible = false;
    }

    private async Task LoadCoreAsync()
    {
        await _db.InitializeAsync();

        var profile = await _db.Connection.Table<UserProfile>().FirstOrDefaultAsync();
        if (profile is null || !profile.OnboardingCompleted)
        {
            await Shell.Current.GoToAsync(nameof(OnboardingPage));
            return;
        }

        var activeDays = ParseActiveDays(profile.ActiveDaysCsv);

        var todayAttempts = await _db.Connection.Table<ExerciseAttempt>()
            .Where(a => a.AttemptedAt >= DateTime.Today)
            .ToListAsync();
        bool alreadyPracticedToday = todayAttempts.Count > 0;

        await _progressionEngine.RunDueReviewsAsync();
        await _routineEngine.EnsureQueueFilledAsync();
        var queue = await _routineEngine.GetQueueAsync();

        var allExercises = await _db.Connection.Table<Exercise>().ToListAsync();
        _byId = allExercises.ToDictionary(e => e.Id);

        BuildWeekDays(queue, activeDays, _forcePractice || alreadyPracticedToday);
        BuildWeekStripUI();

        _session = _weekDays[0].Session;
        if (_session is not null)
        {
            var exerciseIds = JsonSerializer.Deserialize<List<int>>(_session.ExerciseIdsJson) ?? new();
            _exercises = exerciseIds.Where(_byId.ContainsKey).Select(id => _byId[id]).ToList();

            var attemptsForSession = await _db.Connection.Table<ExerciseAttempt>()
                .Where(a => a.RoutineSessionId == _session.Id)
                .ToListAsync();
            _completedIds = attemptsForSession.Select(a => a.ExerciseId).ToHashSet();

            if (_exercises.Count > 0 && _exercises.All(e => _completedIds.Contains(e.Id)))
            {
                if (await _routineEngine.MarkCompletedIfDoneAsync(_session.Id))
                {
                    await LoadCoreAsync();
                    return;
                }
            }
        }
        else
        {
            _exercises = new();
            _completedIds = new();
        }

        await LoadStreakAsync();
        await LoadLevelsAsync();

        await RenderPreviewAsync();
    }

    private void BuildWeekDays(List<RoutineSession> queue, HashSet<DayOfWeek> activeDays, bool todayCountsAsActive)
    {
        _weekDays.Clear();
        int queuePointer = 0;

        for (int i = 0; i < 7; i++)
        {
            var date = DateTime.Today.AddDays(i);
            bool isActive = activeDays.Contains(date.DayOfWeek) || (i == 0 && todayCountsAsActive);

            RoutineSession? session = null;
            if (isActive && queuePointer < queue.Count)
            {
                session = queue[queuePointer];
                queuePointer++;
            }
            _weekDays.Add((date, session));
        }
    }

    private void BuildWeekStripUI()
    {
        WeekStrip.Children.Clear();

        for (int i = 0; i < _weekDays.Count; i++)
        {
            var (date, session) = _weekDays[i];
            bool isToday = i == 0;
            bool isSelected = i == _previewIndex;
            bool hasSession = session is not null;

            var dot = new Ellipse
            {
                WidthRequest = 5,
                HeightRequest = 5,
                Fill = new SolidColorBrush(hasSession ? Accent : Transparent),
                HorizontalOptions = LayoutOptions.Center,
                Margin = new Thickness(0, 3, 0, 0)
            };

            var border = new Border
            {
                WidthRequest = 36,
                HeightRequest = 36,
                StrokeShape = new RoundRectangle { CornerRadius = 18 },
                StrokeThickness = isSelected ? 2 : 1,
                Stroke = isSelected ? Accent : (hasSession ? BorderColor : Transparent),
                BackgroundColor = isSelected ? AccentDim : (hasSession ? Surface2 : Transparent),
                Content = new Label
                {
                    Text = DayLetters[date.DayOfWeek],
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center,
                    FontAttributes = FontAttributes.Bold,
                    FontSize = 13,
                    TextColor = isSelected ? Accent : (isToday ? TextColor : (hasSession ? TextColor : TextMuted))
                }
            };

            var column = new VerticalStackLayout { Spacing = 2, Children = { border, dot } };
            int capturedIndex = i;
            column.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(async () =>
                {
                    _previewIndex = capturedIndex;
                    BuildWeekStripUI();
                    await RenderPreviewAsync();
                })
            });
            WeekStrip.Children.Add(column);
        }
    }

    private async Task RenderPreviewAsync()
    {
        var (date, session) = _weekDays[_previewIndex];
        bool isToday = _previewIndex == 0;
        var dayName = System.Globalization.CultureInfo.CurrentCulture.TextInfo.ToTitleCase(date.ToString("dddd"));

        if (session is null)
        {
            RoutineCard.IsVisible = false;
            RestDayCard.IsVisible = true;
            RestDayTitleLabel.Text = isToday ? "😴 Hoy es día de descanso" : $"😴 {dayName} es día de descanso";
            RestDayLabel.Text = isToday
                ? "No programaste práctica para hoy. Podés descansar o practicar igual si tenés ganas."
                : "No hay práctica programada para ese día.";
            PracticeAnywayButton.IsVisible = isToday;
            return;
        }

        RestDayCard.IsVisible = false;
        RoutineCard.IsVisible = true;

        var ids = JsonSerializer.Deserialize<List<int>>(session.ExerciseIdsJson) ?? new();
        var exercises = ids.Where(_byId.ContainsKey).Select(id => _byId[id]).ToList();
        var completedIds = isToday ? _completedIds : new HashSet<int>();

        SessionOrdinalLabel.Text = await BuildSessionOrdinalTextAsync(session, isToday, dayName);

        int totalMinutes = exercises.Sum(e => e.SuggestedDurationSeconds) / 60;
        RoutineMetaLabel.Text = isToday ? $"{completedIds.Count}/{exercises.Count} hechos" : $"~{totalMinutes} min";
        ExerciseCountLabel.Text = $"{exercises.Count} ejercicios · ~{totalMinutes} min";

        BuildSessionBullets(exercises, completedIds);

        StartButton.IsVisible = isToday;
        if (isToday)
        {
            StartButton.Text = completedIds.Count == 0
                ? "Iniciar"
                : completedIds.Count < exercises.Count ? "Continuar" : "Completo";
        }
    }

    private async Task<string> BuildSessionOrdinalTextAsync(RoutineSession session, bool isToday, string dayName)
    {
        string prefix = isToday ? "HOY" : dayName.ToUpperInvariant();

        if (session.PlanId is not null)
        {
            var plan = await _db.Connection.Table<Plan>().FirstOrDefaultAsync(p => p.Id == session.PlanId);
            if (plan is not null)
                return $"{prefix} · {plan.Name.ToUpperInvariant()} · SESIÓN {session.PlanSessionNumber} DE {plan.TotalSessions}";
        }

        if (isToday)
        {
            int completedSessionsCount = await _db.Connection.Table<RoutineSession>().CountAsync(r => r.CompletedAt != null);
            return $"SESIÓN {completedSessionsCount + 1}";
        }

        return prefix;
    }

    private void BuildSessionBullets(List<Exercise> exercises, HashSet<int> completedIds)
    {
        SessionBullets.Children.Clear();

        foreach (var exercise in exercises)
        {
            bool done = completedIds.Contains(exercise.Id);
            var row = new Grid { ColumnDefinitions = { new ColumnDefinition(32), new ColumnDefinition(GridLength.Star) }, ColumnSpacing = 10 };

            var badge = Controls.CategoryBadgeFactory.Build(exercise.Category, 30);
            if (done)
            {
                badge.Content = new Label { Text = "✓", FontSize = 15, TextColor = Good, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
                badge.BackgroundColor = Good.WithAlpha(0.18f);
            }

            var text = new Label
            {
                Text = $"{exercise.Name} · {DisplayHelpers.CategoryLabel(exercise.Category)}",
                FontSize = 13,
                TextColor = done ? TextMuted : TextColor,
                TextDecorations = done ? TextDecorations.Strikethrough : TextDecorations.None,
                LineBreakMode = LineBreakMode.WordWrap,
                VerticalOptions = LayoutOptions.Center
            };
            Grid.SetColumn(text, 1);
            row.Children.Add(badge);
            row.Children.Add(text);
            SessionBullets.Children.Add(row);
        }
    }

    private async Task LoadStreakAsync()
    {
        var attempts = await _db.Connection.Table<ExerciseAttempt>().ToListAsync();
        var practicedDates = attempts.Select(a => a.AttemptedAt.Date).ToHashSet();

        int streak = 0;
        var day = DateTime.Today;
        while (practicedDates.Contains(day))
        {
            streak++;
            day = day.AddDays(-1);
        }
        StreakNumberLabel.Text = streak.ToString();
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

    private async void OnStartClicked(object? sender, EventArgs e)
    {
        if (_session is null) return;
        var next = _exercises.FirstOrDefault(x => !_completedIds.Contains(x.Id));
        if (next is null) return;

        var route = next.InteractionType switch
        {
            ExerciseInteractionType.FretboardInteractive => nameof(FretboardExercisePage),
            ExerciseInteractionType.MetronomeGuided => nameof(MetronomeExercisePage),
            ExerciseInteractionType.Quiz => nameof(QuizExercisePage),
            _ => nameof(FretboardExercisePage)
        };

        await Shell.Current.GoToAsync($"{route}?exerciseId={next.Id}&sessionId={_session.Id}");
    }

    private async void OnPracticeAnywayClicked(object? sender, EventArgs e)
    {
        _forcePractice = true;
        await LoadAsync();
    }

    private static HashSet<DayOfWeek> ParseActiveDays(string? csv)
    {
        var days = new HashSet<DayOfWeek>();
        foreach (var part in (csv ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            if (int.TryParse(part, out var value))
                days.Add((DayOfWeek)value);
        }
        if (days.Count == 0)
            foreach (DayOfWeek d in Enum.GetValues<DayOfWeek>()) days.Add(d);
        return days;
    }
}
