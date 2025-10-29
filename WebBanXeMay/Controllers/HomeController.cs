// Controllers/HomeController.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebBanXeMay.Models;

public class HomeController : Controller
{
    private readonly AppDbContext _db;
    public HomeController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        // Lấy 8 xe mới/đang bán, kèm hãng & loại
        ViewBag.NoiBat = await _db.SanPhams
            .Include(x => x.ThuongHieu)
            .Include(x => x.Loai)
            .Where(x => x.IsActive)
            .OrderByDescending(x => x.MaSP)   // hoặc .OrderBy(x => x.TenSP)
            .Take(8)
            .ToListAsync();

        return View();
    }
}
