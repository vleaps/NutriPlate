namespace NutriPlate;

public partial class MainPage : ContentPage
{
    public MainPage()
    {
        InitializeComponent();
    }

    private async void OnLoginClicked(object? sender, EventArgs e) => await Shell.Current.GoToAsync("auth?mode=login");

    private async void OnRegisterClicked(object? sender, EventArgs e) => await Shell.Current.GoToAsync("auth?mode=register");
}
