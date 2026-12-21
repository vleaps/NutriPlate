using System.Text.Json.Serialization;
using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace NutriPlate.Models;

[Table("recipes")]
public sealed class Recipe : BaseModel
{
    [PrimaryKey("id")]
    public int Id { get; set; }
    [Column("user_id")]
    public string UserId { get; set; } = "";
    [Column("name")]
    public string Name { get; set; } = "";
    [Column("image_url")]
    public string? ImageUrl { get; set; }
    [Column("number_of_portions")]
    public int Portions { get; set; }
    [Column("preparation_steps")]
    public string[] Steps { get; set; } = [];
    [Column("ingredients", ignoreOnInsert: true, ignoreOnUpdate: true)]
    public List<RecipeIngredient> Ingredients { get; set; } = [];

    [Column("ingredient_count", ignoreOnInsert: true, ignoreOnUpdate: true)]
    public List<IngredientCount>? IngredientCounts { get; set; }

    [JsonIgnore]
    public NutritionalValues NutritionPerPortion => CalculateNutritionPerPortion();

    public NutritionalValues CalculateNutritionPerPortion()
    {
        if (Portions <= 0 || Ingredients.Count == 0) return NutritionalValues.Unavailable;

        double? calories = 0, protein = 0, carbs = 0, fat = 0;
        foreach (var ingredient in Ingredients)
        {
            if (ingredient.Food is not { } food || ingredient.Grams <= 0)
                return NutritionalValues.Unavailable;

            var hundredsOfGrams = (double)ingredient.Grams / 100;
            calories += food.Calories * hundredsOfGrams;
            protein += food.Protein * hundredsOfGrams;
            carbs += food.Carbohydrates * hundredsOfGrams;
            fat += food.Fat * hundredsOfGrams;
        }
        return new(calories / Portions, protein / Portions, carbs / Portions, fat / Portions);
    }

    [JsonIgnore]
    public bool IsUnfinished => Ingredients.Count == 0;
    [JsonIgnore]
    public string ListName => IsUnfinished ? $"{Name} (unfinished)" : Name;
    [JsonIgnore]
    public bool HasImage => Uri.TryCreate(ImageUrl, UriKind.Absolute, out var url)
        && (url.Scheme == "https" || url.Scheme == "http");
    [JsonIgnore]
    public string StepsText => Steps.Length == 0 ? "No steps recorded." :
        string.Join(Environment.NewLine, Steps.Select((step, index) => $"{index + 1}. {step}"));
}

public sealed record IngredientCount([property: JsonPropertyName("count")] int Count);

public sealed record NutritionalValues(double? Calories, double? Protein, double? Carbohydrates, double? Fat)
{
    internal static NutritionalValues Unavailable { get; } = new(null, null, null, null);
}

public sealed class RecipeIngredient
{
    [JsonPropertyName("food_id")]
    public int FoodId { get; set; }
    [JsonPropertyName("quantity_grams")]
    public decimal Grams { get; set; }
    [JsonPropertyName("foods")]
    public Food? Food { get; set; }
    public string Description => $"{Food?.Name ?? $"Food #{FoodId}"} · {Grams:0.##} g";
}
