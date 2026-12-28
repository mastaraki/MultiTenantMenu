using MultiTenantMenu.Services;
using Serilog.Context;

namespace MultiTenantMenu.Middleware;

public class TenantMiddleware
{
    private readonly RequestDelegate _next;
    private readonly string _platformHost;

    public TenantMiddleware(RequestDelegate next, IConfiguration configuration)
    {
        _next = next;
        _platformHost = ReadPlatformHost(configuration);
    }

    public async Task InvokeAsync(HttpContext context, ITenantResolver resolver)
    {
        var path = context.Request.Path.Value?.ToLowerInvariant() ?? string.Empty;

        // مسیرهای عمومی و مدیریتی Tenant فعلی را لازم ندارند.
        if (path.StartsWith("/admin") ||
            path.StartsWith("/css") ||
            path.StartsWith("/js") ||
            path.StartsWith("/lib") ||
            path.StartsWith("/favicon") ||
            path.StartsWith("/panel") ||
            path == "/q" ||
            path.StartsWith("/q/"))
        {
            await _next(context);
            return;
        }

        var host = context.Request.Host.Host.ToLowerInvariant();

        string? customDomain = null;
        string? subdomain = null;

        if (host.EndsWith($".{_platformHost}", StringComparison.OrdinalIgnoreCase))
        {
            var prefixLength = host.Length - _platformHost.Length - 1;
            if (prefixLength > 0)
                subdomain = host[..prefixLength];
        }
        else if (!IsLocalHost(host) &&
                 !host.Equals(_platformHost, StringComparison.OrdinalIgnoreCase))
        {
            // هر Host خارج از دامنه‌ی پلتفرم، دامنه‌ی اختصاصی Tenant است؛
            // بنابراین دامنه‌هایی مثل example.co.uk هم درست تشخیص داده می‌شوند.
            customDomain = host;
        }

        var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var slug = segments.Length >= 2 && segments[0] == "menu"
            ? segments[1]
            : null;

        var tenant = await resolver.ResolveAsync(host, slug, subdomain, customDomain);

        if (tenant == null)
        {
            context.Response.StatusCode = 404;
            await context.Response.WriteAsync("Tenant Not Found");
            return;
        }

        context.Items["Tenant"] = tenant;

        using (LogContext.PushProperty("TenantId", tenant.Id))
        {
            await _next(context);
        }
    }

    private static string ReadPlatformHost(IConfiguration configuration)
    {
        var configured = configuration["TenantRouting:PlatformBaseUrl"];
        if (Uri.TryCreate(configured, UriKind.Absolute, out var uri))
            return uri.Host.TrimEnd('.').ToLowerInvariant();

        return "kafenu.ir";
    }

    private static bool IsLocalHost(string host) =>
        host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
        host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase) ||
        host.Equals("::1", StringComparison.OrdinalIgnoreCase);
}
