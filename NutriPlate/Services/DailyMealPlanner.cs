using System.Text.RegularExpressions;
using NutriPlate.Models;

namespace NutriPlate.Services;

public static class DailyMealPlanner
{
    // Prefer a whole portion when multiple serving sizes score equally.
    private static readonly double[] PortionSizes = [1, 0.5, 1.5, 2];
    private static readonly NutritionalValues Zero = new(0, 0, 0, 0);

    public static DailyMealPlan Generate(NutritionProfile profile, IEnumerable<Recipe> recipes, DateOnly date, CancellationToken token)
    {
        if (profile.Allergies == null || profile.Allergies.Any(a => string.IsNullOrWhiteSpace(a) || Normalize(a).Length == 0))
            throw new PlannerInputException("Open Nutritional Profile, review your allergies and save before generating a plan.");
        var allergies = Terms(profile.Allergies);
        var avoided = Terms(profile.AvoidedIngredients ?? []);
        var goals = new NutritionalValues(profile.CalorieTarget, (double?)profile.ProteinTarget,
            (double?)profile.CarbohydrateTarget, (double?)profile.FatTarget);
        if (goals == NutritionalValues.Unavailable)
            throw new PlannerInputException("Save at least one daily nutritional target in Nutritional Profile.");
        var count = profile.MealsPerDay ?? 3;
        if (count < 1) throw new PlannerInputException("Save a positive number of meals per day in Nutritional Profile.");

        var choices = new List<(Recipe Recipe, NutritionalValues Nutrition)>();
        foreach (var recipe in recipes)
        {
            token.ThrowIfCancellationRequested();
            if (recipe.IsUnfinished || recipe.IngredientCounts is not [{ Count: var fullCount }] ||
                fullCount != recipe.Ingredients.Count || !recipe.Ingredients.All(i => Allowed(i.Food, allergies, avoided))) continue;
            var nutrition = recipe.NutritionPerPortion;
            if (double.IsFinite(Score(nutrition, goals, 1))) choices.Add((recipe, nutrition));
        }

        if (choices.Count < count)
            throw new PlannerInputException($"Your profile calls for {count} meals. {choices.Count} recipes qualify after checking allergies, ingredients, and targets. Add more matching recipes or change meals per day.");

        var meals = new List<PlannedMeal>(count);
        var totals = Zero;
        for (var slot = 1; slot <= count; slot++)
        {
            token.ThrowIfCancellationRequested();
            var best = double.PositiveInfinity;
            var bestIndex = 0;
            var bestPortions = 1d;
            for (var index = 0; index < choices.Count; index++)
            {
                foreach (var portions in PortionSizes)
                {
                    var proposed = Add(totals, choices[index].Nutrition, portions);
                    var score = Score(proposed, goals, (double)slot / count);
                    if (score >= best) continue;
                    best = score;
                    bestIndex = index;
                    bestPortions = portions;
                }
            }

            var choice = choices[bestIndex];
            choices.RemoveAt(bestIndex);
            meals.Add(new(slot, choice.Recipe.Name, bestPortions, Add(Zero, choice.Nutrition, bestPortions)));
            totals = Add(totals, choice.Nutrition, bestPortions);
        }
        return new(date, meals, (DailyTarget[])[
            new("Calories", "kcal", totals.Calories, goals.Calories), new("Protein", "g", totals.Protein, goals.Protein),
            new("Carbs", "g", totals.Carbohydrates, goals.Carbohydrates), new("Fat", "g", totals.Fat, goals.Fat)]);
    }

    private static NutritionalValues Add(NutritionalValues total, NutritionalValues meal, double portions) =>
        new(total.Calories + meal.Calories * portions, total.Protein + meal.Protein * portions,
            total.Carbohydrates + meal.Carbohydrates * portions, total.Fat + meal.Fat * portions);

    private static double Score(NutritionalValues value, NutritionalValues target, double fraction) =>
        Error(value.Calories, target.Calories, fraction) + Error(value.Protein, target.Protein, fraction) +
        Error(value.Carbohydrates, target.Carbohydrates, fraction) + Error(value.Fat, target.Fat, fraction);

    private static double Error(double? actual, double? target, double fraction)
    {
        if (target == null) return 0;
        if (actual is not double amount || !double.IsFinite(amount) || amount < 0) return double.PositiveInfinity;
        var deviation = (amount - target.Value * fraction) / Math.Max(1, target.Value);
        return deviation * deviation;
    }

    private static bool Allowed(Food? food, string[] allergies, string[] avoided)
    {
        if (food == null || string.IsNullOrWhiteSpace(food.Name)) return false;
        var name = Normalize(food.Name);
        if (avoided.Any(term => ContainsTerm(name, term))) return false;
        if (allergies.Length == 0) return true;
        if (food.Allergens == null || food.Allergens.Any(tag => string.IsNullOrWhiteSpace(tag) ||
            Normalize(tag) is "" or "unknown" or "unspecified" or "not available" or "not specified" or "n a")) return false;

        var labels = Terms(food.Allergens).Append(name);
        return !labels.Any(label => allergies.Any(allergy => ContainsTerm(label, allergy)
            || ContainsTerm(allergy, label) || MatchesGroup(allergy, label) || MatchesGroup(label, allergy)));
    }

    private static bool MatchesGroup(string group, string ingredient)
    {
        if (ContainsTerm(group, "tree nut")) return TreeNuts.Any(member => ContainsTerm(ingredient, member));
        if (ContainsTerm(group, "nut")) return ContainsTerm(ingredient, "peanut") || TreeNuts.Any(member => ContainsTerm(ingredient, member));
        return false;
    }

    private static readonly string[] TreeNuts = ["almond", "walnut", "cashew", "pecan", "pistachio", "hazelnut", "macadamia", "brazil nut"];
    private static string[] Terms(IEnumerable<string> values) => values.Where(s => !string.IsNullOrWhiteSpace(s))
        .Select(Normalize).Where(s => s.Length > 0).Distinct().ToArray();
    private static bool ContainsTerm(string text, string term) =>
        (" " + text + " ").Contains(" " + term + " ", StringComparison.Ordinal);

    private static string Normalize(string text)
    {
        var words = Regex.Matches(text.ToLowerInvariant(), @"[\p{L}\p{N}]+").Select(match => match.Value switch
        {
            "dairy" => "milk",
            "soya" or "soybean" or "soybeans" => "soy",
            var word when word.Length > 3 && word.EndsWith('s') && !word.EndsWith("ss", StringComparison.Ordinal) => word[..^1],
            var word => word
        });
        return string.Join(" ", words);
    }
}

public sealed class PlannerInputException(string message) : Exception(message);
