using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.EntityFrameworkCore;
using NVCBManagement.Common;
using NVCBManagement.Services;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.UseUrls("http://0.0.0.0:5000");

// Add services to the container.
builder.Services.AddControllersWithViews();

// MVC
builder.Services.AddControllersWithViews();

// EF Core
//builder.Services.AddDbContext<AppDbContext>(opt =>
//    opt.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// SQLite (dùng file .db trong thư mục ứng dụng)
var cfg = builder.Configuration;

var provider = (cfg["DbProvider"] ?? "Sqlite").ToLowerInvariant();
var connSqlite = cfg.GetConnectionString("Sqlite");
var connSqlServer = cfg.GetConnectionString("SqlServer"); // nếu vẫn giữ
Console.WriteLine("SQLite CS: " + connSqlite);
Console.WriteLine("SQLite FullPath guess: " + Path.GetFullPath("AppData\\app.db"));

builder.Services.AddDbContext<AppDbContext>(opt =>
{
    if (provider == "sqlite")
    {
        // Tạo thư mục AppData nếu chưa có (đảm bảo chạy cả khi debug)
        var dbPath = Path.Combine(builder.Environment.ContentRootPath, "AppData");
        Directory.CreateDirectory(dbPath);

        opt.UseSqlite(connSqlite);
    }
    else
    {
        opt.UseSqlServer(cfg.GetConnectionString("SqlServer"));
    }
});

// (Tùy chọn) Bật foreign_keys cho SQLite mỗi khi mở kết nối
builder.Services.AddScoped<AppDbContext>(sp =>
{
    var options = sp.GetRequiredService<DbContextOptions<AppDbContext>>();
    var ctx = new AppDbContext(options);
    if (provider == "sqlite")
    {
        ctx.Database.OpenConnection();
        ctx.Database.ExecuteSqlRaw("PRAGMA foreign_keys = ON;");
    }
    return ctx;
});


// DI services
builder.Services.AddScoped<IUrlMappingService, UrlMappingService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<IActionContextAccessor, ActionContextAccessor>();

// Cookie Authentication (trỏ về LoginController)
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(opt =>
    {
        opt.Cookie.Name = "NVCBAuth";
        opt.LoginPath = "/Login/Index";          // đổi từ /Account/Login
        opt.LogoutPath = "/Login/Logout";        // đổi từ /Account/Logout
        opt.AccessDeniedPath = "/Login/AccessDenied";
        opt.SlidingExpiration = true;
        opt.ExpireTimeSpan = TimeSpan.FromHours(6);
        opt.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;

        // GIỮ returnUrl mặc định ("returnUrl"), không tự set "" nữa
        // Hạn chế vòng lặp redirect về chính trang Login
        opt.Events = new CookieAuthenticationEvents
        {
            OnRedirectToLogin = ctx =>
            {
                var path = ctx.Request.Path.Value ?? string.Empty;

                // Nếu đang ở trang /Login/* thì không đính kèm returnUrl để tránh lặp
                if (path.StartsWith("/Login", StringComparison.OrdinalIgnoreCase))
                {
                    ctx.Response.Redirect(opt.LoginPath);
                    return Task.CompletedTask;
                }

                // Chỉ thêm returnUrl nếu là local url
                var dest = $"{opt.LoginPath}?returnUrl={Uri.EscapeDataString(ctx.Request.Path + ctx.Request.QueryString)}";
                ctx.Response.Redirect(dest);
                return Task.CompletedTask;
            }
        };
    });

// Authorization
builder.Services.AddAuthorization(opt =>
{
    // dựa trên Claim "Role" = "Admin" (đã set khi đăng nhập)
    opt.AddPolicy("AdminOnly", p => p.RequireClaim("Role", "Admin"));
});

var app = builder.Build();

// Pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Shared/Error");
    app.UseHsts();
}

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.OpenConnection();
    db.Database.ExecuteSqlRaw("PRAGMA foreign_keys = ON;");
    db.Database.ExecuteSqlRaw("PRAGMA journal_mode=WAL;");     // giữ WAL
    db.Database.ExecuteSqlRaw("PRAGMA wal_checkpoint(FULL);");  // ép checkpoint khi start
}

// Trang lỗi chung
app.UseStatusCodePagesWithReExecute("/Shared/Error", "?code={0}");

app.UseHttpsRedirection();
app.UseStaticFiles();

// (tuỳ dự án) Giữ các middleware mã hoá/short link của bạn
app.UseAutoEncrypt();
app.UseShortLinkRewrite();

app.UseMiddleware<ShortLinkRewriteMiddleware>();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// Static assets map (nếu bạn đang dùng extension này)
app.MapStaticAssets();

// Route mặc định
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

// >>> THÊM: route cho Areas (Admin) <<<
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
