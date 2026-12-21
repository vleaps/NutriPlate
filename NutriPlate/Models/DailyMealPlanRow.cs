using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace NutriPlate.Models;

[Table("daily_meal_plans")]
public sealed class DailyMealPlanRow : BaseModel
{
    [PrimaryKey("id",false)]
    public int Id { get; set; }

    [Column("user_id")]
    public string UserId { get; set; } = "";

    [Column("date")]
    public DateOnly Date { get; set; }

    [Column("meals")]
    public Meal[] Meals { get; set; } = [];

    [Column("targets")]
    public DailyTarget[] Targets { get; set; } = [];
}
