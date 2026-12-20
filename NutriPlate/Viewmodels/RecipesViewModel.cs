using System.Collections.ObjectModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using Microsoft.Extensions.Logging;
using NutriPlate.Models;
using NutriPlate.Services;
using Supabase.Postgrest.Exceptions;

namespace NutriPlate.ViewModels;

public sealed class RecipesViewModel : BindableObject
{
    private readonly RecipeService service;
    private readonly ILogger<RecipesViewModel> logger;
    private CancellationTokenSource? lifetime;
    private string? owner;
    private Recipe? editingRecipe;
    private int? savedRecipeId;
    private bool checkMealsBeforeSaving;

    public RecipesViewModel(RecipeService service, ILogger<RecipesViewModel> logger)
    {
        this.service = service;
        this.logger = logger;
        CreateCommand = new Command(async () => await StartRecipeAsync(), () => CanInteract && owner != null);
        FinishCommand = new Command(async () => await StartRecipeAsync(SelectedRecipe, finishOnly: true), () => CanInteract);
        EditCommand = new Command(async () => await StartRecipeAsync(SelectedRecipe), () => CanInteract);
        BrowseCommand = new Command(async () => await LoadListAsync(), () => CanInteract);
        RetryCommand = new Command(async () =>
        {
            if (IsCreating) await LoadFoodsAsync();
            else await LoadListAsync();
        }, () => CanInteract);
        AddCommand = new Command(AddIngredient);
        RemoveCommand = new Command<DraftIngredient>(item => DraftIngredients.Remove(item));
        SaveCommand = new Command(async () => await SaveAsync(), () => CanInteract);
    }

    public Command CreateCommand { get; }
    public Command EditCommand { get; }
    public Command FinishCommand { get; }
    public Command BrowseCommand { get; }
    public Command RetryCommand { get; }
    public Command AddCommand { get; }
    public Command RemoveCommand { get; }
    public Command SaveCommand { get; }
    public ObservableCollection<DraftIngredient> DraftIngredients { get; } = [];
    public List<Recipe> Recipes { get; private set => Set(ref field, value); } = [];
    public List<Food> Foods { get; private set => Set(ref field, value); } = [];
    public Food? SelectedFood { get; set => Set(ref field, value); }
    public string Name { get; set => Set(ref field, value); } = "";
    public string ImageUrl { get; set => Set(ref field, value); } = "";
    public string PortionsText { get; set => Set(ref field, value); } = "1";
    public string Steps { get; set => Set(ref field, value); } = "";
    public string GramsText { get; set => Set(ref field, value); } = "";
    public string Message { get; private set => Set(ref field, value); } = "";
    public bool CanRetry { get; private set => Set(ref field, value); }
    public bool IsBusy
    {
        get;
        private set
        {
            Set(ref field, value);
            OnPropertyChanged(nameof(CanInteract));
            CreateCommand.ChangeCanExecute();
            FinishCommand.ChangeCanExecute();
            EditCommand.ChangeCanExecute();
            BrowseCommand.ChangeCanExecute();
            RetryCommand.ChangeCanExecute();
            SaveCommand.ChangeCanExecute();
        }
    }

    public bool CanInteract => !IsBusy;
    public bool IsCreating
    {
        get;
        private set { Set(ref field, value); UpdateScreen(); }
    }
    public Recipe? SelectedRecipe
    {
        get;
        set { Set(ref field, value); if (value != null) Message = ""; UpdateScreen(); }
    }
    public bool IsViewing => SelectedRecipe != null;
    public bool IsBrowsing => !IsCreating && !IsViewing;
    public bool CanGoBack => !IsBrowsing;
    public bool DetailsLocked { get; private set => Set(ref field, value); }
    public string Heading => IsCreating ? FormHeading : SelectedRecipe?.Name ?? "My recipes";
    private string FormHeading => editingRecipe != null ? "Edit recipe" : DetailsLocked ? "Finish recipe" : "Create recipe";
    public string SaveLabel => editingRecipe != null ? "Save changes" : "Save recipe";

    public async Task OpenAsync()
    {
        Close();
        lifetime = new CancellationTokenSource();
        owner = service.UserId;
        await LoadListAsync();
    }

    public void Close()
    {
        lifetime?.Cancel();
        lifetime?.Dispose();
        lifetime = null;
        owner = null;
        Recipes = [];
        Foods = [];
        SelectedRecipe = null;
        IsCreating = false;
        ResetDraft();
        IsBusy = false;
        CanRetry = false;
        Message = "";
    }

    private async Task LoadListAsync()
    {
        IsCreating = false;
        SelectedRecipe = null;
        var userId = owner;
        if (userId == null || userId != service.UserId)
        {
            Message = "Sign in to view your recipes.";
            return;
        }

        await RunAsync(async token =>
        {
            var recipes = await service.GetRecipesAsync(userId, token);
            token.ThrowIfCancellationRequested();
            Recipes = recipes;
            if (recipes.Count == 0) Message = "No recipes yet. Create your first recipe.";
        }, "Could not load your recipes.", true);
    }

    public async Task DeleteSelectedAsync(Func<Recipe, Task<bool>> confirm)
    {
        if (SelectedRecipe is not { } recipe || owner is not { } userId) return;

        await RunAsync(async token =>
        {
            if (!await confirm(recipe)) return;
            token.ThrowIfCancellationRequested();
            if (SelectedRecipe != recipe) return;

            var deleted = await service.DeleteRecipeAsync(recipe.Id, userId, token);
            token.ThrowIfCancellationRequested();
            if (!deleted)
            {
                Message = "No recipe was deleted. It may already be gone, or your account may lack delete permission.";
                return;
            }

            SelectedRecipe = null;
            Recipes = Recipes.Where(r => r.Id != recipe.Id).ToList();
            Message = $"Deleted “{recipe.Name}”.";
        }, "Could not confirm the deletion. Reopen Meals to check your recipes.", false);
    }

    private async Task StartRecipeAsync(Recipe? existing = null, bool finishOnly = false)
    {
        ResetDraft();
        if (existing != null)
        {
            if (finishOnly) savedRecipeId = existing.Id;
            else editingRecipe = existing;
            Name = existing.Name;
            ImageUrl = existing.ImageUrl ?? "";
            PortionsText = existing.Portions.ToString(CultureInfo.CurrentCulture);
            Steps = string.Join(Environment.NewLine, existing.Steps);
            foreach (var item in existing.Ingredients)
                DraftIngredients.Add(new DraftIngredient(item.FoodId, item.Food, item.Grams));
            DetailsLocked = finishOnly;
            SelectedRecipe = null;
        }
        IsCreating = true;
        await LoadFoodsAsync();
    }

    private async Task LoadFoodsAsync()
    {
        await RunAsync(async token =>
        {
            var foods = await service.GetFoodsAsync(token);
            token.ThrowIfCancellationRequested();
            Foods = foods;
            if (foods.Count == 0) Message = "The food catalogue is empty. Add a food before creating a recipe.";
        }, "Could not load the food catalogue.", true);
    }

    private void AddIngredient()
    {
        if (SelectedFood == null) { Message = "Choose a food first."; return; }
        if (!DraftIngredient.TryParseGrams(GramsText, out var grams))
        {
            Message = "Enter a positive quantity in grams with up to two decimal places (maximum 99,999,999.99).";
            return;
        }
        if (DraftIngredients.Any(i => i.FoodId == SelectedFood.Id))
        {
            Message = "This food is already in the recipe. You can edit its grams in the ingredient list.";
            return;
        }
        DraftIngredients.Add(new DraftIngredient(SelectedFood.Id, SelectedFood, grams));
        SelectedFood = null;
        GramsText = Message = "";
    }

    private async Task SaveAsync()
    {
        if (IsBusy || !IsCreating) return;
        if (checkMealsBeforeSaving) { Message = "Check Meals for the recipe before creating it again."; return; }
        if (string.IsNullOrWhiteSpace(Name)) { Message = "Enter a recipe name."; return; }
        if (!int.TryParse(PortionsText, out var portions) || portions < 1) { Message = "Enter a whole number of portions greater than zero."; return; }
        if (SelectedFood != null || !string.IsNullOrWhiteSpace(GramsText)) { Message = "Add the pending ingredient or clear the food and grams."; return; }
        if (DraftIngredients.Count == 0) { Message = "Add at least one ingredient."; return; }

        var ingredients = new List<RecipeIngredient>();
        foreach (var item in DraftIngredients)
        {
            if (!DraftIngredient.TryParseGrams(item.GramsText, out var grams))
            {
                Message = $"Enter a positive quantity with up to two decimal places for {item.Name}.";
                return;
            }
            ingredients.Add(new RecipeIngredient { FoodId = item.FoodId, Food = item.Food, Grams = grams });
        }

        var recipe = new Recipe
        {
            Name = Name.Trim(),
            ImageUrl = string.IsNullOrWhiteSpace(ImageUrl) ? null : ImageUrl.Trim(),
            Portions = portions,
            Steps = (Steps ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries),
            Ingredients = ingredients
        };
        if (recipe.ImageUrl != null && !recipe.HasImage) { Message = "Enter an image URL beginning with https:// or http://."; return; }

        var original = editingRecipe;
        var saved = false;
        await RunAsync(async token =>
        {
            var userId = owner!;
            if (original != null)
            {
                await service.UpdateRecipeAsync(original, recipe, userId, token);
                token.ThrowIfCancellationRequested();
                saved = true;
                return;
            }
            var resuming = savedRecipeId.HasValue;
            if (!resuming)
            {
                try
                {
                    var id = await service.InsertRecipeAsync(recipe, token);
                    token.ThrowIfCancellationRequested();
                    savedRecipeId = id;
                    DetailsLocked = true;
                    OnPropertyChanged(nameof(Heading));
                }
                catch (PostgrestException ex) when (ex.StatusCode >= 400 && ex.StatusCode < 500)
                {
                    throw;
                }
                catch when (!token.IsCancellationRequested)
                {
                    // Without a returned ID, another insert could duplicate a committed recipe.
                    checkMealsBeforeSaving = true;
                    throw;
                }
            }
            await service.SaveIngredientsAsync(savedRecipeId!.Value, userId, recipe.Ingredients, resuming, token);
            token.ThrowIfCancellationRequested();
            saved = true;
        }, "Could not save the recipe. Check your connection and try again.", false);

        if (saved)
        {
            ResetDraft();
            await LoadListAsync();
            if (!CanRetry && lifetime != null)
            {
                if (original != null) SelectedRecipe = Recipes.FirstOrDefault(r => r.Id == original.Id);
                Message = "Recipe saved.";
            }
        }
    }

    private async Task RunAsync(Func<CancellationToken, Task> action, string error, bool retry)
    {
        if (IsBusy || lifetime == null) return;
        if (owner == null || owner != service.UserId) { Message = "Sign in again to continue."; return; }
        var token = lifetime.Token;
        IsBusy = true;
        CanRetry = false;
        Message = "";
        try
        {
            await action(token);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            logger.LogWarning("Recipe request failed ({ErrorType}).", ex.GetType().Name);
            Message = ex switch
            {
                RecipeDraftConflictException conflict => conflict.Message,
                PostgrestException pg when pg.StatusCode is 401 or 403 =>
                    "Recipe access was denied. Check your sign-in and the table permissions.",
                _ when IsCreating && editingRecipe != null && !retry =>
                    "Could not finish saving changes. Your edits are still here. Try Save changes again.",
                _ when IsCreating && checkMealsBeforeSaving =>
                    "The app did not receive a recipe ID. Open Meals to check whether the recipe was created.",
                _ when IsCreating && savedRecipeId.HasValue && !retry =>
                    "Your recipe details are saved. Check your connection and try saving the ingredients again.",
                _ => error
            };
            CanRetry = retry;
        }
        catch (Exception) when (token.IsCancellationRequested) { }
        finally
        {
            if (!token.IsCancellationRequested) IsBusy = false;
        }
    }

    private void ResetDraft()
    {
        editingRecipe = null;
        DetailsLocked = false;
        savedRecipeId = null;
        checkMealsBeforeSaving = false;
        DraftIngredients.Clear();
        SelectedFood = null;
        Name = Steps = ImageUrl = GramsText = "";
        PortionsText = "1";
    }

    private void UpdateScreen()
    {
        OnPropertyChanged(nameof(SaveLabel));
        OnPropertyChanged(nameof(IsViewing));
        OnPropertyChanged(nameof(IsBrowsing));
        OnPropertyChanged(nameof(CanGoBack));
        OnPropertyChanged(nameof(Heading));
    }

    private void Set<T>(ref T current, T value, [CallerMemberName] string property = "")
    {
        if (EqualityComparer<T>.Default.Equals(current, value)) return;
        current = value;
        OnPropertyChanged(property);
    }
}
