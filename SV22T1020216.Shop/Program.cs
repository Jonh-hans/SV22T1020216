using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.ResponseCompression;
using SV22T1020216.BusinessLayer;
using SV22T1020216.Shop;
using System.Globalization;
using System.IO.Compression;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpContextAccessor();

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

builder.Services.AddControllersWithViews()
                .AddMvcOptions(option =>
                {
                    option.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
                });

// Cookie Authentication
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
                .AddCookie(option =>
                {
                    option.Cookie.Name       = "SV22T1020216.Shop";
                    option.LoginPath         = "/Account/Login";
                    option.AccessDeniedPath  = "/Account/Login";
                    option.ExpireTimeSpan    = TimeSpan.FromDays(30);
                    option.SlidingExpiration = true;
                });

// Session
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

// Static files với cache 30 ngày
app.UseStaticFiles(new StaticFileOptions
{
    OnPrepareResponse = ctx =>
    {
        ctx.Context.Response.Headers["Cache-Control"] = "public, max-age=2592000";
        ctx.Context.Response.Headers["Vary"]          = "Accept-Encoding";
    }
});

app.UseRouting();
app.UseSession();           // Session TRƯỚC Authentication
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Định dạng Việt Nam
var cultureInfo = new CultureInfo("vi-VN");
CultureInfo.DefaultThreadCurrentCulture   = cultureInfo;
CultureInfo.DefaultThreadCurrentUICulture = cultureInfo;

// Khởi tạo connection string
string connectionString = builder.Configuration.GetConnectionString("LiteCommerceDB")
    ?? throw new InvalidOperationException("ConnectionString 'LiteCommerceDB' not found.");
Configuration.Initialize(connectionString);

// Khởi tạo ShopContext
ShopContext.Configure(app.Services.GetRequiredService<IHttpContextAccessor>());

app.Run();
