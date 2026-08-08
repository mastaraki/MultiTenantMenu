using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Dtos.MenuItems;
using MultiTenantMenu.Data.Entities;

namespace MultiTenantMenu.Pages.Admin.MenuItems
{
    public class CreateModel : PageModel
    {
        private readonly AppDbContext _db;
        private readonly IWebHostEnvironment _env;

        public CreateModel(AppDbContext db, IWebHostEnvironment env)
        {
            _db = db;
            _env = env;
        }

        [BindProperty]
        public CreateMenuItemDto Input { get; set; }

        public List<MenuCategory> Categories { get; set; }

        public async Task<IActionResult> OnGetAsync(int tenantId)
        {
            await LoadData(tenantId);
            return Page();
        }

        private async Task LoadData(int tenantId)
        {
            Categories = await _db.MenuCategories
                .IgnoreQueryFilters()
                .Where(c => c.TenantId == tenantId)
                .ToListAsync();

            Input = new CreateMenuItemDto { TenantId = tenantId };
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                await LoadData(Input.TenantId);
                TempData["Error"] = "لطفاً خطاهای فرم را بررسی کنید";

                return Page();
            }


            string? imagePath = null;

            if (Input.Image != null)
            {
                // مسیر: wwwroot/uploads/menuitems/{tenantId}
                string folder = Path.Combine(
                    _env.WebRootPath,
                    "uploads",
                    "menuitems",
                    Input.TenantId.ToString()
                );

                // اگر پوشه وجود نداشت، بساز
                if (!Directory.Exists(folder))
                    Directory.CreateDirectory(folder);

                // نام یکتا برای فایل
                string fileName = Guid.NewGuid() + Path.GetExtension(Input.Image.FileName);

                string filePath = Path.Combine(folder, fileName);

                // ذخیره فایل
                using var stream = new FileStream(filePath, FileMode.Create);
                await Input.Image.CopyToAsync(stream);

                // مسیر برای ذخیره در دیتابیس (برای نمایش در HTML)
                imagePath = $"/uploads/menuitems/{Input.TenantId}/{fileName}";
            }

            var entity = new MenuItem
            {
                TenantId = Input.TenantId,
                MenuCategoryId = Input.MenuCategoryId,
                Name = Input.Name,
                Description = Input.Description,
                Price = Input.Price,
                SortOrder = Input.SortOrder,
                IsActive = Input.IsActive,
                ImagePath = imagePath,
                IsAvalable = Input.IsAvalable,
                Tag = Input.Tag,

            };

            _db.MenuItems.Add(entity);
            await _db.SaveChangesAsync();
            TempData["Success"] = "عملیات با موفقیت امجام شد.";

            return RedirectToPage("Index", new { tenantId = Input.TenantId });
        }
    }
}
