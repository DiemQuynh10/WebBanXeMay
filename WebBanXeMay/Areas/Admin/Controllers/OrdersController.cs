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

            if (!Enum.TryParse<TrangThaiDonHang>(nextStatus, ignoreCase: true, out var st))
                return BadRequest("Trạng thái không hợp lệ");

            order.TrangThai = st;
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index), new { status = nextStatus });
        }
    }
}
