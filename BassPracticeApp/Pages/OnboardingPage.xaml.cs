using BassPracticeApp.Models;
using BassPracticeApp.Services;
using Microsoft.Maui.Controls.Shapes;

namespace BassPracticeApp;

/// <summary>Runs once on first launch: collect name, daily minutes, active days, then either
/// pick objectives or jump straight into a Plan. TodayPage routes here when the profile hasn't
/// completed onboarding yet.</summary>
public partial class OnboardingPage : ContentPage
{
    private static readonly (DayOfWeek Day, string Label)[] Days =
    {
        (DayOfWeek.Monday, "L"), (DayOfWeek.Tuesday, "M"), (DayOfWeek.Wednesday, "M"),
        (DayOfWeek.Thursday, "J"), (DayOfWeek.Friday, "V"), (DayOfWeek.Saturday, "S"), (DayOfWeek.Sunday, "D"),
    };

    private static readonly Color Accent = Color.FromArgb("#C98A3A");
    private static readonly Color Surface2 = Color.FromArgb("#271F16");
    private static readonly Color Border = Color.FromArgb("#3A2F22");

    private readonly DatabaseService _db;
    private readonly PlanService _planService;

    private readonly Dictionary<DayOfWeek, Button> _dayButtons = new();
    private readonly HashSet<DayOfWeek> _selectedDays = new();
    private readonly Dictionary<ExerciseCategory, Border> _objectiveChips = new();
    private readonly HashSet<ExerciseCategory> _selectedObjectives = new();
    private List<Plan> _plans = new();
    private int? _selectedPlanId;
    private bool _suppressSliderEvent;

    public OnboardingPage(DatabaseService db, PlanService planService)
    {
        InitializeComponent();
        _db = db;
        _planService = planService;
        BuildDayButtons();
        BuildObjectiveChips();
        foreach (var (day, _) in Days) _selectedDays.Add(day);
        RefreshDayButtonStyles();

        MinutesSlider.Value = 20;
        MinutesValueLabel.Text = "20 min";
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadPlansAsync();
    }

    private async Task LoadPlansAsync()
    {
        await _db.InitializeAsync();
        _plans = await _planService.GetPlansAsync();
        RefreshPlansList();
    }

    private void RefreshPlansList()
    {
        PlansList.ItemsSource = _plans.Select(p => new OnboardingPlanRowVm
        {
            PlanId = p.Id,
            Name = p.Name,
            Goal = p.Goal,
            SelectedMark = _selectedPlanId == p.Id ? "✓" : ""
        }).ToList();
    }

    private void BuildDayButtons()
    {
        DaysRow.Children.Clear();
        _dayButtons.Clear();
        foreach (var (day, label) in Days)
        {
            var button = new Button
            {
                Text = label,
                WidthRequest = 40,
                HeightRequest = 40,
                Padding = 0,
                CornerRadius = 20,
                FontAttributes = FontAttributes.Bold,
                BackgroundColor = Surface2,
                TextColor = Colors.White,
                BorderColor = Border,
                BorderWidth = 1
            };
            var capturedDay = day;
            button.Clicked += (_, _) => ToggleDay(capturedDay);
            _dayButtons[day] = button;
            DaysRow.Children.Add(button);
        }
    }

    private void ToggleDay(DayOfWeek day)
    {
        if (_selectedDays.Contains(day))
        {
            if (_selectedDays.Count == 1) return;
            _selectedDays.Remove(day);
        }
        else
        {
            _selectedDays.Add(day);
        }
        RefreshDayButtonStyles();
    }

    private void RefreshDayButtonStyles()
    {
        foreach (var (day, button) in _dayButtons)
        {
            bool active = _selectedDays.Contains(day);
            button.BackgroundColor = active ? Accent : Surface2;
            button.TextColor = active ? Color.FromArgb("#1A1208") : Colors.White;
        }
    }

    private void BuildObjectiveChips()
    {
        ObjectivesFlex.Children.Clear();
        _objectiveChips.Clear();

        foreach (var category in Enum.GetValues<ExerciseCategory>().Where(DisplayHelpers.IsLevelableCategory))
        {
            var chip = new Border
            {
                StrokeShape = new RoundRectangle { CornerRadius = 16 },
                StrokeThickness = 1,
                Stroke = Border,
                BackgroundColor = Surface2,
                Padding = new Thickness(12, 8),
                Margin = new Thickness(0, 0, 8, 8),
                Content = new Label
                {
                    Text = $"{DisplayHelpers.CategoryIcon(category)} {DisplayHelpers.CategoryLabel(category)}",
                    FontSize = 13,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Colors.White
                }
            };
            var capturedCategory = category;
            chip.GestureRecognizers.Add(new TapGestureRecognizer { Command = new Command(() => ToggleObjective(capturedCategory)) });
            _objectiveChips[category] = chip;
            ObjectivesFlex.Children.Add(chip);
        }
    }

    private void ToggleObjective(ExerciseCategory category)
    {
        if (!_selectedObjectives.Add(category))
            _selectedObjectives.Remove(category);

        var chip = _objectiveChips[category];
        bool active = _selectedObjectives.Contains(category);
        chip.BackgroundColor = active ? Accent.WithAlpha(0.25f) : Surface2;
        chip.Stroke = active ? Accent : Border;
    }

    private void OnMinutesChanged(object? sender, ValueChangedEventArgs e)
    {
        if (_suppressSliderEvent) return;
        int snapped = Math.Clamp((int)(Math.Round(e.NewValue / 5.0) * 5), 10, 60);

        if (Math.Abs(MinutesSlider.Value - snapped) > 0.01)
        {
            _suppressSliderEvent = true;
            MinutesSlider.Value = snapped;
            _suppressSliderEvent = false;
        }
        MinutesValueLabel.Text = $"{snapped} min";
    }

    private void OnPlanTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not int planId) return;
        _selectedPlanId = _selectedPlanId == planId ? null : planId;
        RefreshPlansList();
    }

    private async void OnFinishClicked(object? sender, EventArgs e)
    {
        await _db.InitializeAsync();
        var profile = await _db.Connection.Table<UserProfile>().FirstOrDefaultAsync()
            ?? new UserProfile { CreatedAt = DateTime.UtcNow };

        profile.Name = NameEntry.Text?.Trim() ?? "";
        profile.DailyMinutesTarget = (int)MinutesSlider.Value;
        profile.ActiveDaysCsv = string.Join(",", _selectedDays.Select(d => (int)d));
        profile.ActiveObjectivesCsv = string.Join(",", _selectedObjectives);
        profile.OnboardingCompleted = true;

        if (profile.Id == 0)
            await _db.Connection.InsertAsync(profile);
        else
            await _db.Connection.UpdateAsync(profile);

        if (_selectedPlanId.HasValue)
            await _planService.StartPlanAsync(_selectedPlanId.Value);

        await Shell.Current.GoToAsync("..");
    }
}
