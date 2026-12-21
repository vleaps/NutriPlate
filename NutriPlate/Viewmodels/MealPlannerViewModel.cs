using Microsoft.Extensions.Logging;
using NutriPlate.Models;
using NutriPlate.Services;
using Supabase.Postgrest.Exceptions;

namespace NutriPlate.ViewModels;

public sealed class MealPlannerViewModel : BindableObject
{
    private readonly Supabase.Client client;
    private readonly RecipeService recipes;
    private readonly MealPlanStore store;
    private readonly ILogger<MealPlannerViewModel> logger;
    private CancellationTokenSource? active;
    private string? planOwner;
    private bool isSaved;

    public MealPlannerViewModel(Supabase.Client client, RecipeService recipes, MealPlanStore store, ILogger<MealPlannerViewModel> logger)
    {
        this.client = client;
        this.recipes = recipes;
        this.store = store;
        this.logger = logger;
        GenerateCommand = new Command(async () => await GenerateAsync(), () => !IsBusy);
        SaveCommand = new Command(async () => await SaveAsync(), () => !IsBusy && CanOfferSave);
        LoadCommand = new Command(async () => await OpenAsync(), () => !IsBusy);
    }

    public Command GenerateCommand { get; }
    public Command SaveCommand { get; }
    public Command LoadCommand { get; }
    public bool IsBusy => active != null;
    public string Message { get; private set { field = value; OnPropertyChanged(); } } = "";
    public DailyMealPlan? Plan { get; private set; }
    public bool HasPlan => Plan != null;
    public bool CanOfferSave => HasPlan && !isSaved;
    public bool LoadFailed { get; private set { field = value; OnPropertyChanged(); } }

    private void ShowPlan(DailyMealPlan? plan, string? owner, bool saved)
    {
        Plan = plan;
        planOwner = owner;
        isSaved = saved;
        OnPropertyChanged(nameof(Plan));
        OnPropertyChanged(nameof(HasPlan));
        OnPropertyChanged(nameof(CanOfferSave));
        SaveCommand.ChangeCanExecute();
    }

    public void Clear()
    {
        active?.Cancel();
        active = null;
        ShowPlan(null, null, false);
        Message = "";
        LoadFailed = false;
        RefreshBusy();
    }

    public Task OpenAsync()
    {
        Clear();
        return RunAsync(async (owner, token) =>
        {
            var latest = await store.LoadLatestAsync(owner, token);
            EnsureCurrent(owner, token);
            ShowPlan(latest, owner, saved: latest != null);
            Message = latest == null ? "" : "Latest saved plan. Meals and targets are shown as saved.";
        }, () => "load your saved meal plan", loading: true);
    }

    private Task GenerateAsync()
    {
        var operation = "load your nutritional profile";
        return RunAsync(async (owner, token) =>
        {
            ShowPlan(null, null, false);
            var profiles = await client.From<NutritionProfile>().Where(p => p.UserId == owner).Get(token);
            var profile = profiles.Models.SingleOrDefault()
                ?? throw new PlannerInputException("Save your nutritional profile before generating a plan.");
            operation = "load your recipes and their ingredients";
            var savedRecipes = await recipes.GetRecipesAsync(owner, token, forMealPlan: true);
            operation = "generate your meal plan";
            var today = DateOnly.FromDateTime(DateTime.Today);
            var plan = await Task.Run(() => DailyMealPlanner.GeneratePlan(profile, savedRecipes, today, token), token);
            EnsureCurrent(owner, token);
            ShowPlan(plan, owner, saved: false);
        }, () => operation);
    }

    private Task SaveAsync() => RunAsync(async (owner, token) =>
    {
        if (Plan is not { } plan || isSaved) return;
        if (owner != planOwner)
        {
            ShowPlan(null, null, false);
            throw new PlannerInputException("Your sign-in changed. Generate a new plan.");
        }
        var savedPlan = await store.SaveAsync(owner, plan, token);
        EnsureCurrent(owner, token);
        ShowPlan(savedPlan, owner, saved: true);
        Message = "Meal plan saved.";
    }, () => "save your meal plan");

    private async Task RunAsync(Func<string, CancellationToken, Task> action, Func<string> operation, bool loading = false)
    {
        if (IsBusy) return;
        var owner = client.Auth.CurrentUser?.Id;
        if (string.IsNullOrEmpty(owner))
        {
            ShowPlan(null, null, false);
            Message = "Sign in to use the meal planner.";
            return;
        }
        using var request = new CancellationTokenSource();
        active = request;
        RefreshBusy();
        LoadFailed = false;
        Message = "";
        try
        {
            await action(owner, request.Token);
        }
        catch (Exception) when (request.IsCancellationRequested) { }
        catch (PlannerInputException ex) { Message = ex.Message; }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Meal planner could not {Operation}.", operation());
            LoadFailed = loading;
            Message = ex is PostgrestException pg && pg.Content?.Contains("daily_meal_plans") == true &&
                (pg.Content.Contains("PGRST205") || pg.Content.Contains("42P01"))
                ? "Set up the daily_meal_plans table in Supabase to save and reopen meal plans."
                : $"Could not {operation()}. Please try again.";
        }
        finally
        {
            if (active == request) { active = null; RefreshBusy(); }
        }
    }

    private void EnsureCurrent(string owner, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (client.Auth.CurrentUser?.Id != owner)
        {
            ShowPlan(null, null, false);
            throw new PlannerInputException("Your sign-in changed. Reopen the meal planner.");
        }
    }

    private void RefreshBusy()
    {
        OnPropertyChanged(nameof(IsBusy));
        GenerateCommand.ChangeCanExecute();
        SaveCommand.ChangeCanExecute();
        LoadCommand.ChangeCanExecute();
    }
}
