using BassPracticeApp.Services;
using Microsoft.Extensions.Logging;
using SkiaSharp.Views.Maui.Controls.Hosting;

namespace BassPracticeApp;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.UseSkiaSharp()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

#if DEBUG
		builder.Logging.AddDebug();
#endif

		builder.Services.AddSingleton<DatabaseService>();
		builder.Services.AddSingleton<RoutineEngine>();
		builder.Services.AddSingleton<ProgressionEngine>();
		builder.Services.AddSingleton<ChallengeService>();
		builder.Services.AddSingleton<PlanService>();

		builder.Services.AddTransient<TodayPage>();
		builder.Services.AddTransient<FretboardExercisePage>();
		builder.Services.AddTransient<MetronomeExercisePage>();
		builder.Services.AddTransient<QuizExercisePage>();
		builder.Services.AddTransient<ProgressPage>();
		builder.Services.AddTransient<SettingsPage>();
		builder.Services.AddTransient<ChallengesPage>();
		builder.Services.AddTransient<ChallengeRunPage>();
		builder.Services.AddTransient<PlansPage>();
		builder.Services.AddTransient<OnboardingPage>();

		return builder.Build();
	}
}
