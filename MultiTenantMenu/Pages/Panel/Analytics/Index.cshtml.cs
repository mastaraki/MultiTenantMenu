using Microsoft.AspNetCore.Mvc.RazorPages;
using MultiTenantMenu.Services;
using MultiTenantMenu.Tenant;

namespace MultiTenantMenu.Pages.Panel.Analytics;
public class IndexModel : PageModel
{
    private readonly TenantContext _tenant;
    private readonly IAnalyticsService _analytics;

    public MenuAnalyticsDto Stats { get; set; }

    public IndexModel(TenantContext tenant, IAnalyticsService analytics)
    {
        _tenant = tenant;
        _analytics = analytics;
    }

    public async Task OnGet()
    {
        Stats = await _analytics.GetAnalyticsAsync(_tenant.CurrentTenant.Id);
    }

}