using System.ComponentModel.DataAnnotations;

namespace MultiTenantMenu.Data.Dtos.MenuCategories
{
    public class CreateMenuCategoryDto
    {
        public int TenantId { get; set; }

        public int? ParentId { get; set; }

        [Required]
        public string Title { get; set; }

        public int SortOrder { get; set; } = 0;

        public bool IsActive { get; set; } = true;
        public IFormFile? Image { get; set; }

    }
}
