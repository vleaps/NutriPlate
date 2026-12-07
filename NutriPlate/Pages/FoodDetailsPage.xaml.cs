using NutriPlate.Models;
using NutriPlate.ViewModels;

namespace NutriPlate;

public partial class FoodDetailsPage : ContentPage, IQueryAttributable
{
    private readonly FoodDetailsViewModel viewModel = new();

    public FoodDetailsPage()
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        viewModel.ShowFood(query.TryGetValue("Food", out var value) ? value as Food : null);
    }

    private async void OnBackClicked(object? sender, EventArgs e) => await Shell.Current.GoToAsync("..");
}
