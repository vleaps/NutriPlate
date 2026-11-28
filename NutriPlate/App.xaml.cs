using Microsoft.Extensions.Logging;

namespace NutriPlate;

public partial class App : Application
{
	private readonly Supabase.Client supabase;
	private readonly ILogger<App> logger;

	public App(Supabase.Client supabase, ILogger<App> logger)
	{
		InitializeComponent();
		this.supabase = supabase;
		this.logger = logger;
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		var loading = new ContentPage
		{
			BackgroundColor = Color.FromArgb("#F8F7F1"),
			Content = new ActivityIndicator { IsRunning = true, Color = Color.FromArgb("#315D45"), HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center }
		};
		var window = new Window(loading);
		window.Created += async (_, _) =>
		{
			var restored = false;
			try
			{
				await supabase.InitializeAsync();
				restored = !string.IsNullOrEmpty(supabase.Auth.CurrentSession?.AccessToken);
			}
			catch (Exception exception)
			{
				logger.LogWarning(exception, "Could not restore the saved session.");
			}

			var shell = new AppShell();
			if (restored)
			{
				void OnShellLoaded(object? sender, EventArgs e)
				{
					shell.Loaded -= OnShellLoaded;
					_ = NavigateToProfileAsync(shell);
				}
				shell.Loaded += OnShellLoaded;
			}
			window.Page = shell;
		};
		return window;
	}

	private async Task NavigateToProfileAsync(AppShell shell)
	{
		try { await shell.GoToAsync("//NutritionalProfile"); }
		catch (Exception exception) { logger.LogError(exception, "Could not open the nutritional profile."); }
	}
}
