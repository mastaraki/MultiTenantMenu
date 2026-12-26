namespace MultiTenantMenu.Data.Dtos.MenuCategories
{
    public class MenuCategoryDto
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public int? ParentId { get; set; }
        public string ParentTitle { get; set; } // برای نمایش نام والد
        public int SortOrder { get; set; }
        public int Level { get; set; } // سطح دسته‌بندی (0: اصلی، 1: زیردسته و...)
        public string? ImagePath { get; set; }
        public int ItemCount { get; set; }
    }


}
