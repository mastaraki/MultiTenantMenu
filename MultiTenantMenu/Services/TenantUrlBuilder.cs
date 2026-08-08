using Microsoft.AspNetCore.Http; // اضافه کردن این
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;

namespace MultiTenantMenu.Services
{
    public class TenantUrlBuilder : ITenantUrlBuilder
    {
        private readonly IWebHostEnvironment _env;
        private readonly IHttpContextAccessor _httpContextAccessor; // اضافه کردن این

        private const string BaseDomain = "yourdomain.com";

        public TenantUrlBuilder(IWebHostEnvironment env, IHttpContextAccessor httpContextAccessor)
        {
            _env = env;
            _httpContextAccessor = httpContextAccessor;
        }

        public string BuildMenuUrl(Data.Entities.Tenant tenant)
        {
            if (tenant == null)
                throw new ArgumentNullException(nameof(tenant));

            // ✅ حالت Development: آدرس را داینامیک از Request بگیر
            if (_env.IsDevelopment())
            {
                var request = _httpContextAccessor.HttpContext?.Request;

                // اگر به هر دلیلی Context در دسترس نبود، برو سراغ پیش‌فرض
                var baseUrl = request != null
                    ? $"{request.Scheme}://{request.Host}"
                    : "http://localhost:5019";

                if (!string.IsNullOrWhiteSpace(tenant.Slug))
                    return $"{baseUrl}/menu/{tenant.Slug}";

                return $"{baseUrl}/menu";
            }

            // ✅ حالت Production (بدون تغییر)
            if (!string.IsNullOrWhiteSpace(tenant.CustomDomain))
                return $"https://{tenant.CustomDomain}/menu";

            if (!string.IsNullOrWhiteSpace(tenant.Subdomain))
                return $"https://{tenant.Subdomain}.{BaseDomain}/menu";

            if (!string.IsNullOrWhiteSpace(tenant.Slug))
                return $"https://{BaseDomain}/menu/{tenant.Slug}";

            throw new InvalidOperationException($"Tenant ({tenant.Id}) configuration is invalid.");
        }
    }
}
