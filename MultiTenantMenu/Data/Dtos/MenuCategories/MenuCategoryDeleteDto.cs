namespace MultiTenantMenu.Data.Dtos.MenuCategories
{
    public class MenuCategoryDeleteDto
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public int TenantId { get; set; }
        public string TenantName { get; set; }
        public string? ImagePath { get; set; }
    }


}
