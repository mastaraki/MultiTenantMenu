using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Tenant;

namespace MultiTenantMenu.Middleware
{
    public class TenantAdminMiddleware
    {
        private readonly RequestDelegate _next;

        public TenantAdminMiddleware(RequestDelegate next) => _next = next;

        public async Task InvokeAsync(HttpContext context, AppDbContext db, TenantContext tenant)
        {
            var path = context.Request.Path;

            if (path.StartsWithSegments("/panel") && !path.StartsWithSegments("/panel/login"))
            {
                var userId = context.Session.GetInt32("TenantUserId");

                var user = userId == null ? null : await db.TenantUsers
                    .IgnoreQueryFilters()
                    .AsNoTracking()
                    .Include(u => u.Tenant)
                    .FirstOrDefaultAsync(u => u.Id == userId && u.IsActive && u.Tenant.IsActive);

                if (user == null)
                {
                    context.Response.Redirect("/panel/login");
                    return;
                }

                tenant.CurrentTenant = user.Tenant; // فیلترهای سراسری فعال می‌شوند
            }

            await _next(context);
        }
    }
}