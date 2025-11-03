// Controllers/HomeController.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebBanXeMay.Data;           // <- thêm dòng này
using WebBanXeMay.Models;
using WebBanXeMay.Models.ViewModels;
using System.Linq;

public class HomeController : Controller
{
    private readonly AppDbContext _db;
    public HomeController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        // ===== 1) Lấy top bán chạy theo MaSP =====
        var soldAgg = await _db.ChiTietDHs
            .Include(ct => ct.DonHang) // để lọc trạng thái
            .Where(ct => ct.DonHang!.TrangThai == TrangThaiDonHang.HoanTat)
            // Nếu muốn 30 ngày gần nhất thì thêm điều kiện ngày:
            // .Where(ct => ct.DonHang!.NgayDH >= DateTime.Today.AddDays(-30))
            .GroupBy(ct => ct.MaSP)
            .Select(g => new
            {
                MaSP = g.Key,
                Sold = g.Sum(x => x.SoLuong),
                Revenue = g.Sum(x => x.SoLuong * x.Gia)
            })
            .OrderByDescending(x => x.Sold)
            .ThenByDescending(x => x.Revenue)
            .Take(8)
            .ToListAsync();

        var ids = soldAgg.Select(x => x.MaSP).ToList();

        // ===== 2) Lấy thông tin sản phẩm tương ứng (kèm Hãng/Loại) =====
        var spList = await _db.SanPhams
            .Include(sp => sp.ThuongHieu)
            .Include(sp => sp.Loai)
            .Where(sp => ids.Contains(sp.MaSP))
            .ToListAsync();

        // Map nhanh để ghép VM theo đúng thứ tự top
        var map = spList.ToDictionary(sp => sp.MaSP);
        var topSelling = soldAgg
            .Where(a => map.ContainsKey(a.MaSP))
            .Select(a => new TopSellingVM
            {
                SanPham = map[a.MaSP],
                Sold = a.Sold,
                Revenue = a.Revenue
            })
            .ToList();

        ViewBag.TopSelling = topSelling;
        return View();
    }
}
