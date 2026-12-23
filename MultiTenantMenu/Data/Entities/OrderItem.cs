using System.ComponentModel.DataAnnotations;

namespace MultiTenantMenu.Data.Entities
{
    public class OrderItem
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public int? MenuItemId { get; set; }

        [Required, MaxLength(200)]
        public string ItemName { get; set; } = string.Empty;
        public decimal UnitPrice { get; set; }
        public int Quantity { get; set; }

        public Order Order { get; set; } = null!;
        public MenuItem? MenuItem { get; set; }
    }
}