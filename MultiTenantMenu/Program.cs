using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Middleware;
using MultiTenantMenu.Services;
using MultiTenantMenu.Tenant;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.AspNetCore.ResponseCompression;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();

builder.Services.AddHttpContextAccessor();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddScoped<TenantContext>();

builder.Services.AddScoped<ITenantResolver, TenantResolver>();

builder.Services.AddScoped<IAdminAuthService, AdminAuthService>();

builder.Services.AddScoped<ITenantAuthService, TenantAuthService>();

builder.Services.AddScoped<ITenantUrlBuilder,TenantUrlBuilder>();

builder.Services.AddScoped<ITenantUsageTracker, TenantUsageTracker>();

builder.Services.AddSession();

builder.Services.AddMemoryCache();

builder.Services.AddSingleton<TenantMenuCache>();
builder.Services.AddAuthorization();


// ✅ جدید: به‌جای تبدیل حروف فارسی به &#x6A9; ...، خود حروف را در HTML بنویس.
// UnicodeRanges.All یعنی همه‌ی زبان‌ها مجازند. این کار حجم HTML را چند برابر کم می‌کند.
// (ایموجی‌ها همچنان کدگذاری می‌شوند و این طبیعی است.)
builder.Services.AddWebEncoders(o =>
    o.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

// ✅ جدید: فعال کردن فشرده‌سازی پاسخ‌ها
builder.Services.AddResponseCompression(o =>
{
    o.EnableForHttps = true;                            // روی HTTPS هم فشرده کن (پیش‌فرض غیرفعال است)
    o.Providers.Add<BrotliCompressionProvider>();       // الگوریتم Brotli (فشرده‌ترین؛ اولویت اول)
    o.Providers.Add<GzipCompressionProvider>();         // الگوریتم Gzip (برای مرورگرهای قدیمی‌تر)
});

// ✅ جدید: سطح فشرده‌سازی Brotli را «سریع» بگذار تا CPU هاست درگیر نشود
builder.Services.Configure<BrotliCompressionProviderOptions>(o =>
    o.Level = System.IO.Compression.CompressionLevel.Fastest);

// ✅ جدید: همین تنظیم برای Gzip
builder.Services.Configure<GzipCompressionProviderOptions>(o =>
    o.Level = System.IO.Compression.CompressionLevel.Fastest);


var app = builder.Build();




// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
}


// ✅ جدید: فشرده‌سازی؛ باید قبل از UseStaticFiles و بقیه باشد
// تا HTML، CSS، JS و ... فشرده بشوند
app.UseResponseCompression();

//app.UseStaticFiles();

app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
    {
        var path = ctx.Context.Request.Path.Value ?? "";
        var maxAge = path.StartsWith("/fonts/") || path.StartsWith("/vendor/") ? 31536000 : 2592000;
        ctx.Context.Response.Headers["Cache-Control"] = $"public,max-age={maxAge}";
    }
});
app.UseSession();

app.UseRouting();

app.UseMiddleware<TenantMiddleware>();
//app.UseMiddleware<TenantMetricsMiddleware>();

app.UseAuthentication(); // احراز هویت
app.UseAuthorization();  // مجوزها

app.UseMiddleware<AdminAuthMiddleware>();

app.UseMiddleware<TenantAdminMiddleware>();

app.MapStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

app.Run();
