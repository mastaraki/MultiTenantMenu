using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Dtos.Themes;
using MultiTenantMenu.Helpers;

namespace MultiTenantMenu.Pages.Admin.Themes


{
    public class IndexModel : PageModel
    {


        private readonly AppDbContext _db;
        public IndexModel(AppDbContext db) => _db = db;
        public PaginatedList<ThemeDto> ThemeDto { get; set; }

        // فقط از این ویژگی استفاده می‌کنیم. Name = "p" باعث می‌شود URL به شکل ?p=2 باشد
        [BindProperty(SupportsGet = true, Name = "p")]
        public int PageIndex { get; set; } = 1;




        public async Task OnGetAsync()
        {
            // اگر کاربر عددی کمتر از 1 وارد کرد، آن را اصلاح کن
            if (PageIndex < 1) PageIndex = 1;

            int pageSize = 10;

            var query = _db.Themes
            .AsNoTracking()
            .OrderByDescending(t => t.Id)
            .Select(t => new ThemeDto
            {
                Id = t.Id,
                Name = t.Name,
                IsActive = t.IsActive,
                IsDark = t.IsDark
            });

            // از PageIndex کلاس استفاده می‌کنیم
            ThemeDto = await PaginatedList<ThemeDto>.CreateAsync(query, PageIndex, pageSize);


        }
    } }
