using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Dtos.MenuItems;

namespace MultiTenantMenu.Pages.Admin.MenuItems
{
    public class EditModel : PageModel
    {
        private readonly AppDbContext _db;
        private readonly IWebHostEnvironment _env;

        public EditModel(AppDbContext db, IWebHostEnvironment env)
        {
            _db = db;
            _env = env;
        }

        [BindProperty]
        public EditMenuItemDto Input { get; set; } = new();

        public SelectList CategoryOptions { get; set; }

        public async Task<IActionResult> OnGetAsync(int id)
        {


            var item = await _db.MenuItems
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(m => m.Id == id);



            if (item == null)
                return NotFound();

            Input = new EditMenuItemDto
            {
                Id = item.Id,
                TenantId = item.TenantId,
                MenuCategoryId = item.MenuCategoryId,
                Name = item.Name,
                Description = item.Description,
                Price = item.Price,
                SortOrder = item.SortOrder,
                IsActive = item.IsActive,
                IsAvalable = item.IsAvalable,
                Tag = item.Tag,
                CurrentImage = item.ImagePath
            };

            // ⭐ مقداردهی dropdown (ضروری)
            CategoryOptions = new SelectList(
                await _db.MenuCategories.IgnoreQueryFilters()
                    .Where(c => c.TenantId == item.TenantId)
                    .ToListAsync(),
                "Id",
                "Title",
                item.MenuCategoryId
            );


            return Page();
        }

        


        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                // ⭐ اگر فرم خطا داشته باشد باید dropdown دوباره پر شود
                CategoryOptions = new SelectList(
                    await _db.MenuCategories
                        .Where(c => c.TenantId == Input.TenantId)
                        .ToListAsync(),
                    "Id",
                    "Title",
                    Input.MenuCategoryId
                );

                TempData["Error"] = "لطفاً خطاهای فرم را بررسی کنید";

                return Page();
            }

            var item = await _db.MenuItems
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(m => m.Id == Input.Id);

            if (item == null)
            {
                TempData["Error"] = "اطلاعات یافت نشد.";

                return Page();
            }


            // مقدارهای معمولی
            item.Name = Input.Name;
            item.Description = Input.Description;
            item.Price = Input.Price;
            item.MenuCategoryId = Input.MenuCategoryId;
            item.SortOrder = Input.SortOrder;
            item.IsActive = Input.IsActive;
            item.IsAvalable = Input.IsAvalable;
            item.Tag = Input.Tag;

            // آپلود تصویر جدید
            if (Input.Image != null)
            {
                if (!string.IsNullOrWhiteSpace(item.ImagePath))
                {
                    string oldPath = Path.Combine(_env.WebRootPath, item.ImagePath.TrimStart('/'));
                    if (System.IO.File.Exists(oldPath))
                        System.IO.File.Delete(oldPath);
                }

                string folder = Path.Combine(
                    _env.WebRootPath,
                    "uploads",
                    "menuitems",
                    item.TenantId.ToString()
                );

                if (!Directory.Exists(folder))
                    Directory.CreateDirectory(folder);

                string fileName = Guid.NewGuid() + Path.GetExtension(Input.Image.FileName);
                string filePath = Path.Combine(folder, fileName);

                using var stream = new FileStream(filePath, FileMode.Create);
                await Input.Image.CopyToAsync(stream);

                item.ImagePath = $"/uploads/menuitems/{item.TenantId}/{fileName}";
            }

            await _db.SaveChangesAsync();
            TempData["Success"] = "عملیات با موفقیت امجام شد.";

            return RedirectToPage("./Index", new { tenantId = item.TenantId });
        }
    }
}
