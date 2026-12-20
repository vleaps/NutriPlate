using System.Globalization;
using NutriPlate.Models;

namespace NutriPlate.ViewModels;

public sealed class FoodDetailsViewModel : BindableObject
{
    private Food? food;
    public bool HasFood => food is not null;
    public string Message => HasFood ? string.Empty : "Food details are unavailable. Go back and select a food.";
    public string Name => food?.Name ?? string.Empty;
    public string ImageUrl => food?.Image_url ?? string.Empty;
    public string Category => string.IsNullOrWhiteSpace(food?.Category) ? "Category not available" : food.Category;
    public string Calories => Format(food?.Calories, "kcal");
    public string Protein => Format(food?.Protein, "g");
    public string Carbohydrates => Format(food?.Carbohydrates, "g");
    public string Fat => Format(food?.Fat, "g");
    public string Allergens => Join(food?.Allergens);
    public string DietaryLabels => Join(food?.Dietary_labels);

    public void ShowFood(Food? selectedFood)
    {
        food = selectedFood;
        foreach (var name in new[] { nameof(HasFood), nameof(Message), nameof(Name), nameof(ImageUrl), nameof(Category), nameof(Calories), nameof(Protein), nameof(Carbohydrates), nameof(Fat), nameof(Allergens), nameof(DietaryLabels) })
            OnPropertyChanged(name);
    }

    private static string Format(float? value, string unit) => value.HasValue ? $"{value.Value.ToString("0.##", CultureInfo.CurrentCulture)} {unit}" : "Not available";
    private static string Join(string[]? values)
    {
        var items = (values ?? []).Where(value => !string.IsNullOrWhiteSpace(value)).Select(value => value.Trim()).ToArray();
        return items.Length == 0 ? "Not specified" : string.Join(", ", items);
    }
}
