using BassPracticeApp.Services;

namespace BassPracticeApp;

public partial class PlansPage : ContentPage
{
    private readonly PlanService _planService;

    public PlansPage(PlanService planService)
    {
        InitializeComponent();
        _planService = planService;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        var plans = await _planService.GetPlansAsync();
        var activePlan = await _planService.GetActivePlanAsync();

        var rows = new List<PlanRowVm>();
        foreach (var plan in plans)
        {
            bool isActive = activePlan?.Id == plan.Id;
            int completed = await _planService.GetCompletedSessionCountAsync(plan.Id);

            rows.Add(new PlanRowVm
            {
                PlanId = plan.Id,
                Name = plan.Name,
                Goal = plan.Goal,
                ProgressLabel = isActive
                    ? $"Activo · Sesión {completed} de {plan.TotalSessions}"
                    : completed > 0
                        ? $"Pausado · Sesión {completed} de {plan.TotalSessions}"
                        : $"{plan.TotalSessions} sesiones",
                IsActive = isActive,
                ButtonText = isActive ? "Pausar plan" : "Empezar este plan"
            });
        }

        PlansList.ItemsSource = rows;
    }

    private async void OnPlanButtonClicked(object? sender, EventArgs e)
    {
        if (sender is not Button button || button.CommandParameter is not int planId) return;

        var activePlan = await _planService.GetActivePlanAsync();
        if (activePlan?.Id == planId)
            await _planService.StopPlanAsync();
        else
            await _planService.StartPlanAsync(planId);

        await LoadAsync();
    }
}
