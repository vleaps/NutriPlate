using Microsoft.Extensions.Logging;
#if MAUI_DEVFLOW
using Microsoft.Maui.DevFlow.Agent;
#endif

namespace NutriPlate;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

		builder.Services.AddTransient<AuthPage>();
		builder.Services.AddTransient<NutriPlate.ViewModels.NutritionProfileViewModel>();
		builder.Services.AddTransient<NutritionalProfilePage>();
        builder.Services.AddTransient<NutriPlate.ViewModels.FoodsViewModel>();
        builder.Services.AddTransient<FoodsPage>();
        builder.Services.AddTransient<Services.RecipeService>();
        builder.Services.AddTransient<ViewModels.RecipesViewModel>();
        builder.Services.AddTransient<MealsPage>();
        builder.Services.AddTransient<Services.MealPlanStore>();
        builder.Services.AddTransient<ViewModels.MealPlannerViewModel>();
        builder.Services.AddTransient<MealPlannerPage>();

        builder.Services.AddSingleton(_ => new Supabase.Client(
			"https://qmvduxajjbhzuhtbmiza.supabase.co",
			"sb_publishable_v-LIxllxtS0nQSLhfSvtJQ_RnrGLRLj",
			new Supabase.SupabaseOptions { AutoConnectRealtime = true, AutoRefreshToken = true, SessionHandler = new Services.SecureSessionPersistence() }));

#if MAUI_DEVFLOW
		builder.AddMauiDevFlowAgent();
#endif

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
