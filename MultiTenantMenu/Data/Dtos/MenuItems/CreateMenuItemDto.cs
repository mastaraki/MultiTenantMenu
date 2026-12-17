using System.ComponentModel.DataAnnotations;

namespace MultiTenantMenu.Data.Dtos.MenuItems
{
    public class CreateMenuItemDto
    {
        [Required]
        public int TenantId { get; set; }

        [Required]
        public int MenuCategoryId { get; set; }

        [Required]
        public string Name { get; set; }

        public string? Description { get; set; }

        public decimal Price { get; set; }
        public string? CalorieCount { get; set; }
        public int? EvaporationDurationMinutes { get; set; } = 0;

        public int SortOrder { get; set; } = 0;
        public bool IsAvalable { get; set; } = true;
        public string? Tag { get; set; }

        public bool IsActive { get; set; } = true;

        public IFormFile? Image { get; set; }

        public List<int> SelectedIngredientIds { get; set; } = new();


    }
}

