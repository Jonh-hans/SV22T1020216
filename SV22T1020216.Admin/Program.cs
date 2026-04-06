using SV22T1020216.Admin;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.ResponseCompression;
using System.Globalization;
using System.IO.Compression;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpContextAccessor();
builder.Services.AddControllersWithViews(option =>
{
    option.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
});

// Response Compression
builder.Services.AddResponseCompression(opt =>
{
    opt.EnableForHttps = true;
    opt.Providers.Add<BrotliCompressionProvider>();
    opt.Providers.Add<GzipCompressionProvider>();
});
builder.Services.Configure<BrotliCompressionProviderOptions>(opt =>
    opt.Level = CompressionLevel.Fastest);
builder.Services.Configure<GzipCompressionProviderOptions>(opt =>
    opt.Level = CompressionLevel.Fastest);

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
                .AddCookie(option =>
                {
                    option.Cookie.Name         = "SV22T1020216.Admin";
                    option.LoginPath           = "/Account/Login";
                    option.AccessDeniedPath    = "/Account/AccessDenied";
                    option.ExpireTimeSpan      = TimeSpan.FromDays(7);
                    option.SlidingExpiration   = true;
                    option.Cookie.HttpOnly     = true;
                    option.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                });

// Policy phân quyền:
// "AdminOnly" → RoleNames phải chứa "admin"
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy =>
        policy.RequireClaim("RoleNames")
              .RequireAssertion(ctx =>
              {
                  var roles = ctx.User.FindFirst("RoleNames")?.Value ?? "";
                  return roles.Split(',', StringSplitOptions.RemoveEmptyEntries)
                              .Select(r => r.Trim().ToLower())
                              .Contains("admin");
              }));
});

builder.Services.AddSession(option =>
{
    option.IdleTimeout        = TimeSpan.FromHours(2);
    option.Cookie.HttpOnly    = true;
    option.Cookie.IsEssential = true;
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseResponseCompression();

app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
    {
        ctx.Context.Response.Headers["Cache-Control"] = "public, max-age=2592000";
        ctx.Context.Response.Headers["Vary"]          = "Accept-Encoding";
    }
});

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseSession();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

var cultureInfo = new CultureInfo("vi-VN");
CultureInfo.DefaultThreadCurrentCulture   = cultureInfo;
CultureInfo.DefaultThreadCurrentUICulture = cultureInfo;

ApplicationContext.Configure(
    httpContextAccessor: app.Services.GetRequiredService<IHttpContextAccessor>(),
    webHostEnvironment:  app.Services.GetRequiredService<IWebHostEnvironment>(),
    configuration:       app.Configuration
);

string connectionString = builder.Configuration.GetConnectionString("LiteCommerceDB")
    ?? throw new InvalidOperationException("ConnectionString 'LiteCommerceDB' not found.");

SV22T1020216.BusinessLayer.Configuration.Initialize(connectionString);

app.Run();
