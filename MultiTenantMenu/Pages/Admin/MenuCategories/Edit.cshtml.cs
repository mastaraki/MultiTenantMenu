using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Dtos.MenuCategories;
using MultiTenantMenu.Data.Entities;
using MultiTenantMenu.Services;

namespace MultiTenantMenu.Pages.Admin.MenuCategories
{
    public class EditModel : PageModel
    {
       

        private readonly AppDbContext _db;
        private readonly IWebHostEnvironment _env;
        private readonly TenantMenuCache _menuCache;

        public EditModel(AppDbContext db, IWebHostEnvironment env, TenantMenuCache menuCache)
        {
            _db = db;
            _env = env;
            _menuCache = menuCache;          
        }

        [BindProperty]
        public EditMenuCategoryDto EditMenuCategoryDto { get; set; } = new();

        public List<Data.Entities.Tenant> Tenants { get; set; } = new();
        public List<MenuCategory> ParentOptions { get; set; } = new();

        public async Task<IActionResult> OnGetAsync(int id)
        {
            var category = await _db.MenuCategories
                .IgnoreQueryFilters()
                .Include(x => x.Children)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (category == null)
                return NotFound();

            // پر کردن DTO
            EditMenuCategoryDto = new EditMenuCategoryDto
            {
                Id = category.Id,
                TenantId = category.TenantId,
                ParentId = category.ParentId,
                Title = category.Title,
                SortOrder = category.SortOrder,
                IsActive = category.IsActive,
                CurrentImagePath = category.ImagePath   // ✅ این خط

            };

            await LoadPageDataAsync(category);

            return Page();
        }

        private async Task LoadPageDataAsync(MenuCategory category)
        {
            Tenants = await _db.Tenants.IgnoreQueryFilters().ToListAsync();

            var all = await _db.MenuCategories
                .IgnoreQueryFilters()
                .Where(x => x.TenantId == category.TenantId)
                .ToListAsync();

            var blocked = GetBlockedIds(category);

            ParentOptions = all
                .Where(x => !blocked.Contains(x.Id))
                .OrderBy(x => x.Title)
                .ToList();
        }

        private HashSet<int> GetBlockedIds(MenuCategory root)
        {
            var ids = new HashSet<int> { root.Id };

            void Scan(MenuCategory node)
            {
                if (node.Children == null) return;

                foreach (var c in node.Children)
                {
                    ids.Add(c.Id);
                    Scan(c);
                }
            }

            Scan(root);

            return ids;
        }
        public async Task<IActionResult> OnPostAsync()
        {
            // اگر مدل معتبر نیست دوباره اطلاعات صفحه را بارگذاری کن
            if (!ModelState.IsValid)
            {
                var current = await _db.MenuCategories
                    .IgnoreQueryFilters()
                    .Include(x => x.Children)
                    .FirstOrDefaultAsync(x => x.Id == EditMenuCategoryDto.Id);

                await LoadPageDataAsync(current);
                TempData["Error"] = "لطفاً خطاهای فرم را بررسی کنید";

                return Page();
            }

            // پیدا کردن رکورد
            var entity = await _db.MenuCategories
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(x => x.Id == EditMenuCategoryDto.Id);

            if (entity == null)
                return NotFound();

            // اگر تصویر جدید آپلود شده باشد
            if (EditMenuCategoryDto.Image != null)
            {
                // حذف تصویر قبلی (اگر وجود دارد)
                if (!string.IsNullOrEmpty(entity.ImagePath))
                {
                    string oldPhysicalPath = Path.Combine(
                        _env.WebRootPath,
                        entity.ImagePath.TrimStart('/')
                    );

                    if (System.IO.File.Exists(oldPhysicalPath))
                        System.IO.File.Delete(oldPhysicalPath);
                }

                // تعیین مسیر ذخیره
                string folder = Path.Combine(_env.WebRootPath,
                    "uploads",
                    "menucategories",
                    entity.TenantId.ToString());

                if (!Directory.Exists(folder))
                    Directory.CreateDirectory(folder);

                // نام جدید یکتا
                string fileName = Guid.NewGuid() + Path.GetExtension(EditMenuCategoryDto.Image.FileName);
                string filePath = Path.Combine(folder, fileName);

                // ذخیره فایل
                using var stream = new FileStream(filePath, FileMode.Create);
                await EditMenuCategoryDto.Image.CopyToAsync(stream);

                // آدرس نسبی برای ذخیره در دیتابیس
                entity.ImagePath = $"/uploads/menucategories/{entity.TenantId}/{fileName}";
            }

            // بروزرسانی سایر فیلدها
            entity.Title = EditMenuCategoryDto.Title?.Trim();
            entity.ParentId = EditMenuCategoryDto.ParentId;
            entity.SortOrder = EditMenuCategoryDto.SortOrder;
            entity.IsActive = EditMenuCategoryDto.IsActive;

            await _db.SaveChangesAsync();

            // پاک کردن کش فقط همین تننت (بعد از ثبت موفق در دیتابیس)
            _menuCache.Invalidate(entity.TenantId.ToString());

            TempData["Success"] = "عملیات با موفقیت انجام شد.";

            return RedirectToPage("Index", new { tenantId = entity.TenantId });
        }

        
    }
}