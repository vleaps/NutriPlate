using NutriPlate.ViewModels;

namespace NutriPlate;

public partial class MealsPage : ContentPage
{
    private readonly RecipesViewModel recipes;

    public MealsPage(RecipesViewModel recipes)
    {
        InitializeComponent();
        this.recipes = recipes;
        EditRecipeButton.Command = recipes.EditCommand;
        FinishRecipeButton.Command = recipes.FinishCommand;
        BindingContext = recipes;
    }

    private async void OnDeleteRecipeClicked(object? sender, EventArgs e)
    {
        await recipes.DeleteSelectedAsync(recipe => DisplayAlertAsync(
            "Delete recipe?", $"Permanently delete “{recipe.Name}” and its ingredient list?", "Delete", "Cancel"));
    }

    private void OnRemoveIngredientClicked(object? sender, EventArgs e)
    {
        if (sender is Button { BindingContext: DraftIngredient ingredient })
            recipes.RemoveCommand.Execute(ingredient);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await recipes.OpenAsync();
    }

    protected override void OnDisappearing()
    {
        recipes.Close();
        base.OnDisappearing();
    }
}
