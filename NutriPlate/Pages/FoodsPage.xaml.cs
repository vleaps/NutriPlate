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
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await viewModel.LoadFoodsAsync();
    }
}