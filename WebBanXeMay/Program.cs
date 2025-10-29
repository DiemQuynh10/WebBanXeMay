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

// ===== Session (tuỳ: nếu giỏ dùng DB rồi thì có thể bỏ) =====
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(o =>
{
    o.IdleTimeout = TimeSpan.FromHours(12);
    o.Cookie.HttpOnly = true;
    o.Cookie.IsEssential = true;
});

// ===== DI cho CartService (nếu dùng) =====
// builder.Services.AddScoped<ICartService, CartService>();

var app = builder.Build();

// ===== Seed dữ liệu (roles/users) =====
using (var scope = app.Services.CreateScope())
{
    var sp = scope.ServiceProvider;
    var userMgr = sp.GetRequiredService<UserManager<ApplicationUser>>();
    var roleMgr = sp.GetRequiredService<RoleManager<IdentityRole>>();
    var db = sp.GetRequiredService<AppDbContext>();
    await DataSeeder.SeedAsync(userMgr, roleMgr, db);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.UseSession();          // nếu dùng session, để trước endpoints
app.UseAuthentication();
app.UseAuthorization();

// ===== Endpoints =====
app.MapRazorPages(); // cho /Identity/Account/* (Default UI)
app.MapControllers();

// ⚠️ Quan trọng: map Areas trước default, và để controller mặc định là Dashboard trong Area
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
