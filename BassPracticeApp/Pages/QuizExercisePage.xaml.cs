using System.Text.Json;
using BassPracticeApp.Models;
using BassPracticeApp.Services;

namespace BassPracticeApp;

[QueryProperty(nameof(ExerciseId), "exerciseId")]
[QueryProperty(nameof(SessionId), "sessionId")]
public partial class QuizExercisePage : ContentPage
{
    private static readonly Color OptionBg = Color.FromArgb("#271F16");
    private static readonly Color OptionBorder = Color.FromArgb("#3A2F22");
    private static readonly Color Good = Color.FromArgb("#7A9D5E");
    private static readonly Color GoodDim = Color.FromArgb("#267A9D5E");
    private static readonly Color Bad = Color.FromArgb("#B3503F");
    private static readonly Color BadDim = Color.FromArgb("#26B3503F");

    private readonly DatabaseService _db;
    private readonly ChallengeService _challengeService;
    private readonly RoutineEngine _routineEngine;

    public string ExerciseId { set => _exerciseId = int.Parse(value); }
    public string SessionId { set => _sessionId = int.Parse(value); }

    private int _exerciseId;
    private int _sessionId;
    private Exercise? _exercise;
    private bool _loaded;
    private bool _answered;
    private int _correctIndex;
    private DateTime _startedAt;

    public QuizExercisePage(DatabaseService db, ChallengeService challengeService, RoutineEngine routineEngine)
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

    private async Task LoadAsync()
    {
        await _db.InitializeAsync();
        _exercise = await _db.Connection.Table<Exercise>().FirstOrDefaultAsync(e => e.Id == _exerciseId);
        if (_exercise is null) return;

        CategoryLabel.Text = DisplayHelpers.CategoryLabel(_exercise.Category);

        using var doc = JsonDocument.Parse(_exercise.PatternDataJson);
        var root = doc.RootElement;
        var question = root.GetProperty("question").GetString() ?? _exercise.Instructions;
        var options = root.GetProperty("options").EnumerateArray().Select(o => o.GetString() ?? "").ToList();
        _correctIndex = root.GetProperty("correctIndex").GetInt32();

        QuestionLabel.Text = question;
        BuildOptions(options);

        _answered = false;
        _startedAt = DateTime.UtcNow;
        ContinueButton.IsVisible = false;
    }

    private void BuildOptions(List<string> options)
    {
        OptionsStack.Children.Clear();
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
                HorizontalOptions = LayoutOptions.Fill,
                FontAttributes = FontAttributes.Bold
            };
            button.Clicked += (_, _) => OnOptionClicked(index);
            OptionsStack.Children.Add(button);
        }
    }

    private async void OnOptionClicked(int selectedIndex)
    {
        if (_answered) return;
        _answered = true;

        for (int i = 0; i < OptionsStack.Children.Count; i++)
        {
            if (OptionsStack.Children[i] is not Button button) continue;

            if (i == _correctIndex)
            {
                button.BackgroundColor = GoodDim;
                button.BorderColor = Good;
                button.TextColor = Good;
            }
            else if (i == selectedIndex)
            {
                button.BackgroundColor = BadDim;
                button.BorderColor = Bad;
                button.TextColor = Bad;
            }
        }

        ContinueButton.IsVisible = true;

        bool correct = selectedIndex == _correctIndex;
        int duration = (int)(DateTime.UtcNow - _startedAt).TotalSeconds;

        var attempt = new ExerciseAttempt
        {
            RoutineSessionId = _sessionId,
            ExerciseId = _exerciseId,
            AttemptedAt = DateTime.UtcNow,
            DurationSeconds = duration,
            ObjectivePrecision = correct ? 1.0 : 0.0,
            ObjectiveAttempts = 1
        };
        await _db.Connection.InsertAsync(attempt);
        await _challengeService.UpdatePersonalBestAsync(attempt);
    }

    private async void OnContinueClicked(object? sender, EventArgs e)
    {
        await SessionFlow.AdvanceAsync(_routineEngine, _sessionId);
    }
}
