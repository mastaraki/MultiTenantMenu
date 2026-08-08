using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Dtos.Themes;
using MultiTenantMenu.Data.Entities;

namespace MultiTenantMenu.Pages.Admin.Themes
{
    

    public class CreateModel : PageModel
    {
        private readonly AppDbContext _db;

        public CreateModel(AppDbContext db)
        {
            _db = db;
        }

        [BindProperty]
        public ThemeCreateDto Input { get; set; } = new();

       
        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            // بررسی اینکه آیا نام فایل CSS از قبل تکراری نباشد
            var exists = await _db.Themes.AnyAsync(t => t.CssFile.ToLower() == Input.CssFile.ToLower());
            if (exists)
            {
                ModelState.AddModelError("Input.CssFile", "یک تم با این نام فایل CSS قبلاً ثبت شده است.");
                return Page();
            }

            var theme = new Theme
            {
                Name = Input.Name,
                CssFile = Input.CssFile.ToLower(),
                IsDark = Input.IsDark,
                IsActive = Input.IsActive
            };

            _db.Themes.Add(theme);
            await _db.SaveChangesAsync();

            return RedirectToPage("./Index");
        }
    }

}
