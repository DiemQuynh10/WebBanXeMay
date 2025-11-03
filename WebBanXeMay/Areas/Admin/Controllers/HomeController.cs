using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebBanXeMay.Models;
using System.Linq;

namespace WebBanXeMay.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class HomeController : Controller
    {
        private readonly AppDbContext _context;

        public HomeController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // --- Thống kê nhanh ---
            ViewBag.TongXe = await _context.SanPhams.CountAsync();
            ViewBag.KhachHang = await _context.Users.CountAsync();
            ViewBag.DonHangCho = await _context.DonHangs.CountAsync(d => d.TrangThai == TrangThaiDonHang.ChoXacNhan);
            ViewBag.DoanhThu = await _context.DonHangs
                .Where(d => d.TrangThai == TrangThaiDonHang.HoanTat)
                .SumAsync(d => (decimal?)d.TongTien) ?? 0;

            // --- Biểu đồ doanh thu theo tháng ---
            var now = DateTime.Now;
            var doanhThuTheoThang = await _context.DonHangs
                .Where(d => d.TrangThai == TrangThaiDonHang.HoanTat && d.NgayDH.Year == now.Year)
                .GroupBy(d => d.NgayDH.Month)
                .Select(g => new { Thang = g.Key, Tong = g.Sum(x => x.TongTien) })
                .OrderBy(g => g.Thang)
                .ToListAsync();

            ViewBag.Labels = string.Join(",", doanhThuTheoThang.Select(x => $"'Tháng {x.Thang}'"));
            ViewBag.Values = string.Join(",", doanhThuTheoThang.Select(x => x.Tong));

            // --- Top 5 xe bán chạy ---
            var topXe = await _context.ChiTietDHs
                .Include(c => c.SanPham)
                .Where(c => c.DonHang.TrangThai == TrangThaiDonHang.HoanTat)
                .GroupBy(c => c.SanPham!.TenSP)
                .Select(g => new
                {
                    TenSP = g.Key,
                    TongSoLuong = g.Sum(x => x.SoLuong)
                })
                .OrderByDescending(x => x.TongSoLuong)
                .Take(5)
                .ToListAsync();
            ViewBag.TopXe = topXe;

            // --- 5 đơn hàng mới nhất ---
            var donMoi = await _context.DonHangs
                .Include(d => d.User)
                .OrderByDescending(d => d.NgayDH)
                .Take(5)
                .ToListAsync();
            ViewBag.DonMoi = donMoi;

            // --- Biểu đồ tròn trạng thái đơn hàng ---
            var trangThaiThongKe = await _context.DonHangs
                .GroupBy(d => d.TrangThai)
                .Select(g => new
                {
                    Ten = g.Key.ToString(),
                    SoLuong = g.Count()
                })
                .ToListAsync();
            ViewBag.TrangThaiLabel = string.Join(",", trangThaiThongKe.Select(x => $"'{x.Ten}'"));
            ViewBag.TrangThaiValue = string.Join(",", trangThaiThongKe.Select(x => x.SoLuong));

            return View();
        }
    }
}