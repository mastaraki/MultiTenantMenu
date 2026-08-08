using MultiTenantMenu.Services;
using MultiTenantMenu.Tenant;

namespace MultiTenantMenu.Middleware
{
    public class TenantAdminMiddleware
    {
        private readonly RequestDelegate _next;

        public TenantAdminMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context,
        ITenantAuthService auth,
        TenantContext tenant)
        {
            var path = context.Request.Path.Value?.ToLower();

            if (path.StartsWith("/panel") && !path.StartsWith("/panel/login"))
            {
                var user = await auth.GetCurrentUserAsync();

                if (user == null)
                {
                    context.Response.Redirect("/panel/login");
                    return;
                }
            }
            await _next(context);

        }
    }
}
