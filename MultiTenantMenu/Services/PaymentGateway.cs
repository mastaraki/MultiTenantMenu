using System.Net.Http.Json;
using System.Text.Json;

namespace MultiTenantMenu.Services;

public record GatewayStart(string Authority, string RedirectUrl);

// درگاه بعدی فقط یک پیاده‌سازی دیگر از همین اینترفیس است
public interface IPaymentGateway
{
    Task<GatewayStart?> RequestAsync(string merchantId, long amountToman,
        string callbackUrl, string description, string? mobile);

    // در صورت موفقیت شماره پیگیری، وگرنه null
    Task<string?> VerifyAsync(string merchantId, long amountToman, string authority);
}

public class ZarinpalGateway : IPaymentGateway
{
    private readonly HttpClient _http;
    private readonly ILogger<ZarinpalGateway> _log;
    private readonly string _host;

    public ZarinpalGateway(HttpClient http, IConfiguration config, ILogger<ZarinpalGateway> log)
    {
        _http = http;
        _log = log;
        _host = config.GetValue<bool>("Zarinpal:Sandbox")
            ? "https://sandbox.zarinpal.com"
            : "https://payment.zarinpal.com";
    }

    public async Task<GatewayStart?> RequestAsync(string merchantId, long amountToman,
        string callbackUrl, string description, string? mobile)
    {
        var body = new Dictionary<string, object>
        {
            ["merchant_id"] = merchantId,
            ["amount"] = amountToman,
            ["currency"] = "IRT", // تومان
            ["callback_url"] = callbackUrl,
            ["description"] = description
        };
        if (mobile != null) body["metadata"] = new { mobile };

        var data = await PostAsync("request", body);
        if (data is not { } d || d.GetProperty("code").GetInt32() != 100) return null;

        var authority = d.GetProperty("authority").GetString()!;
        return new(authority, $"{_host}/pg/StartPay/{authority}");
    }

    public async Task<string?> VerifyAsync(string merchantId, long amountToman, string authority)
    {
        // واحد پول از درخواست اول (IRT) خوانده می‌شود؛ مبلغ باید همان باشد
        var data = await PostAsync("verify", new
        {
            merchant_id = merchantId,
            amount = amountToman,
            authority
        });

        if (data is not { } d) return null;

        var code = d.GetProperty("code").GetInt32();
        return code is 100 or 101 // 101 = قبلاً تأیید شده
            ? d.GetProperty("ref_id").ToString()
            : null;
    }

    private async Task<JsonElement?> PostAsync(string action, object body)
    {
        try
        {
            var res = await _http.PostAsJsonAsync($"{_host}/pg/v4/payment/{action}.json", body);
            var text = await res.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(text);

            // هنگام خطا، data آرایه خالی است
            if (doc.RootElement.TryGetProperty("data", out var data) &&
                data.ValueKind == JsonValueKind.Object)
                return data.Clone();

            _log.LogWarning("Zarinpal {Action} failed: {Body}", action, text);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            _log.LogError(ex, "Zarinpal {Action} error", action);
        }
        return null;
    }
}
