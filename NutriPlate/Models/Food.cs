using Supabase.Postgrest.Attributes;
using Supabase.Postgrest.Models;

namespace NutriPlate.Models
{
    [Table("foods")]
    public class Food:BaseModel
    {
        [PrimaryKey("id")]
        public int Id { get; set; }

        [Column("name")]
        public string Name { get; set; } = string.Empty;

        [Column("image_url")]
        public string Image_url { get; set; } = string.Empty;

        [Column("category")]
        public string Category { get; set; } = string.Empty;

        [Column("calories")]
        public float? Calories { get; set; }

        [Column("protein")]
        public float? Protein { get; set; }

        [Column("carbohydrates")]
        public float? Carbohydrates { get; set; }

        [Column("fat")]
        public float? Fat { get; set; }

        [Column("allergens")]
        public string[]? Allergens { get; set; }

        [Column("dietary_labels")]
        public string[] Dietary_labels { get; set; } = [];

    }
}
