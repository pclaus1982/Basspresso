namespace BassPracticeApp;

public partial class AppShell : Shell
{
	public AppShell()
	{
		InitializeComponent();
		Routing.RegisterRoute(nameof(FretboardExercisePage), typeof(FretboardExercisePage));
		Routing.RegisterRoute(nameof(MetronomeExercisePage), typeof(MetronomeExercisePage));
		Routing.RegisterRoute(nameof(QuizExercisePage), typeof(QuizExercisePage));
		Routing.RegisterRoute(nameof(ChallengeRunPage), typeof(ChallengeRunPage));
		Routing.RegisterRoute(nameof(OnboardingPage), typeof(OnboardingPage));
	}
}
