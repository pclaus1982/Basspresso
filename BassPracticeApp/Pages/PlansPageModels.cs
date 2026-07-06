namespace BassPracticeApp;

public class PlanRowVm
{
    public int PlanId { get; set; }
    public string Name { get; set; } = "";
    public string Goal { get; set; } = "";
    public string ProgressLabel { get; set; } = "";
    public bool IsActive { get; set; }
    public string ButtonText { get; set; } = "";
}
