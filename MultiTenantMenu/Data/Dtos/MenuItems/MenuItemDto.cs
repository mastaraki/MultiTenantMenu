namespace MultiTenantMenu.Data.Dtos.MenuItems
{
    public class MenuItemDto
    {
        public int Id { get; set; }

        public string Name { get; set; }

        public string CategoryTitle { get; set; }

        public decimal Price { get; set; }

        public bool IsActive { get; set; }
        public bool IsAvaiable { get; set; }


        public string? ImagePath { get; set; }

        public int SortOrder { get; set; }
    }

}

