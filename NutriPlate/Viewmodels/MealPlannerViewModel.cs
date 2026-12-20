using Microsoft.Extensions.Logging;
using NutriPlate.Models;
using NutriPlate.Services;

namespace NutriPlate.ViewModels;

public sealed class MealPlannerViewModel : BindableObject
{
    private readonly Supabase.Client client;
    private readonly RecipeService recipes;
    private readonly ILogger<MealPlannerViewModel> logger;
    private CancellationTokenSource? active;

    public MealPlannerViewModel(Supabase.Client client, RecipeService recipes, ILogger<MealPlannerViewModel> logger)
    {
        this.client = client;
        this.recipes = recipes;
        this.logger = logger;
        GenerateCommand = new Command(async () => await GenerateAsync(), () => !IsBusy);
    }

    public Command GenerateCommand { get; }
    public bool IsBusy => active != null;
    public string Message { get; private set { field = value; OnPropertyChanged(); } } = "";
    public DailyMealPlan? Plan
    {
        get;
        private set { field = value; OnPropertyChanged(); OnPropertyChanged(nameof(HasPlan)); }
    }
    public bool HasPlan => Plan != null;

    public void Clear()
    {
        active?.Cancel();
        active = null;
        Plan = null;
        Message = "";
        RefreshBusy();
    }

    private async Task GenerateAsync()
    {
        if (IsBusy) return;
        Plan = null;
        var owner = client.Auth.CurrentUser?.Id;
        if (string.IsNullOrEmpty(owner)) { Message = "Sign in to generate a meal plan."; return; }
        using var request = new CancellationTokenSource();
        active = request;
        RefreshBusy();
        var token = request.Token;
        var operation = "load your nutritional profile";
        Message = "";
        try
        {
            var profiles = await client.From<NutritionProfile>().Where(p => p.UserId == owner).Get(token);
            var profile = profiles.Models.SingleOrDefault()
                ?? throw new PlannerInputException("Save your nutritional profile before generating a plan.");
            operation = "load your recipes and their ingredients";
            var savedRecipes = await recipes.GetRecipesAsync(owner, token, forMealPlan: true);
            operation = "generate your meal plan";
            var today = DateOnly.FromDateTime(DateTime.Today);
            var plan = await Task.Run(() => DailyMealPlanner.Generate(profile, savedRecipes, today, token), token);
            token.ThrowIfCancellationRequested();
            if (client.Auth.CurrentUser?.Id == owner) Plan = plan;
            else Message = "Your sign-in changed. Generate a new plan.";
        }
        catch (Exception) when (token.IsCancellationRequested) { }
        catch (PlannerInputException ex) { Message = ex.Message; }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Meal planner could not {Operation}.", operation);
            Message = $"Could not {operation}. Please try again.";
        }
        finally
        {
            if (active == request) { active = null; RefreshBusy(); }
        }
    }

    private void RefreshBusy()
    {
        OnPropertyChanged(nameof(IsBusy));
        GenerateCommand.ChangeCanExecute();
    }
}
