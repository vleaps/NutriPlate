using System.Text.Json.Serialization;

namespace NutriPlate.Models;

public sealed record Meal(
    [property: JsonPropertyName("meal_type")] string MealType,
    [property: JsonPropertyName("portion_size")] double PortionSize,
    [property: JsonPropertyName("recipe_id")] int? RecipeId,
    [property: JsonPropertyName("recipe_name")] string RecipeName,
    [property: JsonPropertyName("nutrition_per_portion")] NutritionalValues NutritionPerPortion)
{
    [JsonIgnore]
    public string Serving => PortionSize == 1 ? "1 portion" : $"{PortionSize:0.#} portions";

    public NutritionalValues CalculateNutrition() =>
        new(NutritionPerPortion.Calories * PortionSize, NutritionPerPortion.Protein * PortionSize,
            NutritionPerPortion.Carbohydrates * PortionSize, NutritionPerPortion.Fat * PortionSize);
}

public sealed record DailyTarget(string Name, string Unit, double? Planned, double? Target)
{
    [JsonIgnore]
    public string Comparison => $"{Format(Planned, "Unknown")} / {Format(Target, "Not set")}";
    private string Format(double? value, string missing) => value.HasValue ? $"{value:0.#} {Unit}" : missing;
}

public sealed record DailyMealPlan(DateOnly Date, IReadOnlyList<Meal> Meals, IReadOnlyList<DailyTarget> Targets)
{
    public int? Id { get; init; }

    public DailyMealPlan(DateOnly date, IReadOnlyList<Meal> meals, NutritionalValues targets)
        : this(date, meals, Array.Empty<DailyTarget>())
    {
        Targets = CompareWithTargets(targets);
    }

    public NutritionalValues CalculateDailyNutrition()
    {
        double? calories = 0, protein = 0, carbs = 0, fat = 0;
        foreach (var meal in Meals)
        {
            var values = meal.CalculateNutrition();
            calories += values.Calories;
            protein += values.Protein;
            carbs += values.Carbohydrates;
            fat += values.Fat;
        }
        return new(calories, protein, carbs, fat);
    }

    public DailyTarget[] CompareWithTargets(NutritionalValues targets)
    {
        var totals = CalculateDailyNutrition();
        return [
            new("Calories", "kcal", totals.Calories, targets.Calories), new("Protein", "g", totals.Protein, targets.Protein),
            new("Carbs", "g", totals.Carbohydrates, targets.Carbohydrates), new("Fat", "g", totals.Fat, targets.Fat)];
    }
}
