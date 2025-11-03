using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WebBanXeMay.Data;
using WebBanXeMay.Models;

var builder = WebApplication.CreateBuilder(args);

// ===== Database (SQL Server) =====
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// ===== Identity + Default UI (Razor Pages) =====
builder.Services.AddIdentity<ApplicationUser, IdentityRole>()
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders()
    .AddDefaultUI();

// ===== Authorization: policy cho khu vực Admin =====
builder.Services.AddAuthorization(o =>
{
    o.AddPolicy("AdminOnly", p => p.RequireRole("Admin"));
});

// ===== Cookie redirect rules =====
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Identity/Account/Login";
    options.AccessDeniedPath = "/Identity/Account/AccessDenied";

    options.Events = new CookieAuthenticationEvents
    {
        // Chuyển hướng khi CHƯA đăng nhập
        OnRedirectToLogin = ctx =>
        {
            if (IsAjaxOrApi(ctx.Request))
            {
                // AJAX/API => trả 401 để JS tự xử lý (hiện popup / redirect có returnUrl)
                ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            }

            // Non-GET (POST/PUT/DELETE) => tránh lỗi 405 sau khi login xong
            if (!HttpMethods.IsGet(ctx.Request.Method))
            {
                var safeReturn = "/cart"; // hoặc dùng ctx.Request.Headers["Referer"]
                var login = $"{options.LoginPath}?returnUrl={Uri.EscapeDataString(safeReturn)}";
                ctx.Response.Redirect(login);
                return Task.CompletedTask;
            }

            // GET bình thường => cứ 302 tới trang login mặc định
            ctx.Response.Redirect(ctx.RedirectUri);
            return Task.CompletedTask;
        },

        // Chuyển hướng khi KHÔNG đủ quyền
        OnRedirectToAccessDenied = ctx =>
        {
            if (IsAjaxOrApi(ctx.Request))
            {
                ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            }
            ctx.Response.Redirect(ctx.RedirectUri);
            return Task.CompletedTask;
        }
    };
});

// Helper nhận diện AJAX/API
static bool IsAjaxOrApi(HttpRequest req)
{
    if (req.Headers.TryGetValue("X-Requested-With", out var xhr)
        && string.Equals(xhr.ToString(), "XMLHttpRequest", StringComparison.OrdinalIgnoreCase))
        return true;

    if (req.Headers.TryGetValue("Accept", out var accept) &&
        accept.Any(a => a != null && a.Contains("application/json", StringComparison.OrdinalIgnoreCase)))
        return true;

    if (req.Path.StartsWithSegments("/api"))
        return true;

    return false;
}

// ===== MVC + Razor Pages =====
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

// ===== Session =====
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(o =>
{
    o.IdleTimeout = TimeSpan.FromHours(12);
    o.Cookie.HttpOnly = true;
    o.Cookie.IsEssential = true;
});

// ================================================================
// BUILDER HOÀN TẤT
// ================================================================
var app = builder.Build();

// ===== Seed dữ liệu (roles/users) =====
// Code này của bạn đã ĐÚNG VỊ TRÍ
using (var scope = app.Services.CreateScope())
{
    var sp = scope.ServiceProvider;
    var userMgr = sp.GetRequiredService<UserManager<ApplicationUser>>();
    var roleMgr = sp.GetRequiredService<RoleManager<IdentityRole>>();
    var db = sp.GetRequiredService<AppDbContext>();

    // Thêm try-catch để an toàn
    try
    {
        await DataSeeder.SeedAsync(userMgr, roleMgr, db);
    }
    catch (Exception ex)
    {
        var logger = sp.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Đã xảy ra lỗi khi seed data.");
    }
}

// ================================================================
// CONFIGURE HTTP PIPELINE (SẮP XẾP LẠI)
// ================================================================

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles(); // Phục vụ file CSS, JS, Images

app.UseRouting(); // 1. Bắt đầu định tuyến

app.UseSession(); // 2. Dùng Session

app.UseAuthentication(); // 3. Xác thực (biết bạn là ai)
app.UseAuthorization(); // 4. Phân quyền (bạn được làm gì)

// 5. MAP CÁC ENDPOINTS (PHẢI SAU KHI PHÂN QUYỀN)

// Dòng này của bạn bị lặp (đã xóa)
// app.MapControllerRoute(
//     name: "default",
//     pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages(); // Cho /Identity/Account/* (Default UI)

// ⚠️ Quan trọng: map Areas trước default
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

// Map default (controller=Home) sau cùng
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Dòng này bị thiếu trong file của bạn (hoặc bạn xóa nhầm), 
// nó cần thiết nếu bạn không dùng "app.MapControllerRoute" cho mọi thứ
// app.MapControllers(); // GHI CHÚ: Bạn đã dùng MapControllerRoute nên dòng này OK

app.Run(); // Chạy ứng dụng