using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Dtos.MenuCategories;
using MultiTenantMenu.Data.Entities;
using MultiTenantMenu.Helpers;

namespace MultiTenantMenu.Pages.Admin.MenuCategories;

public class IndexModel : PageModel
{
    private readonly AppDbContext _db;

    public IndexModel(AppDbContext db)
    {
        _db = db;
    }

    public PaginatedList<MenuCategoryDto> Categories { get; set; }

    public List<Data.Entities.Tenant> Tenants { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public int TenantId { get; set; }

    [BindProperty(SupportsGet = true, Name = "p")]
    public int PageIndex { get; set; } = 1;

    [BindProperty(SupportsGet = true, Name = "q")]
    public string? SearchTerm { get; set; }

    public async Task OnGetAsync(int tenantId)
    {
        TenantId = tenantId;
        PageIndex = Math.Max(1, PageIndex);
        SearchTerm = SearchTerm?.Trim();

        var allCategories = await _db.MenuCategories
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Where(x => x.TenantId == TenantId)
            .OrderBy(x => x.ParentId) // ابتدا بر اساس والد
            .ThenBy(x => x.SortOrder) // سپس بر اساس ترتیب
            .ToListAsync();


      


        var itemCounts = await _db.MenuItems
            .IgnoreQueryFilters()
            .AsNoTracking()
            .Where(x => x.TenantId == TenantId)
            .GroupBy(x => x.MenuCategoryId)
            .Select(group => new { CategoryId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(x => x.CategoryId, x => x.Count);

        // تبدیل به ساختار درختی در حافظه (برای تعداد کم دسته‌بندی‌ها این روش عالی است)
        var flatTree = new List<MenuCategoryDto>();
        BuildFlatTree(allCategories, itemCounts, null, 0, flatTree);

        if (!string.IsNullOrWhiteSpace(SearchTerm))
        {
            var categoriesById = allCategories.ToDictionary(x => x.Id);
            var includedIds = new HashSet<int>();

            foreach (var match in allCategories.Where(x =>
                         x.Title.Contains(SearchTerm, StringComparison.OrdinalIgnoreCase)))
            {
                var current = match;
                while (includedIds.Add(current.Id) &&
                       current.ParentId is int parentId &&
                       categoriesById.TryGetValue(parentId, out var parent))
                {
                    current = parent;
                }
            }

            flatTree = flatTree.Where(x => includedIds.Contains(x.Id)).ToList();
        }

        // اعمال Paging دستی روی لیست ساخته شده
        int pageSize = 15;
        var pagedList = flatTree
            .Skip((PageIndex - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        Categories = new PaginatedList<MenuCategoryDto>(pagedList, flatTree.Count, PageIndex, pageSize);
    }

    // یک متد کمکی برای مرتب‌سازی درختی
    private void BuildFlatTree(
        List<MenuCategory> source,
        Dictionary<int, int> itemCounts,
        int? parentId,
        int level,
        List<MenuCategoryDto> result)
    {
        var children = source.Where(x => x.ParentId == parentId).OrderBy(x => x.SortOrder);
        foreach (var child in children)
        {
            result.Add(new MenuCategoryDto
            {
                Id = child.Id,
                Title = child.Title,
                ParentId = child.ParentId,
                Level = level,
                SortOrder = child.SortOrder,
                ImagePath = child.ImagePath,
                ItemCount = itemCounts.GetValueOrDefault(child.Id)
            });
            // فراخوانی بازگشتی برای پیدا کردن فرزندانِ این آیتم
            BuildFlatTree(source, itemCounts, child.Id, level + 1, result);
        }
    }
}
