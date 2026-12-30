namespace MultiTenantMenu.Data.Dtos.MenuCategories
{
    public class EditMenuCategoryDto
    {
        public int Id { get; set; }
        public int TenantId { get; set; }
        public int? ParentId { get; set; }
        public string Title { get; set; }
        public int SortOrder { get; set; }
        public bool IsActive { get; set; }
        public IFormFile? Image { get; set; }
        public string? CurrentImagePath { get; set; }
        public bool RemoveImage { get; set; }
    }
}
