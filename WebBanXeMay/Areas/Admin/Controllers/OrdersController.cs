using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebBanXeMay.Data;
using WebBanXeMay.Models;

namespace WebBanXeMay.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Microsoft.AspNetCore.Authorization.Authorize(Policy = "AdminOnly")]
    public class OrdersController : Controller
    {
        private readonly AppDbContext _context;
        public OrdersController(AppDbContext context) => _context = context;

        // GET: /Admin/Orders?status=ChoXacNhan
        public async Task<IActionResult> Index(string? status)
        {
            IQueryable<DonHang> q = _context.DonHangs
                .Include(d => d.ChiTietDHs).ThenInclude(ct => ct.SanPham)  // đúng với model mày
                .Include(d => d.User);                                    // user đặt hàng

            if (!string.IsNullOrWhiteSpace(status) &&
                Enum.TryParse<TrangThaiDonHang>(status, ignoreCase: true, out var st))
            {
                q = q.Where(d => d.TrangThai == st);
            }

            var orders = await q.OrderByDescending(d => d.NgayDH).ToListAsync();
            ViewBag.Statuses = Enum.GetNames(typeof(TrangThaiDonHang)).ToList();
            ViewBag.CurrentStatus = status ?? "";
            return View(orders);
        }

        // GET: /Admin/Orders/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var order = await _context.DonHangs
                .Include(d => d.ChiTietDHs).ThenInclude(ct => ct.SanPham)
                .Include(d => d.User)
                .FirstOrDefaultAsync(d => d.MaDH == id);

            if (order == null) return NotFound();
            return View(order);
        }

        // POST: /Admin/Orders/UpdateStatus
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string nextStatus)
        {
            var order = await _context.DonHangs.FirstOrDefaultAsync(d => d.MaDH == id);
            if (order == null) return NotFound();

            // Danh sách trạng thái theo thứ tự hợp lệ
            var statusOrder = new List<TrangThaiDonHang>
     {
         TrangThaiDonHang.ChoXacNhan,
         TrangThaiDonHang.DangXuLy,
         TrangThaiDonHang.DangGiao,
         TrangThaiDonHang.HoanTat,
         TrangThaiDonHang.DaHuy
     };

            // Parse trạng thái mới
            if (!Enum.TryParse<TrangThaiDonHang>(nextStatus, ignoreCase: true, out var stMoi))
                return BadRequest("Trạng thái không hợp lệ");

            // Lấy vị trí trong danh sách
            int currentIndex = statusOrder.IndexOf(order.TrangThai);
            int newIndex = statusOrder.IndexOf(stMoi);

            // Kiểm tra nếu muốn quay lại trạng thái trước đó
            if (newIndex < currentIndex)
            {
                TempData["Error"] = "❌ Không thể quay lại trạng thái trước!";
                return RedirectToAction(nameof(Index), new { status = order.TrangThai.ToString() });
            }

            // Cho phép cập nhật (chuyển tiếp hoặc giữ nguyên)
            order.TrangThai = stMoi;
            await _context.SaveChangesAsync();

            TempData["Success"] = "✅ Cập nhật trạng thái thành công!";
            return RedirectToAction(nameof(Index), new { status = stMoi.ToString() });
        }
    }
    }
