using System.Text.Json;
using BassPracticeApp.Controls;
using BassPracticeApp.Models;
using BassPracticeApp.Services;

namespace BassPracticeApp;

/// <summary>
/// Runs a Challenge's fixed exercise sequence back-to-back with one continuous stopwatch, so the
/// resulting total time is comparable run over run. Each step also logs its own ExerciseAttempt,
/// so per-exercise personal bests update the same way they would from a regular routine.
/// </summary>
[QueryProperty(nameof(ChallengeId), "challengeId")]
public partial class ChallengeRunPage : ContentPage
{
    private static readonly Color OptionBg = Color.FromArgb("#271F16");
    private static readonly Color OptionBorder = Color.FromArgb("#3A2F22");
    private static readonly Color Good = Color.FromArgb("#7A9D5E");
    private static readonly Color GoodDim = Color.FromArgb("#267A9D5E");
    private static readonly Color Bad = Color.FromArgb("#B3503F");
    private static readonly Color BadDim = Color.FromArgb("#26B3503F");
    private static readonly Color Muted = Color.FromArgb("#A89A84");
    private static readonly Color Accent = Color.FromArgb("#C98A3A");

    private readonly DatabaseService _db;
    private readonly ChallengeService _challengeService;

    public string ChallengeId { set => _challengeId = int.Parse(value); }
    private int _challengeId;

    private Challenge? _challenge;
    private List<Exercise> _steps = new();
    private int _stepIndex;
    private DateTime _runStartedAt;
    private DateTime _stepStartedAt;
    private readonly List<double> _stepPrecisions = new();
    private IDispatcherTimer? _elapsedTimer;
    private bool _loaded;
    private bool _abandoned;

    private HashSet<(int, int)> _fbTargets = new();
    private HashSet<(int, int)> _fbFound = new();
    private int _fbAttempts;
    private int _quizCorrectIndex;
    private bool _quizAnswered;

    public ChallengeRunPage(DatabaseService db, ChallengeService challengeService)
    {
        InitializeComponent();
        _db = db;
        _challengeService = challengeService;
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
        _challenge = await _challengeService.GetChallengeAsync(_challengeId);
        if (_challenge is null) return;

        _steps = await _challengeService.GetChallengeExercisesAsync(_challenge);
        ChallengeNameLabel.Text = _challenge.Name;

        _stepIndex = 0;
        _stepPrecisions.Clear();
        _runStartedAt = DateTime.UtcNow;

        _elapsedTimer = Dispatcher.CreateTimer();
        _elapsedTimer.Interval = TimeSpan.FromSeconds(1);
        _elapsedTimer.Tick += (_, _) => UpdateElapsedLabel();
        _elapsedTimer.Start();
        UpdateElapsedLabel();

        RenderStep();
    }

    private void UpdateElapsedLabel()
    {
        var elapsed = DateTime.UtcNow - _runStartedAt;
        ElapsedLabel.Text = $"{(int)elapsed.TotalMinutes:00}:{elapsed.Seconds:00}";
    }

    private void RenderStep()
    {
        var step = _steps[_stepIndex];
        StepLabel.Text = $"Paso {_stepIndex + 1} de {_steps.Count} · {step.Name}";
        _stepStartedAt = DateTime.UtcNow;

        if (step.InteractionType == ExerciseInteractionType.FretboardInteractive)
            RenderFretboardStep(step);
        else
            RenderQuizStep(step);
    }

    private void RenderFretboardStep(Exercise step)
    {
        var (stringCount, fretMin, fretMax, targets) = MusicTheory.ParseFretboardPattern(step.PatternDataJson);
        _fbTargets = new HashSet<(int, int)>(targets);
        _fbFound = new HashSet<(int, int)>();
        _fbAttempts = 0;

        var instructionsLabel = new Label { Text = step.Instructions, TextColor = Muted, FontSize = 13 };
        var fretboard = new FretboardView
        {
            StringCount = stringCount,
            FretMin = fretMin,
            FretMax = fretMax,
            HeightRequest = 200,
            HorizontalOptions = LayoutOptions.Fill
        };
        var scoreLabel = new Label { Text = $"0 / {_fbTargets.Count}", FontAttributes = FontAttributes.Bold, TextColor = Accent, FontSize = 20 };
        var doneButton = new Button { Text = "Listo, siguiente" };

        fretboard.PositionTapped += (_, pos) =>
        {
            _fbAttempts++;
            if (_fbTargets.Contains(pos) && !_fbFound.Contains(pos))
            {
                _fbFound.Add(pos);
                fretboard.SetMark(pos.stringIndex, pos.fret, FretMarkState.Correct);
            }
            else if (!_fbTargets.Contains(pos))
            {
                fretboard.SetMark(pos.stringIndex, pos.fret, FretMarkState.Wrong);
            }
            scoreLabel.Text = $"{_fbFound.Count} / {_fbTargets.Count}";
        };

        doneButton.Clicked += async (_, _) =>
        {
            double precision = _fbAttempts > 0 ? (double)_fbFound.Count / _fbAttempts : 0;
            await CompleteStepAsync(Math.Clamp(precision, 0, 1), step.Id);
        };

        StepHost.Content = new VerticalStackLayout
        {
            Spacing = 12,
            Children = { instructionsLabel, fretboard, scoreLabel, doneButton }
        };
    }

    private void RenderQuizStep(Exercise step)
    {
        using var doc = JsonDocument.Parse(step.PatternDataJson);
        var root = doc.RootElement;
        var question = root.GetProperty("question").GetString() ?? step.Instructions;
        var options = root.GetProperty("options").EnumerateArray().Select(o => o.GetString() ?? "").ToList();
        _quizCorrectIndex = root.GetProperty("correctIndex").GetInt32();
        _quizAnswered = false;

        var questionLabel = new Label { Text = question, FontSize = 18, FontAttributes = FontAttributes.Bold };
        var optionsStack = new VerticalStackLayout { Spacing = 10 };
        var buttons = new List<Button>();

        for (int i = 0; i < options.Count; i++)
        {
            int index = i;
            var button = new Button
            {
                Text = options[i],
                BackgroundColor = OptionBg,
                TextColor = Colors.White,
                BorderColor = OptionBorder,
                BorderWidth = 1,
                CornerRadius = 10,
                FontAttributes = FontAttributes.Bold
            };
            button.Clicked += async (_, _) => await OnQuizOptionClickedAsync(index, buttons, step.Id);
            buttons.Add(button);
            optionsStack.Children.Add(button);
        }

        StepHost.Content = new VerticalStackLayout
        {
            Spacing = 16,
            Children = { questionLabel, optionsStack }
        };
    }

    private async Task OnQuizOptionClickedAsync(int selectedIndex, List<Button> buttons, int exerciseId)
    {
        if (_quizAnswered) return;
        _quizAnswered = true;

        for (int i = 0; i < buttons.Count; i++)
        {
            if (i == _quizCorrectIndex)
            {
                buttons[i].BackgroundColor = GoodDim;
                buttons[i].BorderColor = Good;
                buttons[i].TextColor = Good;
            }
            else if (i == selectedIndex)
            {
                buttons[i].BackgroundColor = BadDim;
                buttons[i].BorderColor = Bad;
                buttons[i].TextColor = Bad;
            }
        }

        bool correct = selectedIndex == _quizCorrectIndex;
        await Task.Delay(600);
        await CompleteStepAsync(correct ? 1.0 : 0.0, exerciseId);
    }

    private async Task CompleteStepAsync(double precision, int exerciseId)
    {
        if (_abandoned) return;

        int duration = (int)(DateTime.UtcNow - _stepStartedAt).TotalSeconds;
        var attempt = new ExerciseAttempt
        {
            RoutineSessionId = 0,
            ExerciseId = exerciseId,
            AttemptedAt = DateTime.UtcNow,
            DurationSeconds = duration,
            ObjectivePrecision = precision,
            ObjectiveAttempts = 1
        };
        await _db.Connection.InsertAsync(attempt);
        await _challengeService.UpdatePersonalBestAsync(attempt);

        _stepPrecisions.Add(precision);
        _stepIndex++;

        if (_stepIndex >= _steps.Count)
            await FinishRunAsync();
        else
            RenderStep();
    }

    private async Task FinishRunAsync()
    {
        _elapsedTimer?.Stop();
        int totalDuration = (int)(DateTime.UtcNow - _runStartedAt).TotalSeconds;
        double overallPrecision = _stepPrecisions.Count > 0 ? _stepPrecisions.Average() : 0;

        var previousBest = await _challengeService.GetBestRunAsync(_challenge!.Id);
        await _challengeService.RecordChallengeRunAsync(_challenge.Id, totalDuration, overallPrecision);

        bool isNewRecord = overallPrecision >= ChallengeService.MinPrecisionForRecord
            && (previousBest is null || totalDuration < previousBest.TotalDurationSeconds);

        string message = $"Tiempo total: {totalDuration / 60}:{totalDuration % 60:00}\nPrecisión: {Math.Round(overallPrecision * 100)}%"
            + (isNewRecord ? "\n\n¡Nueva marca personal! 🎉" : "");

        await DisplayAlert(_challenge.Name, message, "Cerrar");
        await Shell.Current.GoToAsync("..");
    }

    private async void OnAbandonClicked(object? sender, EventArgs e)
    {
        _abandoned = true;
        _elapsedTimer?.Stop();
        await Shell.Current.GoToAsync("..");
    }
}
