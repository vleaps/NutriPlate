using NutriPlate.ViewModels;


namespace NutriPlate;

public partial class FoodsPage : ContentPage
{
    private readonly FoodsViewModel viewModel;

    public FoodsPage(FoodsViewModel viewModel)
    {
        InitializeComponent();
        this.viewModel = viewModel;
        BindingContext = viewModel;
    }
    private async void OnFoodDetailsClicked(object? sender, EventArgs e)
    {
        if (sender is Button { BindingContext: NutriPlate.Models.Food food })
            await Shell.Current.GoToAsync("food-details", new ShellNavigationQueryParameters { ["Food"] = food });
    }
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await viewModel.LoadFoodsAsync();
    }
}