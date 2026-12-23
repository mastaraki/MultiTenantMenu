using MultiTenantMenu.Services;
using Serilog.Context;

namespace MultiTenantMenu.Middleware
{

    public class TenantMiddleware
    {
        private readonly RequestDelegate _next;

        public TenantMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context, ITenantResolver resolver)
        {
            var path = context.Request.Path.Value?.ToLower() ?? "";

            // Skip admin & static
            if (path.StartsWith("/admin") ||
                path.StartsWith("/css") ||
                path.StartsWith("/js") ||
                path.StartsWith("/lib") ||
                path.StartsWith("/favicon") ||
                path.StartsWith("/panel"))
            {
                await _next(context);
                return;
            }

            var host = context.Request.Host.Host.ToLower();

            // 1) Detect custom domain
            string? customDomain = null;
            var parts = host.Split('.');

            if (parts.Length == 2 && !host.Contains("localhost"))
            {
                customDomain = host; // Example: menu-fooladino.com
            }

            // 2) Detect subdomain
            string? subdomain = null;
            if (parts.Length >= 3)
            {
                subdomain = parts[0]; // example: fooladino.site.com
            }

            // 3) Detect slug from route: /menu/{slug}
            string? slug = null;
            var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);

            if (segments.Length >= 2 && segments[0] == "menu")
            {
                slug = segments[1];
            }

            // Resolve tenant
            var tenant = await resolver.ResolveAsync(host, slug, subdomain, customDomain);

            if (tenant == null)
            {
                context.Response.StatusCode = 404;
                await context.Response.WriteAsync("Tenant Not Found");
                return;
            }

            // Save in HttpContext
            context.Items["Tenant"] = tenant;

            // 🆕 TenantId به همه‌ی لاگ‌های این درخواست اضافه می‌شود
            using (LogContext.PushProperty("TenantId", tenant.Id))
            {
                await _next(context);
            }
        }
    }

}