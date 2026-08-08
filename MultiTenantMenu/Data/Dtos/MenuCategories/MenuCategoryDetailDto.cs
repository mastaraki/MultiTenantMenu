namespace MultiTenantMenu.Data.Dtos.MenuCategories
{
    public class MenuCategoryDetailDto
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string TenantName { get; set; } // نام رستوران
        public string ParentTitle { get; set; } // نام دسته والد
        public int SortOrder { get; set; }
        public bool IsActive { get; set; }
        public string ImagePath { get; set; } // مسیر تصویر
        public DateTime CreatedDate { get; set; } // تاریخ ایجاد
    }


}
