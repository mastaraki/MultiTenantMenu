using System.ComponentModel.DataAnnotations;

namespace MultiTenantMenu.Data.Entities
{
    public class MenuCategory
    {
        public int Id { get; set; }

        public int TenantId { get; set; }

        [Required]
        public string Title { get; set; }

        public int? ParentId { get; set; }

        public int SortOrder { get; set; } = 0;

        public bool IsActive { get; set; } = true;
        public string? ImagePath { get; set; }

        // Navigation
        public Tenant Tenant { get; set; }

        public MenuCategory? Parent { get; set; }

        public ICollection<MenuCategory> Children { get; set; } = new List<MenuCategory>();

        public List<MenuItem> Items { get; set; } = new();
    }


}
