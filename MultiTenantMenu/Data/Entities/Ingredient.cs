using System.ComponentModel.DataAnnotations;

namespace MultiTenantMenu.Data.Entities
{
    public class Ingredient
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty; // مثلاً: "🧀 پنیر موزارلا"
        public int TenantId { get; set; }

        public bool IsActive { get; set; } = true;


        public Tenant Tenant { get; set; } = null!; // رابطه با تننت

        // رابطه چند به چند با غذاها
        public ICollection<MenuItemIngredient> MenuItemIngredients { get; set; } = new List<MenuItemIngredient>();
    }

}
