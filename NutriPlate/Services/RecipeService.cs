using NutriPlate.Models;
using Supabase.Postgrest;
using Supabase.Postgrest.Exceptions;

namespace NutriPlate.Services;

public sealed class RecipeService(Supabase.Client client)
{
    public string? UserId => client.Auth.CurrentUser?.Id;

    private const string RecipeFields = "id,name,image_url,number_of_portions,preparation_steps";
    private const string FoodFields = "id,name,calories,protein,carbohydrates,fat";
    private const string RecipeColumns = RecipeFields + ",ingredients(food_id,quantity_grams,foods(" + FoodFields + "))";
    private const string PlannerColumns = RecipeFields + ",ingredients(food_id,quantity_grams,foods(" + FoodFields + ",allergens)),ingredient_count:ingredients(count)";

    public async Task<List<Recipe>> GetRecipesAsync(string userId, CancellationToken token, bool forMealPlan = false)
    {
        // Compare the embedded list with its full count before screening a recipe for a plan.
        var columns = forMealPlan ? PlannerColumns : RecipeColumns;
        var recipes = new List<Recipe>();
        while (true)
        {
            var query = client.From<Recipe>().Select(columns).Where(recipe => recipe.UserId == userId);
            if (recipes.Count > 0)
            {
                var lastId = recipes[^1].Id;
                query = query.Where(recipe => recipe.Id < lastId);
            }
            var page = await query.Order("id", Constants.Ordering.Descending).Limit(200).Get(token);
            if (page.Models.Count == 0) return recipes;
            recipes.AddRange(page.Models);
        }
    }

    public async Task<List<Food>> GetFoodsAsync(CancellationToken token)
    {
        var foods = new List<Food>();
        while (true)
        {
            var query = client.From<Food>().Select("id,name");
            if (foods.Count > 0)
            {
                var lastId = foods[^1].Id;
                query = query.Where(food => food.Id > lastId);
            }
            var page = await query.Order("id", Constants.Ordering.Ascending).Limit(200).Get(token);
            if (page.Models.Count == 0) return foods.OrderBy(food => food.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
            foods.AddRange(page.Models);
        }
    }

    public async Task<bool> DeleteRecipeAsync(int recipeId, string owner, CancellationToken token)
    {
        if (owner != UserId) throw new InvalidOperationException("Sign in again to continue.");
        var response = await client.From<Recipe>().Select("id")
            .Where(r => r.Id == recipeId && r.UserId == owner)
            .Delete(new QueryOptions { Returning = QueryOptions.ReturnType.Representation }, token);
        return response.Models.Any(r => r.Id == recipeId);
    }

    public async Task UpdateRecipeAsync(Recipe original, Recipe draft, string owner, CancellationToken token)
    {
        if (owner != UserId) throw new InvalidOperationException("Sign in again to continue.");
        if (draft.Ingredients.Count == 0) throw new ArgumentException("Add at least one ingredient.");

        var id = original.Id;
        var current = await client.From<Recipe>().Select(RecipeColumns)
            .Where(r => r.Id == id && r.UserId == owner).Single(token)
            ?? throw new RecipeDraftConflictException("This recipe is no longer available. Reopen Meals.");

        // After a lost response, some changes may already match the draft.
        var before = original.Ingredients.ToDictionary(i => i.FoodId, i => i.Grams);
        var stored = current.Ingredients.ToDictionary(i => i.FoodId, i => i.Grams);
        var wanted = draft.Ingredients.ToDictionary(i => i.FoodId, i => i.Grams);
        foreach (var foodId in before.Keys.Union(stored.Keys).Union(wanted.Keys))
        {
            var grams = stored.GetValueOrDefault(foodId); // Positive grams make zero an absent row.
            if (grams != before.GetValueOrDefault(foodId) && grams != wanted.GetValueOrDefault(foodId))
                throw EditConflict();
        }

        if (!SameDetails(current, draft))
        {
            if (!SameDetails(current, original)) throw EditConflict();
            draft.Id = id;
            draft.UserId = owner;
            var query = client.From<Recipe>().Where(r => r.Id == id && r.UserId == owner)
                .Filter("name", Constants.Operator.Equals, current.Name)
                .Filter("number_of_portions", Constants.Operator.Equals, current.Portions)
                .Filter("image_url", current.ImageUrl == null ? Constants.Operator.Is : Constants.Operator.Equals, current.ImageUrl ?? "null")
                .Filter("preparation_steps", Constants.Operator.Equals, TextArrayLiteral(current.Steps));
            var changed = await query.Update(draft, cancellationToken: token);
            if (changed.Models.Count != 1) throw EditConflict();
        }

        // Add replacements before removing any existing ingredients.
        var additions = wanted.Where(i => !stored.ContainsKey(i.Key)).Select(i => new IngredientRow
        {
            RecipeId = id, UserId = owner, FoodId = i.Key, Grams = i.Value
        }).ToList();
        if (additions.Count > 0) await client.From<IngredientRow>().Insert(additions, cancellationToken: token);

        foreach (var (foodId, grams) in stored)
        {
            var newGrams = wanted.GetValueOrDefault(foodId);
            if (grams == newGrams) continue;
            var row = client.From<IngredientRow>().Where(i => i.RecipeId == id && i.UserId == owner
                && i.FoodId == foodId && i.Grams == grams);
            var change = newGrams == 0
                ? await row.Delete(cancellationToken: token)
                : await row.Set(i => i.Grams, newGrams).Update(cancellationToken: token);
            if (change.Models.Count != 1) throw EditConflict();
        }
    }

    private static bool SameDetails(Recipe a, Recipe b) => a.Name == b.Name && a.ImageUrl == b.ImageUrl
        && a.Portions == b.Portions && a.Steps.SequenceEqual(b.Steps);

    private static string TextArrayLiteral(string[] steps) =>
        "{" + string.Join(",", steps.Select(step => "\"" + step.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"")) + "}";

    private static RecipeDraftConflictException EditConflict() =>
        new("The saved recipe changed, or editing is restricted. Reopen it from Meals to see the latest version.");

    public async Task<int> InsertRecipeAsync(Recipe recipe, CancellationToken token)
    {
        recipe.UserId = UserId ?? throw new InvalidOperationException("Sign in to save a recipe.");
        var response = await client.From<Recipe>().Insert(recipe, cancellationToken: token);
        return response.Models.Single().Id;
    }

    public async Task SaveIngredientsAsync(int recipeId, string owner, IReadOnlyList<RecipeIngredient> ingredients,
        bool resuming, CancellationToken token)
    {
        if (owner != UserId) throw new InvalidOperationException("Sign in again to continue.");
        if (ingredients.Count == 0) throw new ArgumentException("Add at least one ingredient.");
        if (resuming && await IngredientsAlreadySavedAsync(recipeId, owner, ingredients, token)) return;

        var rows = ingredients.Select(i => new IngredientRow
        {
            RecipeId = recipeId, UserId = owner, FoodId = i.FoodId, Grams = i.Grams
        }).ToList();
        try
        {
            await client.From<IngredientRow>().Insert(rows,
                new QueryOptions { Returning = QueryOptions.ReturnType.Minimal }, token);
        }
        catch (PostgrestException ex) when (ex.StatusCode == 409)
        {
            if (!await IngredientsAlreadySavedAsync(recipeId, owner, ingredients, token)) throw;
        }
    }

    private async Task<bool> IngredientsAlreadySavedAsync(int recipeId, string owner,
        IReadOnlyList<RecipeIngredient> ingredients, CancellationToken token)
    {
        var saved = await client.From<Recipe>().Select(RecipeColumns)
            .Where(r => r.UserId == owner && r.Id == recipeId).Single(token);
        if (saved == null) throw new RecipeDraftConflictException("This recipe is no longer available. Return to Meals.");
        if (saved.Ingredients.Count == 0) return false;

        var actual = saved.Ingredients.Select(i => (i.FoodId, i.Grams)).OrderBy(i => i.FoodId);
        var expected = ingredients.Select(i => (i.FoodId, i.Grams)).OrderBy(i => i.FoodId);
        if (!actual.SequenceEqual(expected))
            throw new RecipeDraftConflictException("This recipe already has ingredients. Reopen it from Meals to see them.");
        return true;
    }
}

public sealed class RecipeDraftConflictException(string message) : Exception(message);
