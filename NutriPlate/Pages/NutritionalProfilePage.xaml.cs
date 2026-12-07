using NutriPlate.ViewModels;

namespace NutriPlate;

public partial class NutritionalProfilePage : ContentPage
{
    private readonly NutritionProfileViewModel viewModel;
    public NutritionalProfilePage(NutritionProfileViewModel viewModel)
    {
        InitializeComponent();
        this.viewModel = viewModel;
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await viewModel.LoadAsync();
    }
}
