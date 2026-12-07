using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace NutriPlate.Models;

[Table("nutrition_profiles")]
public class NutritionProfile : BaseModel
{
    [PrimaryKey("user_id", false)]
    public string UserId { get; set; } = string.Empty;
    [Column("calorie_target")] public int? CalorieTarget { get; set; }
    [Column("protein_target")] public decimal? ProteinTarget { get; set; }
    [Column("carbohydrate_target")] public decimal? CarbohydrateTarget { get; set; }
    [Column("fat_target")] public decimal? FatTarget { get; set; }
    [Column("dietary_preferences")] public string[] DietaryPreferences { get; set; } = [];
    [Column("allergies")] public string[] Allergies { get; set; } = [];
    [Column("avoided_ingredients")] public string[] AvoidedIngredients { get; set; } = [];
    [Column("meals_per_day")] public int? MealsPerDay { get; set; }
}
