namespace MultiTenantMenu.Services
{
    public interface ITenantFeatureService
    {
        // همه پلنها برای dropdown انتخاب پلن در پنل ادمین
        Task<List<PlanOption>> GetPlansAsync();

        // کلید قابلیتهای مجاز این تننت طبق پلنش (مثلاً "ordering", "per_table_qr")
        Task<HashSet<string>> GetFeatureKeysAsync(int tenantId);

        // آیا این تننت این قابلیت را دارد؟
        Task<bool> HasFeatureAsync(int tenantId, string featureKey);
    }

    public record PlanOption(int Id, string Name, List<string> FeatureKeys);
}


