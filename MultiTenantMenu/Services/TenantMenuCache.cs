using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Primitives;
using System.Collections.Concurrent;

namespace MultiTenantMenu.Services
{
    public class TenantMenuCache
    {
        private readonly IMemoryCache _cache;
        private readonly ConcurrentDictionary<string, CancellationTokenSource> _tokens = new();

        public TenantMenuCache(IMemoryCache cache) => _cache = cache;

        public async Task<T?> GetOrCreateAsync<T>(string tenantId, string name, Func<Task<T?>> factory, TimeSpan? ttl = null)
            where T : class
        {
            var key = $"tenant:{tenantId}:{name}";

            return await _cache.GetOrCreateAsync(key, async entry =>
            {
                var token = new CancellationChangeToken(GetCts(tenantId).Token);
                var result = await factory();

                if (result == null)
                    entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(10); // نتیجه خالی را طولانی کش نکن
                else
                    entry.AbsoluteExpirationRelativeToNow = ttl ?? TimeSpan.FromHours(12);

                entry.AddExpirationToken(token);
                return result;
            });
        }

        // فقط کش همین تننت پاک می‌شود
        public void Invalidate(string tenantId)
        {
            if (_tokens.TryRemove(tenantId, out var cts))
                cts.Cancel();
        }

        private CancellationTokenSource GetCts(string tenantId) =>
            _tokens.GetOrAdd(tenantId, _ => new CancellationTokenSource());
    }

}
