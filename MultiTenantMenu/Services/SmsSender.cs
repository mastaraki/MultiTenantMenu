namespace MultiTenantMenu.Services;

public class SmsSender
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;
    private readonly IWebHostEnvironment _env;
    private readonly ILogger<SmsSender> _log;

    // فقط برای تست در حالت توسعه
    public static readonly System.Collections.Concurrent.ConcurrentDictionary<string, string>
        DevCodes = new();
    public SmsSender(HttpClient http, IConfiguration config,
        IWebHostEnvironment env, ILogger<SmsSender> log)
    {
        _http = http;
        _config = config;
        _env = env;
        _log = log;
    }

    public async Task<bool> SendCodeAsync(string mobile, string code)
    {
        var apiKey = _config["SmsIr:ApiKey"];

        // در حالت توسعه و بدون کلید، کد فقط در کنسول نوشته می‌شود
        if (string.IsNullOrEmpty(apiKey) && _env.IsDevelopment())
        {
            _log.LogWarning("OTP for {Mobile}: {Code}", mobile, code);
            System.Diagnostics.Debug.WriteLine($"===== OTP {mobile}: {code} =====");
            DevCodes[mobile] = code;
            return true;
        }

        var request = new HttpRequestMessage(HttpMethod.Post, "https://api.sms.ir/v1/send/verify")
        {
            Content = JsonContent.Create(new
            {
                mobile,
                templateId = _config.GetValue<int>("SmsIr:TemplateId"),
                parameters = new[] { new { name = "Code", value = code } }
            })
        };
        request.Headers.Add("x-api-key", apiKey);

        try
        {
            var response = await _http.SendAsync(request);
            if (!response.IsSuccessStatusCode)
                _log.LogError("SMS failed: {Status}", response.StatusCode);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _log.LogError(ex, "SMS request failed");
            return false;
        }
    }
}