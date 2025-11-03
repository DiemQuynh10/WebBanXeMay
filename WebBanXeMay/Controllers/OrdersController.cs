using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebBanXeMay.Data;
using WebBanXeMay.Models;
using WebBanXeMay.Models.ViewModels;

namespace WebBanXeMay.Controllers
{
    [Authorize]
    [Route("orders")]
    public class OrdersController : Controller
    {
        private readonly AppDbContext _db;
        public OrdersController(AppDbContext db) => _db = db;

        private string? UserId =>
            User?.Claims.FirstOrDefault(c => c.Type.EndsWith("/nameidentifier"))?.Value;

        [HttpGet("")]
        public async Task<IActionResult> Index([FromQuery] TrangThaiDonHang? status, CancellationToken ct)
        {
            var uid = UserId!;
            var q = _db.DonHangs.AsNoTracking().Where(o => o.UserId == uid);
            if (status.HasValue) q = q.Where(o => o.TrangThai == status.Value);

            var orders = await q.OrderByDescending(o => o.NgayDH)
                .Select(o => new MyOrderListItem
                {
                    MaDH = o.MaDH,
                    NgayDH = o.NgayDH,
                    TrangThai = o.TrangThai,
                    TongTien = o.TongTien,
                    SoMatHang = o.ChiTietDHs.Count,
                    PreviewItems = o.ChiTietDHs.OrderBy(ct => ct.MaCT).Take(3)
                        .Select(ct => new MyOrderPreviewItem
                        {
                            TenSP = ct.SanPham.TenSP,
                            SoLuong = ct.SoLuong,
                            ImageUrl = string.IsNullOrWhiteSpace(ct.SanPham.ImageUrl)
                                ? "/images/hero-showroom.jpg"
                                : ct.SanPham.ImageUrl!
                        }).ToList()
                })
                .ToListAsync(ct);

            ViewBag.SelectedStatus = status;
            return View(orders);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> Details(int id, CancellationToken ct)
        {
            var uid = UserId!;
            var o = await _db.DonHangs
                .Include(x => x.ChiTietDHs).ThenInclude(ct => ct.SanPham)
                .FirstOrDefaultAsync(x => x.MaDH == id && x.UserId == uid, ct);
            if (o == null) return NotFound();

            var vm = new MyOrderDetailsVM
            {
                MaDH = o.MaDH,
                NgayDH = o.NgayDH,
                TrangThai = o.TrangThai,
                TongTien = o.TongTien,
                NguoiNhan = o.NguoiNhan,
                Phone = o.Phone,
                DiaChi = o.DiaChi,
                Items = o.ChiTietDHs.Select(ct => new MyOrderDetailsItem
                {
                    TenSP = ct.SanPham?.TenSP ?? ("SP#" + ct.MaSP),
                    ImageUrl = string.IsNullOrWhiteSpace(ct.SanPham?.ImageUrl)
                        ? "/images/hero-showroom.jpg"
                        : ct.SanPham!.ImageUrl!,
                    Gia = ct.Gia,
                    SoLuong = ct.SoLuong
                }).ToList()
            };
            return View(vm);
        }
        // GET /orders/count  -> trả về tổng số đơn + số đơn chờ xác nhận
        [Authorize]
        [HttpGet("count")]
        public async Task<IActionResult> Count(CancellationToken ct)
        {
            var uid = User?.Claims.FirstOrDefault(c => c.Type.EndsWith("/nameidentifier"))?.Value!;
            var q = _db.DonHangs.AsNoTracking().Where(o => o.UserId == uid);

            var total = await q.CountAsync(ct);
            var pending = await q.CountAsync(o => o.TrangThai == TrangThaiDonHang.ChoXacNhan, ct);

            return Json(new { total, pending });
        }

        // POST /orders/cancel/5
[Authorize]
[ValidateAntiForgeryToken]
[HttpPost("cancel/{id:int}")]
public async Task<IActionResult> Cancel(int id, CancellationToken ct)
{
    var uid = User?.Claims.FirstOrDefault(c => c.Type.EndsWith("/nameidentifier"))?.Value;
    if (uid == null) return Unauthorized();

    // Tìm đơn của chính user
    var order = await _db.DonHangs
        .Include(o => o.ChiTietDHs)
        .FirstOrDefaultAsync(o => o.MaDH == id && o.UserId == uid, ct);

    if (order == null)
        return NotFound();

    // Chỉ được huỷ nếu còn chờ xác nhận
    if (order.TrangThai != TrangThaiDonHang.ChoXacNhan)
        return BadRequest("Chỉ có thể huỷ đơn khi đang chờ xác nhận.");

    // Cộng lại tồn kho
    var productIds = order.ChiTietDHs.Select(c => c.MaSP).ToList();
    var products = await _db.SanPhams.Where(p => productIds.Contains(p.MaSP)).ToListAsync(ct);
    foreach (var line in order.ChiTietDHs)
    {
        var sp = products.FirstOrDefault(p => p.MaSP == line.MaSP);
        if (sp != null)
            sp.SoLuong += line.SoLuong;
    }

    // Cập nhật trạng thái đơn
    order.TrangThai = TrangThaiDonHang.DaHuy;

    await _db.SaveChangesAsync(ct);
    TempData["Success"] = "Đơn hàng đã được huỷ thành công.";
    return RedirectToAction(nameof(Details), new { id });
}

    }
}
