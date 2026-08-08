using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Dtos.MenuItems;
using MultiTenantMenu.Helpers;

namespace MultiTenantMenu.Pages.Admin.MenuItems
{
    public class IndexModel : PageModel
    {
        private readonly AppDbContext _db;
        public IndexModel(AppDbContext db)
        {
            _db = db;
        }

        public PaginatedList<MenuItemDto> ItemsDto { get; set; }

        public int TenantId { get; set; }

        // صفحه = ?p=2
        [BindProperty(SupportsGet = true, Name = "p")]
        public int PageIndex { get; set; } = 1;

        public async Task OnGetAsync(int tenantId)
        {
            TenantId = tenantId;

            if (PageIndex < 1)
                PageIndex = 1;

            int pageSize = 10;

            var query = _db.MenuItems
                .IgnoreQueryFilters()
                .Include(m => m.MenuCategory)
                .Where(m => m.TenantId == tenantId)
                .OrderBy(m => m.SortOrder)
                .Select(m => new MenuItemDto
                {
                    Id = m.Id,
                    Name = m.Name,
                    CategoryTitle = m.MenuCategory.Title,
                    Price = m.Price,
                    IsActive = m.IsActive,     
                    IsAvaiable = m.IsAvalable,
                    ImagePath = m.ImagePath
                });

            ItemsDto = await PaginatedList<MenuItemDto>.CreateAsync(query, PageIndex, pageSize);
        }
    }
}
