using System.Collections.ObjectModel;
using NutriPlate.Models;

namespace NutriPlate.ViewModels;

public class FoodsViewModel : BindableObject
{
    private readonly Supabase.Client supabase;
    private bool isLoading;
    private string errorMessage = string.Empty;

    public ObservableCollection<Food> Foods { get; } = new();

    private const string AllCategories = "No categories";
    private readonly List<Food> allFoods = new();
    private string searchText = string.Empty;
    private string selectedCategory = AllCategories;
    public ObservableCollection<string> Categories { get; } = new() { AllCategories };

    public string SearchText
    {
        get => searchText;
        set
        {
            value ??= string.Empty;
            if (searchText == value) return;
            searchText = value;
            OnPropertyChanged();
            ApplyFilters();
        }
    }

    private const string AllDietaryLabels = "No dietary labels";
    private string selectedDietaryLabel = AllDietaryLabels;
    public ObservableCollection<string> DietaryLabels { get; } = new() { AllDietaryLabels };

    public string SelectedDietaryLabel
    {
        get => selectedDietaryLabel;
        set
        {
            value ??= AllDietaryLabels;
            if (selectedDietaryLabel == value) return;
            selectedDietaryLabel = value;
            OnPropertyChanged();
            ApplyFilters();
        }
    }
    public string SelectedCategory
    {
        get => selectedCategory;
        set
        {
            value ??= AllCategories;
            if (selectedCategory == value) return;
            selectedCategory = value;
            OnPropertyChanged();
            ApplyFilters();
        }
    }

    private void ApplyFilters()
    {
        var term = SearchText.Trim();
        var matches = allFoods.Where(food =>
            (term.Length == 0 || (food.Name?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false)) &&
            (SelectedCategory == AllCategories || string.Equals(food.Category?.Trim(), SelectedCategory, StringComparison.OrdinalIgnoreCase)) &&
            (SelectedDietaryLabel == AllDietaryLabels || (food.Dietary_labels?.Any(label => string.Equals(label?.Trim(), SelectedDietaryLabel, StringComparison.OrdinalIgnoreCase)) ?? false)));
        Foods.Clear();
        foreach (var food in matches) Foods.Add(food);
    }


    public bool IsLoading
    {
        get => isLoading;
        private set
        {
            isLoading = value;
            OnPropertyChanged();
        }
    }

    public string ErrorMessage
    {
        get => errorMessage;
        private set
        {
            errorMessage = value;
            OnPropertyChanged();
        }
    }

    public FoodsViewModel(Supabase.Client supabase)
    {
        this.supabase = supabase;
    }

    public async Task LoadFoodsAsync()
    {
        if (IsLoading)
            return;

        IsLoading = true;
        ErrorMessage = string.Empty;

        try
        {
            var response = await supabase.From<Food>().Get();

            var previousCategory = SelectedCategory;
            var previousDietaryLabel = SelectedDietaryLabel;
            var categories = response.Models.Select(food => food.Category?.Trim())
                .Where(category => !string.IsNullOrEmpty(category) && !string.Equals(category, AllCategories, StringComparison.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(category => category, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
            allFoods.Clear();
            allFoods.AddRange(response.Models);
            Categories.Clear();
            Categories.Add(AllCategories);
            foreach (var category in categories) Categories.Add(category!);
            SelectedCategory = Categories.FirstOrDefault(category => string.Equals(category, previousCategory, StringComparison.OrdinalIgnoreCase)) ?? AllCategories;
            // Clearing the item list clears the native picker even when the value has not changed.
            OnPropertyChanged(nameof(SelectedCategory));
            var labels = response.Models.SelectMany(food => food.Dietary_labels ?? Array.Empty<string>())
                .Select(label => label?.Trim())
                .Where(label => !string.IsNullOrEmpty(label) && !string.Equals(label, AllDietaryLabels, StringComparison.OrdinalIgnoreCase))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(label => label, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
            DietaryLabels.Clear();
            DietaryLabels.Add(AllDietaryLabels);
            foreach (var label in labels) DietaryLabels.Add(label!);
            SelectedDietaryLabel = DietaryLabels.FirstOrDefault(label => string.Equals(label, previousDietaryLabel, StringComparison.OrdinalIgnoreCase)) ?? AllDietaryLabels;
            OnPropertyChanged(nameof(SelectedDietaryLabel));
            ApplyFilters();
        }
        catch (Exception)
        {
            ErrorMessage = "Could not load foods. Check your connection and try again.";
        }
        finally
        {
            IsLoading = false;
        }
    }
}
