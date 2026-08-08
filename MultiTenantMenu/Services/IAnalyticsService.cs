namespace MultiTenantMenu.Services
{
    public interface IAnalyticsService
    {
        Task<MenuAnalyticsDto> GetAnalyticsAsync(int tenantId);
    }
}
