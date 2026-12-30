using System.ComponentModel.DataAnnotations;

namespace MultiTenantMenu.Data.Dtos.MenuItems
{
    public class EditMenuItemDto
    {
        [Required]
        public int Id { get; set; }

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

        public int SortOrder { get; set; }

        public bool IsActive { get; set; }
        public string? CurrentImage { get; set; }
        public bool IsAvalable { get; set; } = true;
        public string? Tag { get; set; }

        public IFormFile? Image { get; set; }
        public bool RemoveImage { get; set; }
        public List<int> SelectedIngredientIds { get; set; } = new();

    }
}

