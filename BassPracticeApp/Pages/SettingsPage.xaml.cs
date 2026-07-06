using BassPracticeApp.Models;
using BassPracticeApp.Services;

namespace BassPracticeApp;

public partial class SettingsPage : ContentPage
{
    private static readonly (DayOfWeek Day, string Label)[] Days =
    {
        (DayOfWeek.Monday, "L"),
        (DayOfWeek.Tuesday, "M"),
        (DayOfWeek.Wednesday, "M"),
        (DayOfWeek.Thursday, "J"),
        (DayOfWeek.Friday, "V"),
        (DayOfWeek.Saturday, "S"),
        (DayOfWeek.Sunday, "D"),
    };

    private static readonly Color ActiveBg = Color.FromArgb("#C98A3A");
    private static readonly Color InactiveBg = Color.FromArgb("#271F16");

    private readonly DatabaseService _db;
    private readonly Dictionary<DayOfWeek, Button> _dayButtons = new();
    private readonly HashSet<DayOfWeek> _selectedDays = new();
    private UserProfile? _profile;
    private bool _loaded;
    private bool _suppressSliderEvent;

    public SettingsPage(DatabaseService db)
    {
        InitializeComponent();
        _db = db;
        BuildDayButtons();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_loaded) return;
        _loaded = true;
        await LoadAsync();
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
                BackgroundColor = InactiveBg,
                TextColor = Colors.White,
                BorderColor = Color.FromArgb("#3A2F22"),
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
            if (_selectedDays.Count == 1) return; // keep at least one active day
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
            button.BackgroundColor = active ? ActiveBg : InactiveBg;
            button.TextColor = active ? Color.FromArgb("#1A1208") : Colors.White;
        }
        DaysCountLabel.Text = _selectedDays.Count == 7
            ? "Los 7 días de la semana"
            : $"{_selectedDays.Count} día{(_selectedDays.Count == 1 ? "" : "s")} por semana";
    }

    private async Task LoadAsync()
    {
        await _db.InitializeAsync();
        _profile = await _db.Connection.Table<UserProfile>().FirstOrDefaultAsync();
        _profile ??= new UserProfile { CreatedAt = DateTime.UtcNow };

        _suppressSliderEvent = true;
        MinutesSlider.Value = _profile.DailyMinutesTarget;
        _suppressSliderEvent = false;
        MinutesValueLabel.Text = $"{_profile.DailyMinutesTarget} min";

        _selectedDays.Clear();
        foreach (var part in _profile.ActiveDaysCsv.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            if (int.TryParse(part, out var value))
                _selectedDays.Add((DayOfWeek)value);
        }
        if (_selectedDays.Count == 0)
            foreach (var (day, _) in Days) _selectedDays.Add(day);

        RefreshDayButtonStyles();
    }

    private void OnMinutesChanged(object? sender, ValueChangedEventArgs e)
    {
        if (_suppressSliderEvent) return;
        int snapped = (int)(Math.Round(e.NewValue / 5.0) * 5);
        snapped = Math.Clamp(snapped, 10, 60);

        if (Math.Abs(MinutesSlider.Value - snapped) > 0.01)
        {
            _suppressSliderEvent = true;
            MinutesSlider.Value = snapped;
            _suppressSliderEvent = false;
        }
        MinutesValueLabel.Text = $"{snapped} min";
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        if (_profile is null) return;

        _profile.DailyMinutesTarget = (int)MinutesSlider.Value;
        _profile.ActiveDaysCsv = string.Join(",", _selectedDays.Select(d => (int)d));

        if (_profile.Id == 0)
            await _db.Connection.InsertAsync(_profile);
        else
            await _db.Connection.UpdateAsync(_profile);

        SavedLabel.IsVisible = true;
        await Task.Delay(1500);
        SavedLabel.IsVisible = false;
    }
}
