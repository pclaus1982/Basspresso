using System.Text.Json;
using BassPracticeApp.Controls;
using BassPracticeApp.Models;
using BassPracticeApp.Services;

namespace BassPracticeApp;

[QueryProperty(nameof(ExerciseId), "exerciseId")]
[QueryProperty(nameof(SessionId), "sessionId")]
public partial class FretboardExercisePage : ContentPage
{
    private readonly DatabaseService _db;
    private readonly ChallengeService _challengeService;
    private readonly RoutineEngine _routineEngine;

    public string ExerciseId { set => _exerciseId = int.Parse(value); }
    public string SessionId { set => _sessionId = int.Parse(value); }

    private int _exerciseId;
    private int _sessionId;
    private Exercise? _exercise;
    private HashSet<(int stringIndex, int fret)> _targetPositions = new();
    private HashSet<(int stringIndex, int fret)> _foundPositions = new();
    private int _attempts;
    private DateTime _startedAt;
    private IDispatcherTimer? _elapsedTimer;
    private bool _loaded;

    public FretboardExercisePage(DatabaseService db, ChallengeService challengeService, RoutineEngine routineEngine)
    {
        InitializeComponent();
        _db = db;
        _challengeService = challengeService;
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
        _elapsedTimer?.Stop();
    }

    private async Task LoadAsync()
    {
        await _db.InitializeAsync();
        _exercise = await _db.Connection.Table<Exercise>().FirstOrDefaultAsync(e => e.Id == _exerciseId);
        if (_exercise is null) return;

        TitleLabel.Text = _exercise.Name;
        InstructionsLabel.Text = _exercise.Instructions;

        var (stringCount, fretMin, fretMax, targets) = MusicTheory.ParseFretboardPattern(_exercise.PatternDataJson);

        Fretboard.StringCount = stringCount;
        Fretboard.FretMin = fretMin;
        Fretboard.FretMax = fretMax;
        Fretboard.ClearMarks();
        Fretboard.PositionTapped -= OnPositionTapped;
        Fretboard.PositionTapped += OnPositionTapped;

        _targetPositions = new HashSet<(int, int)>(targets);
        _foundPositions.Clear();
        _attempts = 0;
        _startedAt = DateTime.UtcNow;

        UpdateScoreLabels();

        _elapsedTimer?.Stop();
        _elapsedTimer = Dispatcher.CreateTimer();
        _elapsedTimer.Interval = TimeSpan.FromSeconds(1);
        _elapsedTimer.Tick += (_, _) => UpdateTimeLabel();
        _elapsedTimer.Start();
        UpdateTimeLabel();
    }

    private void OnPositionTapped(object? sender, (int stringIndex, int fret) position)
    {
        _attempts++;

        if (_targetPositions.Contains(position))
        {
            _foundPositions.Add(position);
            Fretboard.SetMark(position.stringIndex, position.fret, FretMarkState.Correct);
        }
        else
        {
            Fretboard.SetMark(position.stringIndex, position.fret, FretMarkState.Wrong);
        }

        UpdateScoreLabels();
    }

    private void UpdateScoreLabels()
    {
        ScoreLabel.Text = $"{_foundPositions.Count} / {_targetPositions.Count}";
        AttemptsLabel.Text = _attempts.ToString();
    }

    private void UpdateTimeLabel()
    {
        var elapsed = DateTime.UtcNow - _startedAt;
        TimeLabel.Text = $"{(int)elapsed.TotalMinutes:00}:{elapsed.Seconds:00}";
    }

    private async void OnFinishClicked(object? sender, EventArgs e) => await FinishAsync();

    private async void OnSkipClicked(object? sender, EventArgs e) => await FinishAsync();

    private async Task FinishAsync()
    {
        _elapsedTimer?.Stop();
        double precision = _attempts > 0 ? (double)_foundPositions.Count / _attempts : 0;
        int duration = (int)(DateTime.UtcNow - _startedAt).TotalSeconds;

        var attempt = new ExerciseAttempt
        {
            RoutineSessionId = _sessionId,
            ExerciseId = _exerciseId,
            AttemptedAt = DateTime.UtcNow,
            DurationSeconds = duration,
            ObjectivePrecision = Math.Clamp(precision, 0, 1),
            ObjectiveAttempts = _attempts
        };
        await _db.Connection.InsertAsync(attempt);
        await _challengeService.UpdatePersonalBestAsync(attempt);

        await SessionFlow.AdvanceAsync(_routineEngine, _sessionId);
    }
}
