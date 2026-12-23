using System.ComponentModel.DataAnnotations;

namespace MultiTenantMenu.Data.Entities
{
    public class OrderItem
        {
            public int Id { get; set; }
            public int OrderId { get; set; }
            public int? MenuItemId { get; set; } // فقط برای گزارش؛ حذف آیتم منو نباید سفارش را خراب کند

            [Required, MaxLength(200)]
            public string ItemName { get; set; } = string.Empty; // کپی نام در لحظه سفارش

            public decimal UnitPrice { get; set; }  // کپی قیمت در لحظه سفارش
            public int Quantity { get; set; }
            public decimal LineTotal { get; set; }  // UnitPrice * Quantity

            [MaxLength(300)]
            public string? Note { get; set; }

            public Order Order { get; set; } = null!;
            public MenuItem? MenuItem { get; set; }
        }
    

}

