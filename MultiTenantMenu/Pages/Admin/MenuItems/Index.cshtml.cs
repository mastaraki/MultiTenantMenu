using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Dtos.MenuItems;
using MultiTenantMenu.Data.Entities;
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

        public List<MenuCategory> Categories { get; set; } = new();
        public string? SelectedCategoryTitle { get; set; }

        [BindProperty(SupportsGet = true)]
        public int? CategoryId { get; set; }

        [BindProperty(SupportsGet = true, Name = "q")]
        public string? SearchTerm { get; set; }

        // صفحه = ?p=2
        [BindProperty(SupportsGet = true, Name = "p")]
        public int PageIndex { get; set; } = 1;

        public async Task<IActionResult> OnGetAsync(int tenantId)
        {
            TenantId = tenantId;
            SearchTerm = SearchTerm?.Trim();

            if (PageIndex < 1)
                PageIndex = 1;

            int pageSize = 10;

            Categories = await _db.MenuCategories
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Where(x => x.TenantId == tenantId)
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.Title)
                .ToListAsync();

            if (CategoryId.HasValue)
            {
                SelectedCategoryTitle = Categories
                    .FirstOrDefault(x => x.Id == CategoryId.Value)?.Title;

                if (SelectedCategoryTitle == null)
                    return NotFound();
            }

            var query = _db.MenuItems
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Include(m => m.MenuCategory)
                .Where(m => m.TenantId == tenantId)
                .AsQueryable();

            if (CategoryId.HasValue)
                query = query.Where(m => m.MenuCategoryId == CategoryId.Value);

            if (!string.IsNullOrWhiteSpace(SearchTerm))
                query = query.Where(m => m.Name.Contains(SearchTerm));

            var itemQuery = query
                .OrderBy(m => m.SortOrder)
                .ThenBy(m => m.Name)
                .Select(m => new MenuItemDto
                {
                    Id = m.Id,
                    Name = m.Name,
                    CategoryTitle = m.MenuCategory.Title,
                    Price = m.Price,
                    IsActive = m.IsActive,     
                    IsAvaiable = m.IsAvalable,
                    ImagePath = m.ImagePath,
                    SortOrder = m.SortOrder
                });

            ItemsDto = await PaginatedList<MenuItemDto>.CreateAsync(itemQuery, PageIndex, pageSize);
            return Page();
        }
    }
}
