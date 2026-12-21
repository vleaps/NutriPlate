using NutriPlate.ViewModels;

namespace NutriPlate;

public partial class MealPlannerPage : ContentPage
{
    private readonly MealPlannerViewModel planner;

    public MealPlannerPage(MealPlannerViewModel planner)
    {
        InitializeComponent();
        BindingContext = this.planner = planner;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await planner.OpenAsync();
    }

    protected override void OnDisappearing()
    {
        planner.Clear();
        base.OnDisappearing();
    }
}
