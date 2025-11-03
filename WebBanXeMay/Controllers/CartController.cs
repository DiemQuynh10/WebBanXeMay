using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using WebBanXeMay.Data;
using WebBanXeMay.Models;
using WebBanXeMay.Models.ViewModels;

namespace WebBanXeMay.Controllers
{
    public class CartController : Controller
    {
        private readonly AppDbContext _db;
        public CartController(AppDbContext db) => _db = db;

        // ===== Helpers ===== lấy userId chuẩn hóa giỏ hàng
        private string? UserId =>
            User?.Claims.FirstOrDefault(c => c.Type.EndsWith("/nameidentifier"))?.Value;

        private async Task<Cart> GetOrCreateCartAsync(string userId, CancellationToken ct = default)
        {
            var cart = await _db.Carts
                                .Include(c => c.Items)
                                .FirstOrDefaultAsync(c => c.UserId == userId, ct);
            if (cart == null)
            {
                cart = new Cart { UserId = userId };
                _db.Carts.Add(cart);
                await _db.SaveChangesAsync(ct);
                await _db.Entry(cart).Collection(c => c.Items).LoadAsync(ct);
            }
            return cart;
        }

        private static CartItem ToVM(CartLine x) => new CartItem
        {
            MaSP = x.MaSP,
            TenSP = x.TenSP,
            ImageUrl = x.ImageUrl,
            Gia = x.Gia,
            SoLuong = x.SoLuong
        };

        // ===== DTOs cho JSON body =====
        public class AddCartRequest { public int maSP { get; set; } public int quantity { get; set; } = 1; }
        public class UpdateCartRequest { public int maSP { get; set; } public int quantity { get; set; } }
        public class RemoveCartRequest { public int maSP { get; set; } }

        // ===== Trang /Cart (xem giỏ): yêu cầu đăng nhập =====
        [Authorize]
        public async Task<IActionResult> Index(CancellationToken ct)
        {
            var cart = await GetOrCreateCartAsync(UserId!, ct);
            var items = cart.Items.Select(ToVM).ToList();
            ViewBag.Total = items.Sum(i => i.ThanhTien);
            return View(items); // Views/Cart/Index.cshtml
        }

        // ===== API Count (cho badge header) – không bắt buộc login =====
        [HttpGet]
        public async Task<IActionResult> Count(CancellationToken ct)
        {
            if (!(User?.Identity?.IsAuthenticated ?? false))
                return Json(new { count = 0, total = 0m });

            var cart = await _db.Carts.Include(c => c.Items)
                                      .FirstOrDefaultAsync(c => c.UserId == UserId, ct);
            var count = cart?.Items.Sum(x => x.SoLuong) ?? 0;
            var total = cart?.Items.Sum(x => x.Gia * x.SoLuong) ?? 0m;
            return Json(new { count, total });
        }

        // ===== API Mini (mini-cart) – không bắt buộc login =====
        [HttpGet]
        public async Task<IActionResult> Mini(CancellationToken ct)
        {
            if (!(User?.Identity?.IsAuthenticated ?? false))
                return Json(new { items = Array.Empty<CartItem>(), total = 0m });

            var cart = await _db.Carts.Include(c => c.Items)
                                      .FirstOrDefaultAsync(c => c.UserId == UserId, ct);
            var items = cart?.Items.Select(ToVM).ToList() ?? new List<CartItem>();
            var total = items.Sum(i => i.ThanhTien);
            return Json(new { items, total });
        }

        [Authorize]
        [HttpPost]
        [AutoValidateAntiforgeryToken]
        public async Task<IActionResult> AddJson([FromBody] AddCartRequest input, CancellationToken ct)
        {
            var qty = input.quantity < 1 ? 1 : input.quantity;

            // Lấy sản phẩm (AsNoTracking để đọc nhẹ)
            var sp = await _db.SanPhams.AsNoTracking()
                                       .FirstOrDefaultAsync(x => x.MaSP == input.maSP, ct);
            if (sp == null) return NotFound();

            // 1) Hết hàng => chặn
            if (sp.SoLuong <= 0)
                return BadRequest(new { ok = false, message = "Sản phẩm đã hết hàng." });

            var cart = await GetOrCreateCartAsync(UserId!, ct);

            // Số đang có trong giỏ
            var line = cart.Items.FirstOrDefault(i => i.MaSP == input.maSP);
            var dangTrongGio = line?.SoLuong ?? 0;

            // 2) Vượt tồn kho => chặn
            if (dangTrongGio + qty > sp.SoLuong)
            {
                var conLai = Math.Max(0, sp.SoLuong - dangTrongGio);
                return BadRequest(new { ok = false, message = $"Chỉ còn {conLai} chiếc trong kho." });
            }

            // 3) Hợp lệ => thêm/cộng dồn
            if (line == null)
            {
                cart.Items.Add(new CartLine
                {
                    MaSP = sp.MaSP,
                    SoLuong = qty,
                    Gia = sp.Gia,
                    TenSP = sp.TenSP,
                    ImageUrl = string.IsNullOrWhiteSpace(sp.ImageUrl)
                        ? "~/images/hero-showroom.jpg" : sp.ImageUrl
                });
            }
            else line.SoLuong += qty;

            cart.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);

            var count = cart.Items.Sum(x => x.SoLuong);
            var total = cart.Items.Sum(x => x.Gia * x.SoLuong);
            return Json(new { ok = true, count, total });
        }


        [Authorize]
        [HttpPost]
        [AutoValidateAntiforgeryToken]
        public async Task<IActionResult> UpdateJson([FromBody] UpdateCartRequest input, CancellationToken ct)
        {
            var cart = await GetOrCreateCartAsync(UserId!, ct);
            var line = cart.Items.FirstOrDefault(i => i.MaSP == input.maSP);
            if (line == null) return NotFound(new { ok = false, message = "Không tìm thấy dòng giỏ hàng." });

            // Lấy tồn kho hiện tại
            var sp = await _db.SanPhams.AsNoTracking()
                                       .FirstOrDefaultAsync(x => x.MaSP == input.maSP, ct);
            if (sp == null) return NotFound();

            var newQty = input.quantity <= 0 ? 0 : input.quantity;

            if (newQty == 0)
            {
                _db.CartLines.Remove(line);
            }
            else
            {
                if (newQty > sp.SoLuong)
                    return BadRequest(new { ok = false, message = $"Chỉ còn {sp.SoLuong} chiếc trong kho." });

                line.SoLuong = newQty;
            }

            cart.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);

            var count = cart.Items.Sum(x => x.SoLuong);
            var total = cart.Items.Sum(x => x.Gia * x.SoLuong);
            return Json(new { ok = true, count, total });
        }


        // ===== RemoveJson (AJAX) – yêu cầu đăng nhập =====
        [Authorize]
        [HttpPost]
        [AutoValidateAntiforgeryToken]
        public async Task<IActionResult> RemoveJson([FromBody] RemoveCartRequest input, CancellationToken ct)
        {
            var cart = await GetOrCreateCartAsync(UserId!, ct);
            var lines = cart.Items.Where(i => i.MaSP == input.maSP).ToList();
            if (lines.Count > 0)
            {
                _db.CartLines.RemoveRange(lines);
                cart.UpdatedAt = DateTime.UtcNow;
                await _db.SaveChangesAsync(ct);
            }

            var count = cart.Items.Sum(x => x.SoLuong);
            var total = cart.Items.Sum(x => x.Gia * x.SoLuong);
            return Json(new { ok = true, count, total });
        }

        // ===== (tuỳ chọn) các action submit form truyền thống – nếu bạn không dùng có thể bỏ =====
        [Authorize, HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Add(int maSP, int quantity = 1, CancellationToken ct = default)
        {
            var res = await AddJson(new AddCartRequest { maSP = maSP, quantity = quantity }, ct) as JsonResult;
            return RedirectToAction(nameof(Index));
        }

        [Authorize, HttpPost]
        public async Task<IActionResult> Update(int maSP, int quantity, CancellationToken ct = default)
        {
            await UpdateJson(new UpdateCartRequest { maSP = maSP, quantity = quantity }, ct);
            return RedirectToAction(nameof(Index));
        }

        [Authorize, HttpPost]
        public async Task<IActionResult> Remove(int maSP, CancellationToken ct = default)
        {
            await RemoveJson(new RemoveCartRequest { maSP = maSP }, ct);
            return RedirectToAction(nameof(Index));
        }

        [Authorize, HttpPost]
        public async Task<IActionResult> Clear(CancellationToken ct = default)
        {
            var cart = await GetOrCreateCartAsync(UserId!, ct);
            _db.CartLines.RemoveRange(cart.Items);
            cart.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync(ct);
            return RedirectToAction(nameof(Index));
        }
    }
}
