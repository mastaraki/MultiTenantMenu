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

    public async Task OnGetAsync(int tenantId)
    {

        TenantId = tenantId;

        // ... کدهای قبلی برای گرفتن لیست رستوران‌ها ...

        var allCategories = await _db.MenuCategories
            .AsNoTracking()
            .Where(x => x.TenantId == TenantId)
            .OrderBy(x => x.ParentId) // ابتدا بر اساس والد
            .ThenBy(x => x.SortOrder) // سپس بر اساس ترتیب
            .ToListAsync();

        // تبدیل به ساختار درختی در حافظه (برای تعداد کم دسته‌بندی‌ها این روش عالی است)
        var flatTree = new List<MenuCategoryDto>();
        BuildFlatTree(allCategories, null, 0, flatTree);

        // اعمال Paging دستی روی لیست ساخته شده
        int pageSize = 15;
        var pagedList = flatTree
            .Skip((PageIndex - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        Categories = new PaginatedList<MenuCategoryDto>(pagedList, flatTree.Count, PageIndex, pageSize);
    }

    // یک متد کمکی برای مرتب‌سازی درختی
    private void BuildFlatTree(List<MenuCategory> source, int? parentId, int level, List<MenuCategoryDto> result)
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
                SortOrder = child.SortOrder
            });
            // فراخوانی بازگشتی برای پیدا کردن فرزندانِ این آیتم
            BuildFlatTree(source, child.Id, level + 1, result);
        }
    }
}
