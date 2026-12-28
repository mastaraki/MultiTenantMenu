using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MultiTenantMenu.Services;

namespace MultiTenantMenu.Pages.Qr;

public class IndexModel : PageModel
{
    private readonly ITenantResolver _tenantResolver;
    private readonly ITenantUrlBuilder _urlBuilder;

    public IndexModel(ITenantResolver tenantResolver, ITenantUrlBuilder urlBuilder)
    {
        _tenantResolver = tenantResolver;
        _urlBuilder = urlBuilder;
    }

    public async Task<IActionResult> OnGetAsync(string key)
    {
        if (!Guid.TryParse(key, out var qrPublicKey) || qrPublicKey == Guid.Empty)
            return NotFound();

        var tenant = await _tenantResolver.ResolveByQrKeyAsync(qrPublicKey);
        if (tenant == null || !tenant.IsActive)
            return NotFound();

        var destination = _urlBuilder.BuildMenuUrl(tenant);
        if (Request.QueryString.HasValue)
            destination += Request.QueryString.Value;

        // مقصد نهایی می‌تواند بعداً تغییر کند؛ بنابراین Redirect موقت استفاده می‌کنیم.
        return Redirect(destination);
    }
}
