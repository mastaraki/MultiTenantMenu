using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Entities;
using MultiTenantMenu.Services;

namespace MultiTenantMenu.Pages.Admin.Tenants;

public class PaymentsModel : PageModel
{
    private readonly AppDbContext _db;
    private readonly FeatureService _features;
    private readonly TenantMenuCache _menuCache;

    public PaymentsModel(AppDbContext db, FeatureService features, TenantMenuCache menuCache)
    {
        _db = db;
        _features = features;
        _menuCache = menuCache;
    }

    [BindProperty] public InputModel Input { get; set; } = new();
    public string TenantName { get; private set; } = "";
    public bool Allowed { get; private set; }
    public string? Error { get; private set; }

    public class InputModel
    {
        public bool ZarinpalEnabled { get; set; }
        public string? MerchantId { get; set; }
        public bool CardEnabled { get; set; }
        public string? CardNumber { get; set; }
        public string? CardHolder { get; set; }
    }

    private bool IsAdmin => HttpContext.Session.GetString("AdminAuth") == "1";

    private async Task<bool> LoadTenantAsync(int id)
    {
        var name = await _db.Tenants.Where(t => t.Id == id)
            .Select(t => t.Name).FirstOrDefaultAsync();
        if (name == null) return false;

        TenantName = name;
        Allowed = (await _features.GetTenantFeaturesAsync(id))
            .Contains(FeatureKeys.OnlinePayment);
        return true;
    }

    // ادمین تننت جاری ندارد، پس فیلتر سراسری نادیده گرفته و صریح فیلتر می‌شود
    private IQueryable<TenantPaymentMethod> Rows(int id) =>
        _db.TenantPaymentMethods.IgnoreQueryFilters().Where(r => r.TenantId == id);

    public async Task<IActionResult> OnGetAsync(int id)
    {
        if (!IsAdmin) return RedirectToPage("/Admin/Login");
        if (!await LoadTenantAsync(id)) return NotFound();

        var rows = await Rows(id).AsNoTracking().ToListAsync();
        var zp = rows.FirstOrDefault(r => r.Method == PaymentMethodType.Zarinpal);
        var card = rows.FirstOrDefault(r => r.Method == PaymentMethodType.CardToCard);

        Input = new InputModel
        {
            ZarinpalEnabled = zp?.IsEnabled ?? false,
            MerchantId = zp?.MerchantId,
            CardEnabled = card?.IsEnabled ?? false,
            CardNumber = card?.CardNumber,
            CardHolder = card?.CardHolder
        };
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        if (!IsAdmin) return RedirectToPage("/Admin/Login");
        if (!await LoadTenantAsync(id)) return NotFound();
        if (!Allowed) return BadRequest();

        var merchant = Input.MerchantId?.Trim();
        var holder = Input.CardHolder?.Trim();
        var number = new string((Input.CardNumber ?? "").Where(char.IsDigit)
            .Select(c => (char)('0' + (int)char.GetNumericValue(c))).ToArray());

        if (Input.ZarinpalEnabled && !Guid.TryParse(merchant, out _))
            Error = "کد پذیرنده باید ۳۶ کاراکتر باشد.";
        else if (Input.CardEnabled && (number.Length != 16 || string.IsNullOrEmpty(holder)))
            Error = "شماره کارت ۱۶ رقمی و نام صاحب کارت لازم است.";
        else if (merchant?.Length > 36 || number.Length > 16 || holder?.Length > 100)
            Error = "طول یکی از فیلدها زیاد است.";

        if (Error != null) return Page();

        var rows = await Rows(id).ToListAsync();

        TenantPaymentMethod Row(PaymentMethodType type)
        {
            var row = rows.FirstOrDefault(r => r.Method == type);
            if (row == null)
            {
                row = new TenantPaymentMethod { TenantId = id, Method = type };
                _db.TenantPaymentMethods.Add(row);
            }
            return row;
        }

        var zp = Row(PaymentMethodType.Zarinpal);
        zp.IsEnabled = Input.ZarinpalEnabled;
        zp.MerchantId = merchant;

        var card = Row(PaymentMethodType.CardToCard);
        card.IsEnabled = Input.CardEnabled;
        card.CardNumber = number.Length == 0 ? null : number;
        card.CardHolder = holder;

        await _db.SaveChangesAsync();
        _menuCache.Invalidate(id.ToString());

        TempData["Success"] = "روش‌های پرداخت ذخیره شد.";
        return RedirectToPage("./Index");
    }
}