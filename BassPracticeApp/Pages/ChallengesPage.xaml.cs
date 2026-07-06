using BassPracticeApp.Services;

namespace BassPracticeApp;

public partial class ChallengesPage : ContentPage
{
    private readonly ChallengeService _challengeService;

    public ChallengesPage(ChallengeService challengeService)
    {
        InitializeComponent();
        _challengeService = challengeService;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        var challenges = await _challengeService.GetChallengesAsync();
        var rows = new List<ChallengeRowVm>();

        foreach (var challenge in challenges)
        {
            var best = await _challengeService.GetBestRunAsync(challenge.Id);
            rows.Add(new ChallengeRowVm
            {
                ChallengeId = challenge.Id,
                Name = challenge.Name,
                Description = challenge.Description,
                BestLabel = best is null
                    ? "Sin marca todavía"
                    : $"Mejor marca: {best.TotalDurationSeconds / 60}:{best.TotalDurationSeconds % 60:00} · {Math.Round(best.OverallPrecision * 100)}% precisión"
            });
        }

        ChallengesList.ItemsSource = rows;
    }

    private async void OnChallengeTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not int challengeId) return;
        await Shell.Current.GoToAsync($"{nameof(ChallengeRunPage)}?challengeId={challengeId}");
    }
}
