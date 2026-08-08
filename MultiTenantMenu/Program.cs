using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using MultiTenantMenu.Data;
using MultiTenantMenu.Data.Entities;
using MultiTenantMenu.Middleware;
using MultiTenantMenu.Services;
using MultiTenantMenu.Tenant;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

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




builder.Services.AddSession();




builder.Services.AddMemoryCache();


builder.Services.AddAuthorization();

var app = builder.Build();




// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
}

app.UseStaticFiles();
app.UseSession();

app.UseRouting();

app.UseMiddleware<TenantMiddleware>();






app.UseAuthentication(); // احراز هویت
app.UseAuthorization();  // مجوزها



app.UseMiddleware<AdminAuthMiddleware>();

app.UseMiddleware<TenantAdminMiddleware>();



app.MapStaticAssets();




app.MapRazorPages()
   .WithStaticAssets();

app.Run();
