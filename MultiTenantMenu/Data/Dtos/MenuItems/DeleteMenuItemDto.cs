namespace MultiTenantMenu.Data.Dtos.MenuItems
{
    public class DeleteMenuItemDto
    {
        public int Id { get; set; }

        public int TenantId { get; set; }

        public string Name { get; set; }

        public string? Description { get; set; }

        public decimal Price { get; set; }

        public string? CategoryTitle { get; set; }

        public bool IsActive { get; set; }

        public string? ImagePath { get; set; }
    }

}

