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
		_ = InitializeSupabaseAsync();
	}

	private async Task InitializeSupabaseAsync()
	{
		try
		{
			await supabase.InitializeAsync();
		}
		catch (Exception exception)
		{
			logger.LogError(exception, "Could not initialize Supabase.");
		}
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		return new Window(new AppShell());
	}
}