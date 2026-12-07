using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Microsoft.Extensions.Logging;
using NutriPlate.Models;

namespace NutriPlate.ViewModels;

public sealed class NutritionProfileViewModel : BindableObject
{
    private readonly Supabase.Client supabase;
    private readonly ILogger<NutritionProfileViewModel> logger;
    private bool isBusy, hasProfile;
    private string? loadedUserId;
    private string calorieTarget = "", proteinTarget = "", carbohydrateTarget = "", fatTarget = "", mealsPerDay = "";
    private string preferences = "", allergies = "", avoidedIngredients = "", message = "";

    public NutritionProfileViewModel(Supabase.Client supabase, ILogger<NutritionProfileViewModel> logger)
    {
        this.supabase = supabase;
        this.logger = logger;
        SaveCommand = new Command(async () => await SaveAsync(), () => CanSave);
        RetryCommand = new Command(async () => await LoadAsync(), () => !IsBusy);
    }

    public ICommand SaveCommand { get; }
    public ICommand RetryCommand { get; }
    public bool IsBusy { get => isBusy; private set { if (Set(ref isBusy, value)) { OnPropertyChanged(nameof(CanSave)); OnPropertyChanged(nameof(IsNotBusy)); RefreshCommands(); } } }
    public bool IsNotBusy => !IsBusy;
    public bool CanSave => hasProfile && !IsBusy;
    public string CalorieTarget { get => calorieTarget; set => Set(ref calorieTarget, value); }
    public string ProteinTarget { get => proteinTarget; set => Set(ref proteinTarget, value); }
    public string CarbohydrateTarget { get => carbohydrateTarget; set => Set(ref carbohydrateTarget, value); }
    public string FatTarget { get => fatTarget; set => Set(ref fatTarget, value); }
    public string MealsPerDay { get => mealsPerDay; set => Set(ref mealsPerDay, value); }
    public string Preferences { get => preferences; set => Set(ref preferences, value); }
    public string Allergies { get => allergies; set => Set(ref allergies, value); }
    public string AvoidedIngredients { get => avoidedIngredients; set => Set(ref avoidedIngredients, value); }
    public string Message { get => message; private set => Set(ref message, value); }

    private string savedCalorieTarget = "Not set", savedProteinTarget = "Not set", savedCarbohydrateTarget = "Not set", savedFatTarget = "Not set";
    public string SavedCalorieTarget { get => savedCalorieTarget; private set => Set(ref savedCalorieTarget, value); }
    public string SavedProteinTarget { get => savedProteinTarget; private set => Set(ref savedProteinTarget, value); }
    public string SavedCarbohydrateTarget { get => savedCarbohydrateTarget; private set => Set(ref savedCarbohydrateTarget, value); }
    public string SavedFatTarget { get => savedFatTarget; private set => Set(ref savedFatTarget, value); }

    private void ShowSavedTargets(NutritionProfile? profile)
    {
        SavedCalorieTarget = profile?.CalorieTarget is { } calories ? $"{calories.ToString(CultureInfo.CurrentCulture)} kcal" : "Not set";
        SavedProteinTarget = profile?.ProteinTarget is { } protein ? $"{protein.ToString(CultureInfo.CurrentCulture)} g" : "Not set";
        SavedCarbohydrateTarget = profile?.CarbohydrateTarget is { } carbohydrates ? $"{carbohydrates.ToString(CultureInfo.CurrentCulture)} g" : "Not set";
        SavedFatTarget = profile?.FatTarget is { } fat ? $"{fat.ToString(CultureInfo.CurrentCulture)} g" : "Not set";
    }
    private bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        OnPropertyChanged(name);
        return true;
    }

    private void RefreshCommands()
    {
        ((Command)SaveCommand).ChangeCanExecute();
        ((Command)RetryCommand).ChangeCanExecute();
    }

    public async Task LoadAsync()
    {
        if (IsBusy) return;
        IsBusy = true;
        CalorieTarget = ProteinTarget = CarbohydrateTarget = FatTarget = MealsPerDay = string.Empty;
        Preferences = Allergies = AvoidedIngredients = string.Empty;
        ShowSavedTargets(null);
        hasProfile = false;
        loadedUserId = null;
        Message = "";
        try
        {
            var userId = supabase.Auth.CurrentUser?.Id;
            if (string.IsNullOrEmpty(userId)) { Message = "Please log in to view your profile."; return; }
            var result = await supabase.From<NutritionProfile>().Where(p => p.UserId == userId).Get();
            if (supabase.Auth.CurrentUser?.Id != userId) { Message = "Your session changed. Please reload your profile."; return; }
            var profile = result.Models.SingleOrDefault();
            if (profile is null) { Message = "No profile was found. Check that the signup trigger and existing-user backfill have run."; return; }
            ShowSavedTargets(profile);
            CalorieTarget = Format(profile.CalorieTarget);
            ProteinTarget = Format(profile.ProteinTarget);
            CarbohydrateTarget = Format(profile.CarbohydrateTarget);
            FatTarget = Format(profile.FatTarget);
            MealsPerDay = profile.MealsPerDay?.ToString(CultureInfo.CurrentCulture) ?? "";
            Preferences = string.Join(", ", profile.DietaryPreferences ?? []);
            Allergies = string.Join(", ", profile.Allergies ?? []);
            AvoidedIngredients = string.Join(", ", profile.AvoidedIngredients ?? []);
            loadedUserId = userId;
            hasProfile = true;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not load nutritional profile.");
            Message = "Could not load your profile. Check your connection and try again.";
        }
        finally { IsBusy = false; }
    }

    private async Task SaveAsync()
    {
        if (!CanSave) return;
        if (!TryTarget(CalorieTarget, out var calories) || !TryTarget(ProteinTarget, out var protein) ||
            !TryTarget(CarbohydrateTarget, out var carbohydrates) || !TryTarget(FatTarget, out var fat))
        {
            Message = "Targets must be non-negative numbers up to 999999.99, with at most two decimal places. Leave a field empty if unset.";
            return;
        }
        if (calories.HasValue && decimal.Truncate(calories.Value) != calories.Value)
        { Message = "Calories must be a whole number, or empty."; return; }
        int? meals = null;
        if (!string.IsNullOrWhiteSpace(MealsPerDay))
        {
            if (!int.TryParse(MealsPerDay, NumberStyles.Integer, CultureInfo.CurrentCulture, out var count) || count <= 0)
            { Message = "Meals per day must be a positive whole number, or empty."; return; }
            meals = count;
        }
        if (string.IsNullOrEmpty(loadedUserId) || supabase.Auth.CurrentUser?.Id != loadedUserId)
        { Message = "Your session changed. Please reload your profile."; return; }

        IsBusy = true;
        Message = "";
        try
        {
            var userId = loadedUserId;
            var profile = new NutritionProfile
            {
                UserId = userId,
                CalorieTarget = calories.HasValue ? (int)calories.Value : null,
                ProteinTarget = protein,
                CarbohydrateTarget = carbohydrates,
                FatTarget = fat,
                MealsPerDay = meals,
                DietaryPreferences = Split(Preferences),
                Allergies = Split(Allergies),
                AvoidedIngredients = Split(AvoidedIngredients)
            };
            var result = await supabase.From<NutritionProfile>().Where(p => p.UserId == userId).Update(profile);
            if (result.Models.Count == 1 && supabase.Auth.CurrentUser?.Id == userId)
            {
                ShowSavedTargets(result.Models[0]);
                Message = "Your profile has been saved.";
            }
            else
            {
                Message = "No profile was updated. Check that your profile exists and you have permission to update it.";
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not save nutritional profile.");
            Message = "Could not save your profile. Check your connection and try again.";
        }
        finally { IsBusy = false; }
    }

    private static string Format(decimal? value) => value?.ToString(CultureInfo.CurrentCulture) ?? "";
    private static string[] Split(string? value) => (value ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    private static bool TryTarget(string? text, out decimal? value)
    {
        value = null;
        if (string.IsNullOrWhiteSpace(text)) return true;
        if (!decimal.TryParse(text, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign | NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite, CultureInfo.CurrentCulture, out var number)
            || number < 0 || number > 999999.99m || decimal.Round(number, 2) != number) return false;
        value = number;
        return true;
    }
}
