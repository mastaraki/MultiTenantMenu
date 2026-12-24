using Microsoft.AspNetCore.ResponseCompression;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Middleware;
using MultiTenantMenu.Services;
using MultiTenantMenu.Tenant;
using Serilog;
using Serilog.Events;
using System.Text.Encodings.Web;
using System.Text.Unicode;


// پوشه‌ی logs کنار فایل‌های برنامه (هم‌سطح wwwroot)
var logPath = Path.Combine(AppContext.BaseDirectory, "logs", "app-.log");

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Async(a => a.File(
        path: logPath,
        rollingInterval: RollingInterval.Day,
        retainedFileCountLimit: 14,
        fileSizeLimitBytes: 50_000_000,
        rollOnFileSizeLimit: true,
        outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss} [{Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}"))
    .CreateLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog();

    // ---------------------- Services ----------------------
    builder.Services.AddRazorPages();

    builder.Services.AddHttpContextAccessor();

    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

    builder.Services.AddScoped<TenantContext>();
    builder.Services.AddScoped<ITenantResolver, TenantResolver>();
    builder.Services.AddScoped<IAdminAuthService, AdminAuthService>();
    builder.Services.AddScoped<ITenantAuthService, TenantAuthService>();
    builder.Services.AddScoped<ITenantUrlBuilder, TenantUrlBuilder>();
    builder.Services.AddScoped<ITenantUsageTracker, TenantUsageTracker>();
    builder.Services.AddScoped<ITenantFeatureService, TenantFeatureService>();
    builder.Services.AddScoped<FeatureService>();
    builder.Services.AddScoped<OrderService>();


    builder.Services.AddSession();

    // کش منو (هر تننت جدا)
    builder.Services.AddMemoryCache();


    builder.Services.AddSingleton<TenantMenuCache>();

    builder.Services.AddScoped<MultiTenantMenu.Services.OtpService>();


    builder.Services.AddHttpClient<MultiTenantMenu.Services.SmsSender>();


    builder.Services.AddAuthorization();

    // نوشتن حروف فارسی به‌صورت خود حروف در HTML (حجم کمتر)
    builder.Services.AddWebEncoders(o =>
        o.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

    // فشرده‌سازی پاسخ‌ها
    builder.Services.AddResponseCompression(o =>
    {
        o.EnableForHttps = true;
        o.Providers.Add<BrotliCompressionProvider>();
        o.Providers.Add<GzipCompressionProvider>();
    });

    builder.Services.Configure<BrotliCompressionProviderOptions>(o =>
        o.Level = System.IO.Compression.CompressionLevel.Fastest);

    builder.Services.Configure<GzipCompressionProviderOptions>(o =>
        o.Level = System.IO.Compression.CompressionLevel.Fastest);

    
    var app = builder.Build();

    Log.Information("Application started");

    // ---------------------- Pipeline ----------------------
    if (!app.Environment.IsDevelopment())
    {
        app.UseExceptionHandler("/Error");
    }

    // فشرده‌سازی باید قبل از فایل‌های استاتیک باشد
    app.UseResponseCompression();

    app.UseStaticFiles(new StaticFileOptions
    {
        OnPrepareResponse = ctx =>
        {
            var path = ctx.Context.Request.Path.Value ?? "";
            var maxAge = path.StartsWith("/fonts/") || path.StartsWith("/vendor/") ? 31536000 : 2592000;
            ctx.Context.Response.Headers["Cache-Control"] = $"public,max-age={maxAge}";
        }
    });

    // لاگ درخواست‌ها: بعد از UseStaticFiles تا فایل‌های استاتیک لاگ نشوند
    // موفق = Debug (ثبت نمی‌شود)، 4xx = Warning، 5xx یا استثنا = Error
    app.UseSerilogRequestLogging(o =>
    {
        o.GetLevel = (ctx, elapsed, ex) =>
            ex != null || ctx.Response.StatusCode >= 500 ? LogEventLevel.Error
            : ctx.Response.StatusCode >= 400 ? LogEventLevel.Warning
            : LogEventLevel.Debug;

        o.EnrichDiagnosticContext = (diag, ctx) =>
        {
            if (ctx.Items["Tenant"] is MultiTenantMenu.Data.Entities.Tenant t)
                diag.Set("TenantId", t.Id);
            diag.Set("Host", ctx.Request.Host.Value);
        };
    });

    app.UseSession();

    app.UseRouting();

    app.UseMiddleware<TenantMiddleware>();
    //app.UseMiddleware<TenantMetricsMiddleware>();

    app.UseAuthentication();
    app.UseAuthorization();

    app.UseMiddleware<AdminAuthMiddleware>();
    app.UseMiddleware<TenantAdminMiddleware>();

    app.MapRazorPages();


    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}

//var builder = WebApplication.CreateBuilder(args);

//// Add services to the container.
//builder.Services.AddRazorPages();

//builder.Services.AddHttpContextAccessor();

//builder.Services.AddDbContext<AppDbContext>(options =>
//    options.UseSqlServer(builder.Configuration.GetConnectionString("Default")));

//builder.Services.AddScoped<TenantContext>();

//builder.Services.AddScoped<ITenantResolver, TenantResolver>();

//builder.Services.AddScoped<IAdminAuthService, AdminAuthService>();

//builder.Services.AddScoped<ITenantAuthService, TenantAuthService>();

//builder.Services.AddScoped<ITenantUrlBuilder,TenantUrlBuilder>();

//builder.Services.AddScoped<ITenantUsageTracker, TenantUsageTracker>();

//builder.Services.AddSession();

//builder.Services.AddMemoryCache();

//builder.Services.AddSingleton<TenantMenuCache>();
//builder.Services.AddAuthorization();


//// ✅ جدید: به‌جای تبدیل حروف فارسی به &#x6A9; ...، خود حروف را در HTML بنویس.
//// UnicodeRanges.All یعنی همه‌ی زبان‌ها مجازند. این کار حجم HTML را چند برابر کم می‌کند.
//// (ایموجی‌ها همچنان کدگذاری می‌شوند و این طبیعی است.)
//builder.Services.AddWebEncoders(o =>
//    o.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

//// ✅ جدید: فعال کردن فشرده‌سازی پاسخ‌ها
//builder.Services.AddResponseCompression(o =>
//{
//    o.EnableForHttps = true;                            // روی HTTPS هم فشرده کن (پیش‌فرض غیرفعال است)
//    o.Providers.Add<BrotliCompressionProvider>();       // الگوریتم Brotli (فشرده‌ترین؛ اولویت اول)
//    o.Providers.Add<GzipCompressionProvider>();         // الگوریتم Gzip (برای مرورگرهای قدیمی‌تر)
//});

//// ✅ جدید: سطح فشرده‌سازی Brotli را «سریع» بگذار تا CPU هاست درگیر نشود
//builder.Services.Configure<BrotliCompressionProviderOptions>(o =>
//    o.Level = System.IO.Compression.CompressionLevel.Fastest);

//// ✅ جدید: همین تنظیم برای Gzip
//builder.Services.Configure<GzipCompressionProviderOptions>(o =>
//    o.Level = System.IO.Compression.CompressionLevel.Fastest);


//var app = builder.Build();




//// Configure the HTTP request pipeline.
//if (!app.Environment.IsDevelopment())
//{
//    app.UseExceptionHandler("/Error");
//}


//// ✅ جدید: فشرده‌سازی؛ باید قبل از UseStaticFiles و بقیه باشد
//// تا HTML، CSS، JS و ... فشرده بشوند
//app.UseResponseCompression();

////app.UseStaticFiles();

//app.UseStaticFiles(new StaticFileOptions
//{
//    OnPrepareResponse = ctx =>
//    {
//        var path = ctx.Context.Request.Path.Value ?? "";
//        var maxAge = path.StartsWith("/fonts/") || path.StartsWith("/vendor/") ? 31536000 : 2592000;
//        ctx.Context.Response.Headers["Cache-Control"] = $"public,max-age={maxAge}";
//    }
//});
//app.UseSession();

//app.UseRouting();

//app.UseMiddleware<TenantMiddleware>();
////app.UseMiddleware<TenantMetricsMiddleware>();

//app.UseAuthentication(); // احراز هویت
//app.UseAuthorization();  // مجوزها

//app.UseMiddleware<AdminAuthMiddleware>();

//app.UseMiddleware<TenantAdminMiddleware>();

//app.MapStaticAssets();

//app.MapRazorPages()
//   .WithStaticAssets();

//app.Run();
