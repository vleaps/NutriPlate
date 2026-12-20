using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace NutriPlate.Models;

[Table("ingredients")]
public sealed class IngredientRow : BaseModel
{
    [PrimaryKey("recipe_id", true)]
    public int RecipeId { get; set; }
    [PrimaryKey("food_id", true)]
    public int FoodId { get; set; }
    [Column("user_id")]
    public string UserId { get; set; } = "";
    [Column("quantity_grams")]
    public decimal Grams { get; set; }
}
