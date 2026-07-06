using System.Text.Json;
using BassPracticeApp.Models;
using BassPracticeApp.Services;
using Microsoft.Maui.Controls.Shapes;

namespace BassPracticeApp;

[QueryProperty(nameof(ExerciseId), "exerciseId")]
[QueryProperty(nameof(SessionId), "sessionId")]
public partial class MetronomeExercisePage : ContentPage
{
    private static readonly Color DotOff = Color.FromArgb("#271F16");
    private static readonly Color DotOn = Color.FromArgb("#6F93A8");

    private readonly DatabaseService _db;
    private readonly RoutineEngine _routineEngine;

    public string ExerciseId { set => _exerciseId = int.Parse(value); }
    public string SessionId { set => _sessionId = int.Parse(value); }

    private int _exerciseId;
    private int _sessionId;
    private Exercise? _exercise;
    private bool _loaded;

    private readonly List<Ellipse> _dots = new();
    private int _pulseIndex;
    private int _remainingSeconds;
    private DateTime _startedAt;
    private IDispatcherTimer? _pulseTimer;
    private IDispatcherTimer? _countdownTimer;

    public MetronomeExercisePage(DatabaseService db, RoutineEngine routineEngine)
    {
        InitializeComponent();
        _db = db;
        _routineEngine = routineEngine;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_loaded) return;
        _loaded = true;
        await LoadAsync();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _pulseTimer?.Stop();
        _countdownTimer?.Stop();
    }

    private async Task LoadAsync()
    {
        await _db.InitializeAsync();
        _exercise = await _db.Connection.Table<Exercise>().FirstOrDefaultAsync(e => e.Id == _exerciseId);
        if (_exercise is null) return;

        TitleLabel.Text = _exercise.Name;
        InstructionsLabel.Text = _exercise.Instructions;

        using var doc = JsonDocument.Parse(_exercise.PatternDataJson);
        var root = doc.RootElement;
        int? bpm = root.TryGetProperty("bpm", out var bpmEl) && bpmEl.ValueKind == JsonValueKind.Number ? bpmEl.GetInt32() : null;
        var pattern = root.TryGetProperty("pattern", out var patEl)
            ? patEl.EnumerateArray().Select(p => p.GetString() ?? "").ToList()
            : new List<string>();
        int timerSeconds = root.TryGetProperty("timerSeconds", out var tsEl) ? tsEl.GetInt32() : _exercise.SuggestedDurationSeconds;

        BpmLabel.Text = bpm?.ToString() ?? "—";
        BpmCaptionLabel.Text = bpm.HasValue ? "BPM" : "sin metrónomo";
        PatternLabel.Text = pattern.Count > 0 ? string.Join("  ·  ", pattern) : "";

        BuildStepsList(root);
        BuildPulseDots(Math.Max(pattern.Count, 4));

        _remainingSeconds = timerSeconds;
        _startedAt = DateTime.UtcNow;
        UpdateTimerLabel();

        _countdownTimer = Dispatcher.CreateTimer();
        _countdownTimer.Interval = TimeSpan.FromSeconds(1);
        _countdownTimer.Tick += (_, _) => OnCountdownTick();
        _countdownTimer.Start();

        if (bpm.HasValue && bpm.Value > 0)
        {
            _pulseTimer = Dispatcher.CreateTimer();
            _pulseTimer.Interval = TimeSpan.FromMilliseconds(60000.0 / bpm.Value);
            _pulseTimer.Tick += (_, _) => AdvancePulse();
            _pulseTimer.Start();
        }
    }

    private void BuildStepsList(JsonElement root)
    {
        StepsStack.Children.Clear();
        if (!root.TryGetProperty("steps", out var stepsEl) || stepsEl.ValueKind != JsonValueKind.Array)
        {
            StepsCard.IsVisible = false;
            return;
        }

        var steps = stepsEl.EnumerateArray().Select(s => s.GetString() ?? "").Where(s => s.Length > 0).ToList();
        if (steps.Count == 0)
        {
            StepsCard.IsVisible = false;
            return;
        }

        for (int i = 0; i < steps.Count; i++)
        {
            var row = new Grid { ColumnDefinitions = { new ColumnDefinition(22), new ColumnDefinition(GridLength.Star) }, ColumnSpacing = 10 };

            var badge = new Border
            {
                WidthRequest = 22,
                HeightRequest = 22,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 11 },
                StrokeThickness = 0,
                BackgroundColor = Color.FromArgb("#C98A3A"),
                Content = new Label
                {
                    Text = $"{i + 1}",
                    FontSize = 12,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Color.FromArgb("#1A1208"),
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center
                }
            };
            var text = new Label
            {
                Text = steps[i],
                FontSize = 13.5,
                VerticalOptions = LayoutOptions.Center,
                LineBreakMode = LineBreakMode.WordWrap
            };
            Grid.SetColumn(text, 1);
            row.Children.Add(badge);
            row.Children.Add(text);
            StepsStack.Children.Add(row);
        }

        StepsCard.IsVisible = true;
    }

    private void BuildPulseDots(int count)
    {
        PulseRow.Children.Clear();
        _dots.Clear();
        for (int i = 0; i < count; i++)
        {
            var dot = new Ellipse
            {
                WidthRequest = 16,
                HeightRequest = 16,
                Fill = new SolidColorBrush(DotOff),
                Stroke = new SolidColorBrush(Color.FromArgb("#3A2F22")),
                StrokeThickness = 1
            };
            _dots.Add(dot);
            PulseRow.Children.Add(dot);
        }
    }

    private void AdvancePulse()
    {
        for (int i = 0; i < _dots.Count; i++)
            _dots[i].Fill = new SolidColorBrush(i == _pulseIndex ? DotOn : DotOff);
        _pulseIndex = (_pulseIndex + 1) % Math.Max(_dots.Count, 1);
    }

    private void OnCountdownTick()
    {
        _remainingSeconds--;
        if (_remainingSeconds <= 0)
        {
            _remainingSeconds = 0;
            _pulseTimer?.Stop();
            _countdownTimer?.Stop();
            RatingCard.IsVisible = true;
        }
        UpdateTimerLabel();
    }

    private void UpdateTimerLabel()
    {
        TimerLabel.Text = $"{_remainingSeconds / 60:00}:{_remainingSeconds % 60:00}";
    }

    private async void OnRateEasy(object? sender, EventArgs e) => await FinishAsync(SelfRating.Easy);
    private async void OnRateJustRight(object? sender, EventArgs e) => await FinishAsync(SelfRating.JustRight);
    private async void OnRateHard(object? sender, EventArgs e) => await FinishAsync(SelfRating.Hard);

    private async void OnSkipClicked(object? sender, EventArgs e)
    {
        _pulseTimer?.Stop();
        _countdownTimer?.Stop();
        await FinishAsync(null);
    }

    private async Task FinishAsync(SelfRating? rating)
    {
        _pulseTimer?.Stop();
        _countdownTimer?.Stop();

        int duration = (int)(DateTime.UtcNow - _startedAt).TotalSeconds;
        await _db.Connection.InsertAsync(new ExerciseAttempt
        {
            RoutineSessionId = _sessionId,
            ExerciseId = _exerciseId,
            AttemptedAt = DateTime.UtcNow,
            DurationSeconds = duration,
            SelfRating = rating
        });

        await SessionFlow.AdvanceAsync(_routineEngine, _sessionId);
    }
}
