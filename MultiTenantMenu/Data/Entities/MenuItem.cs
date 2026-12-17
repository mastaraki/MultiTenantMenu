using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MultiTenantMenu.Data.Entities
{
    public class MenuItem
    {
        public int Id { get; set; }

        public int TenantId { get; set; }

        public int MenuCategoryId { get; set; }

        [Required]
        public string Name { get; set; }

        public string? Description { get; set; }

        public decimal Price { get; set; }

        public string? ImagePath { get; set; }
        public bool IsAvalable { get; set; } = true;
        public string? Tag { get; set; }

        public string? CalorieCount { get; set; }
        public int? EvaporationDurationMinutes { get; set; }

        public bool IsActive { get; set; } = true;

        public int SortOrder { get; set; } = 0;


        // Navigation
        [ForeignKey(nameof(MenuCategoryId))]
        public MenuCategory MenuCategory { get; set; }

        public Tenant Tenant { get; set; }

        public ICollection<MenuItemIngredient> MenuItemIngredients { get; set; } = new List<MenuItemIngredient>();

    }

}
