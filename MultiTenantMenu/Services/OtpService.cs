using Microsoft.Extensions.Caching.Memory;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace MultiTenantMenu.Services;

public class OtpService
{
    private class Entry
    {
        public byte[] Hash = Array.Empty<byte>();
        public DateTime SentAt;
        public int Attempts;
    }

    private class Counter { public int Count; }

    private readonly IMemoryCache _cache;
    private readonly SmsSender _sms;

    public OtpService(IMemoryCache cache, SmsSender sms)
    {
        _cache = cache;
        _sms = sms;
    }

    // ارقام فارسی و +98 را یکدست می‌کند؛ شماره نامعتبر = null
    public static string? Normalize(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone)) return null;

        var p = new string(phone.Where(c => char.IsDigit(c))
            .Select(c => (char)('0' + (int)char.GetNumericValue(c))).ToArray());

        if (p.StartsWith("98")) p = "0" + p[2..];

        return Regex.IsMatch(p, "^09[0-9]{9}$") ? p : null;
    }

    // purpose مثل "panel" یا "order"
    public async Task<string?> SendAsync(string purpose, string phone)
    {
        var key = $"otp:{purpose}:{phone}";

        if (_cache.TryGetValue(key, out Entry? old) &&
            DateTime.UtcNow - old!.SentAt < TimeSpan.FromSeconds(60))
            return "برای ارسال دوباره یک دقیقه صبر کنید.";

        // حداکثر ۵ پیامک در ساعت برای هر شماره
        var counter = _cache.GetOrCreate($"otp-count:{phone}", e =>
        {
            e.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1);
            return new Counter();
        })!;

        if (Interlocked.Increment(ref counter.Count) > 5)
            return "تعداد درخواست زیاد است. بعداً تلاش کنید.";

        var code = RandomNumberGenerator.GetInt32(10000, 100000).ToString();

        if (!await _sms.SendCodeAsync(phone, code))
            return "ارسال پیامک ناموفق بود.";

        _cache.Set(key, new Entry { Hash = Hash(code), SentAt = DateTime.UtcNow },
            TimeSpan.FromMinutes(2));

        return null; // موفق
    }

    public bool Verify(string purpose, string phone, string? code)
    {
        var key = $"otp:{purpose}:{phone}";

        if (!_cache.TryGetValue(key, out Entry? entry))
            return false;

        lock (entry!)
        {
            if (++entry.Attempts > 5) return false;

            if (!CryptographicOperations.FixedTimeEquals(entry.Hash, Hash(code?.Trim() ?? "")))
                return false;

            entry.Attempts = 5; // هر کد فقط یک بار
            _cache.Remove(key);
            return true;
        }
    }

    private static byte[] Hash(string value) =>
        SHA256.HashData(Encoding.UTF8.GetBytes(value));
}
