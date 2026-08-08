using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Dtos.MenuCategories;

namespace MultiTenantMenu.Pages.Admin.MenuCategories;

public class DetailsModel : PageModel
{
    private readonly AppDbContext _db;

    public DetailsModel(AppDbContext db)
    {
        _db = db;
    }

    public MenuCategoryDetailDto CategoryDetail { get; set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var category = await _db.MenuCategories
            .AsNoTracking()
            .Include(x => x.Tenant) // برای دسترسی به نام Tenant
            .Include(x => x.Parent) // برای دسترسی به نام Parent
            .FirstOrDefaultAsync(x => x.Id == id);

        if (category == null)
            return NotFound();

        CategoryDetail = new MenuCategoryDetailDto
        {
            Id = category.Id,
            Title = category.Title,
            TenantName = category.Tenant.Name,
            ParentTitle = category.Parent?.Title ?? "(بدون والد)",
            SortOrder = category.SortOrder,
            IsActive = category.IsActive,
            ImagePath = category.ImagePath,
        };

        return Page();
    }
}
