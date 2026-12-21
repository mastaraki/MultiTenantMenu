using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Dtos.MenuCategories;
using MultiTenantMenu.Services;

namespace MultiTenantMenu.Pages.Admin.MenuCategories
{
    public class DeleteModel : PageModel
    {
       
        private readonly AppDbContext _db;
        private readonly IWebHostEnvironment _env;
        private readonly TenantMenuCache _menuCache;

        public DeleteModel(AppDbContext db, IWebHostEnvironment env, TenantMenuCache menuCache)
        {
            _db = db;
            _env = env;
            _menuCache = menuCache;
        }


        public MenuCategoryDeleteDto Category { get; set; }

        public async Task<IActionResult> OnGetAsync(int id)
        {
            if (HttpContext.Session.GetString("AdminAuth") != "1")
                return RedirectToPage("/Admin/Login");

            var category = await _db.MenuCategories
                .IgnoreQueryFilters()
                .Include(c => c.Tenant)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (category == null)
            {
                TempData["Error"] = "اطلاعات یافت نشد";
                return Page();
            }

           

            Category = new MenuCategoryDeleteDto
            {
                Id = category.Id,
                Title = category.Title,
                TenantId = category.TenantId,
                TenantName = category.Tenant?.Name ?? "-",
                ImagePath = category.ImagePath
            };

            return Page();
        }

        public async Task<IActionResult> OnPostAsync(int id)
        {
            var category = await _db.MenuCategories
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(c => c.Id == id);

            if (category == null)
            {
                TempData["Error"] = "اطلاعات یافت نشد";
                return Page();
            }


            var hasItems = await _db.MenuItems.AnyAsync(x => x.MenuCategoryId == id);

            if (hasItems)
            {
                TempData["Error"] = "ابتدا آیتم‌های این دسته را حذف کنید";
                return Page();
            }

            // حذف تصویر از سرور
            if (!string.IsNullOrEmpty(category.ImagePath))
            {
                string physicalPath = Path.Combine(
                    _env.WebRootPath,
                    category.ImagePath.TrimStart('/')
                );

                if (System.IO.File.Exists(physicalPath))
                    System.IO.File.Delete(physicalPath);
            }

            _db.MenuCategories.Remove(category);
            await _db.SaveChangesAsync();

            // پاک کردن کش فقط همین تننت (بعد از ثبت موفق در دیتابیس)
            _menuCache.Invalidate(category.TenantId.ToString());


            TempData["Success"] = "عملیات با موفقیت انجام شد.";

            return RedirectToPage("Index", new { tenantId = category.TenantId });
        }
    }
}
