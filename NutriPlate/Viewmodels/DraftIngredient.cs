using System.Globalization;
using NutriPlate.Models;

namespace NutriPlate.ViewModels;

public sealed class DraftIngredient(int foodId, Food? food, decimal grams)
{
    public int FoodId { get; } = foodId;
    public Food? Food { get; } = food;
    public string Name => Food?.Name ?? $"Food #{FoodId}";
    public string GramsText { get; set; } = grams.ToString("0.##", CultureInfo.CurrentCulture);

    public static bool TryParseGrams(string text, out decimal amount) =>
        decimal.TryParse(text, NumberStyles.AllowDecimalPoint, CultureInfo.CurrentCulture, out amount)
        && amount > 0 && amount <= 99999999.99m && decimal.Round(amount, 2) == amount;
}
