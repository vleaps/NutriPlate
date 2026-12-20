namespace NutriPlate.Models;

public sealed record PlannedMeal(int Number, string RecipeName, double Portions, NutritionalValues Nutrition)
{
    public string Serving => Portions == 1 ? "1 portion" : $"{Portions:0.#} portions";
}

public sealed record DailyTarget(string Name, string Unit, double? Planned, double? Target)
{
    public string Comparison => $"{Format(Planned, "Unknown")} / {Format(Target, "Not set")}";
    private string Format(double? value, string missing) => value.HasValue ? $"{value:0.#} {Unit}" : missing;
}

public sealed record DailyMealPlan(DateOnly Date, IReadOnlyList<PlannedMeal> Meals, IReadOnlyList<DailyTarget> Targets);
