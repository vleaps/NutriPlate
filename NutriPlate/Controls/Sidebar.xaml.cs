namespace NutriPlate.Controls;

public partial class Sidebar : ContentView
{
    public static readonly BindableProperty CurrentRouteProperty = BindableProperty.Create(
        nameof(CurrentRoute), typeof(string), typeof(Sidebar), string.Empty,
        propertyChanged: (bindable, _, _) => ((Sidebar)bindable).UpdateSelection());

    private bool isNavigating;

    public string CurrentRoute
    {
        get => (string)GetValue(CurrentRouteProperty);
        set => SetValue(CurrentRouteProperty, value);
    }

    public Sidebar()
    {
        InitializeComponent();
        UpdateSelection();
    }

    private void UpdateSelection()
    {
        foreach (var button in new[] { ProfileButton, FoodsButton, MealsButton, PlannerButton })
        {
            if (button is null) continue;
            button.BackgroundColor = (string?)button.CommandParameter == CurrentRoute
                ? Color.FromArgb("#D2E1C9") : Colors.Transparent;
        }
    }

    private async void OnLogoutClicked(object? sender, EventArgs e)
    {
        if (isNavigating) return;
        isNavigating = true;
        LogoutButton.IsEnabled = false;
        try
        {
            var services = Handler?.MauiContext?.Services
                ?? throw new InvalidOperationException("The app services are unavailable.");
            var client = Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions.GetRequiredService<Supabase.Client>(services);
            try
            {
                await client.Auth.SignOut(Supabase.Gotrue.Constants.SignOutScope.Local);
            }
            catch (Supabase.Gotrue.Exceptions.GotrueException)
            {
                // Local sign-out clears this device even if the server cannot be reached.
            }
            await Shell.Current.GoToAsync("//MainPage");
        }
        catch (Exception)
        {
            await Shell.Current.DisplayAlertAsync("Log out failed", "Please try again.", "OK");
        }
        finally
        {
            isNavigating = false;
            LogoutButton.IsEnabled = true;
        }
    }
    private async void OnNavigateClicked(object? sender, EventArgs e)
    {
        if (isNavigating || sender is not Button { CommandParameter: string route } || route == CurrentRoute)
            return;

        isNavigating = true;
        try
        {
            await Shell.Current.GoToAsync($"//{route}");
        }
        finally
        {
            isNavigating = false;
        }
    }
}