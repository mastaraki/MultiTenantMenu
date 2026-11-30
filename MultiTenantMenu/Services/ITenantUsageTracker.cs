namespace MultiTenantMenu.Services
{
    public interface ITenantUsageTracker
    {
        Task RecordAsync(int tenantId, long bytes, long durationMs);
    }

}
