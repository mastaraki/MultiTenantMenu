using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Dtos.MenuItems;
using MultiTenantMenu.Data.Entities;
using MultiTenantMenu.Services;

namespace MultiTenantMenu.Pages.Admin.MenuItems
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

        // ⭐ DTO برای نمایش اطلاعات در صفحه Delete
        public DeleteMenuItemDto Item { get; set; }

        [BindProperty(SupportsGet = true)]
        public int? CategoryId { get; set; }


        // ============================
        //        GET - نمایش
        // ============================
        public async Task<IActionResult> OnGetAsync(int id, int? categoryId)
        {
            CategoryId = categoryId;
            var entity = await _db.MenuItems
                .IgnoreQueryFilters()
                .Include(x => x.MenuCategory)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (entity == null)
                return NotFound();

            // Map Entity -> DTO
            Item = new DeleteMenuItemDto
            {
                Id = entity.Id,
                TenantId = entity.TenantId,
                Name = entity.Name,
                Description = entity.Description,
                Price = entity.Price,
                CategoryTitle = entity.MenuCategory?.Title,
                IsActive = entity.IsActive,
                ImagePath = entity.ImagePath
            };

            return Page();
        }


        // ============================
        //        POST - حذف
        // ============================
        public async Task<IActionResult> OnPostAsync(int id)
        {
            var entity = await _db.MenuItems
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(x => x.Id == id);

            if (entity == null)
            {
                TempData["Error"] = "اطلاعات یافت نشد.";

                return Page();
            }
            int tenantId = entity.TenantId;

            // ⭐ حذف فایل عکس
            if (!string.IsNullOrWhiteSpace(entity.ImagePath))
            {
                string imagePath = Path.Combine(
                    _env.WebRootPath,
                    entity.ImagePath.TrimStart('/')
                );

                if (System.IO.File.Exists(imagePath))
                    System.IO.File.Delete(imagePath);

                // ⭐ حذف پوشه اگر خالی باشد
                string folder = Path.GetDirectoryName(imagePath);
                if (Directory.Exists(folder) && !Directory.EnumerateFileSystemEntries(folder).Any())
                {
                    Directory.Delete(folder);
                }
            }

            _db.MenuItems.Remove(entity);
            await _db.SaveChangesAsync();

            _menuCache.Invalidate(entity.TenantId.ToString());

            TempData["Success"] = "عملیات با موفقیت انجام شد.";

            return RedirectToPage("Index", new
            {
                tenantId,
                categoryId = CategoryId
            });
        }
    }
}
