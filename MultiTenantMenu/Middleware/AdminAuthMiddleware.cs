using MultiTenantMenu.Services;

namespace MultiTenantMenu.Middleware
{
    public class AdminAuthMiddleware
    {
        private readonly RequestDelegate _next;

        public AdminAuthMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context, IAdminAuthService auth)
        {
            var path = context.Request.Path.Value?.ToLower();

            if (path.StartsWith("/admin") && !path.StartsWith("/admin/login"))
            {                

                if (!auth.IsLoggedIn(context))
                {
                    context.Response.Redirect("/admin/login");
                    return;
                }
            }

            await _next(context);
        }
    }
}
