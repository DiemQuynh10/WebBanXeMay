using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebBanXeMay.Data;
using WebBanXeMay.Models;
using WebBanXeMay.Models.ViewModels;

[Route("checkout")]
public class CheckoutController : Controller
{
    private readonly AppDbContext _db;
    public CheckoutController(AppDbContext db) { _db = db; }

    // ===== Helpers =====
    private string? UserId =>
        User?.Claims.FirstOrDefault(c => c.Type.EndsWith("/nameidentifier"))?.Value;

    private static List<int> ParseIds(string? ids) =>
        string.IsNullOrWhiteSpace(ids)
            ? new List<int>()
            : ids.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(s => int.TryParse(s, out var i) ? i : -1)
                .Where(i => i > 0)
                .Distinct()
                .ToList();

    private static decimal CalcShipping(decimal sub) => sub >= 20_000_000m ? 0m : 50_000m;

    private static CartItem ToVM(CartLine x) => new CartItem
    {
        MaSP = x.MaSP,
        TenSP = x.TenSP,
        ImageUrl = x.ImageUrl,
        Gia = x.Gia,
        SoLuong = x.SoLuong
    };

    // ===== GET /checkout?ids=... =====
    // YÊU CẦU ĐĂNG NHẬP để đọc giỏ từ DB
    [Authorize]
    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] string? ids, CancellationToken ct)
    {
        var uid = UserId!;
        var idList = ParseIds(ids); // lấy danh sách hàng người dùng chọn

        var cart = await _db.Carts
            .Include(c => c.Items)
            .FirstOrDefaultAsync(c => c.UserId == uid, ct);

        if (cart == null || cart.Items.Count == 0)
            return RedirectToAction("Index", "Cart");

        // Intersect ids với giỏ
        var cartIds = cart.Items.Select(i => i.MaSP).ToHashSet();
        var selected = (idList.Count > 0)
            ? idList.Where(x => cartIds.Contains(x)).Distinct().ToList()
            : cart.Items.Select(i => i.MaSP).ToList();

        // Fallback: nếu ids không hợp lệ -> dùng toàn bộ giỏ
        if (selected.Count == 0)
            selected = cart.Items.Select(i => i.MaSP).ToList();

        var lines = cart.Items.Where(i => selected.Contains(i.MaSP)).ToList();
        var items = lines.Select(ToVM).ToList();

        var sub = items.Sum(i => i.Gia * i.SoLuong);
        var ship = CalcShipping(sub);

        ViewBag.Items = items;
        ViewBag.SubTotal = sub;
        ViewBag.Shipping = ship;
        ViewBag.Total = sub + ship;
        ViewBag.Ids = string.Join(',', selected);   // luôn có giá trị hợp lệ

        return View(new CheckoutVM());
    }


    // ===== POST /checkout/place-order =====
    [Authorize]
    [ValidateAntiForgeryToken]
    [HttpPost("place-order", Name = "CheckoutPlaceOrder")]
    public async Task<IActionResult> PlaceOrder(CheckoutVM model, [FromForm] string ids, CancellationToken ct)
    {
        var uid = UserId!;
        var idList = ParseIds(ids);

        var cart = await _db.Carts
            .Include(c => c.Items)
            .FirstOrDefaultAsync(c => c.UserId == uid, ct);

        if (cart == null || cart.Items.Count == 0)
            return RedirectToAction(nameof(Index), new { ids });

        var lines = (idList.Count == 0)
            ? cart.Items.ToList()
            : cart.Items.Where(i => idList.Contains(i.MaSP)).ToList();

        if (lines.Count == 0)
            return RedirectToAction(nameof(Index), new { ids });

        if (!ModelState.IsValid)
        {
            var items0 = lines.Select(ToVM).ToList();
            var sub0 = items0.Sum(i => i.Gia * i.SoLuong);
            var ship0 = CalcShipping(sub0);
            ViewBag.Items = items0; ViewBag.SubTotal = sub0; ViewBag.Shipping = ship0; ViewBag.Total = sub0 + ship0; ViewBag.Ids = ids;
            return View("Index", model);
        }

        // Re-price + kiểm kho từ DB (đọc lại sản phẩm thật)
        var maList = lines.Select(l => l.MaSP).Distinct().ToList();
        var products = await _db.SanPhams.Where(sp => maList.Contains(sp.MaSP))
                            .ToDictionaryAsync(sp => sp.MaSP, ct);

        foreach (var line in lines)
        {
            if (!products.TryGetValue(line.MaSP, out var sp) || !sp.IsActive)
                ModelState.AddModelError("", $"Sản phẩm {line.TenSP} không còn bán.");
            else if (sp.SoLuong < line.SoLuong)
                ModelState.AddModelError("", $"Sản phẩm {sp.TenSP} chỉ còn {sp.SoLuong} chiếc.");
        }
        if (!ModelState.IsValid)
        {
            var items0 = lines.Select(ToVM).ToList();
            var sub0 = items0.Sum(i => i.ThanhTien);
            var ship0 = CalcShipping(sub0);
            ViewBag.Items = items0; ViewBag.SubTotal = sub0; ViewBag.Shipping = ship0; ViewBag.Total = sub0 + ship0; ViewBag.Ids = ids;
            return View("Index", model);
        }

        // Tính lại theo giá hiện tại 
        decimal sub = 0m;
        foreach (var line in lines)
            sub += products[line.MaSP].Gia * line.SoLuong;
        var shipping = CalcShipping(sub);
        var total = sub + shipping;

        // Tạo đơn
        var order = new DonHang
        {
            UserId = uid,
            NgayDH = DateTime.Now,
            TrangThai = TrangThaiDonHang.ChoXacNhan,
            TongTien = total,
            NguoiNhan = model.NguoiNhan,
            Phone = model.Phone,
            DiaChi = model.DiaChi
        };

        foreach (var line in lines)
        {
            var sp = products[line.MaSP];
            sp.SoLuong -= line.SoLuong; 

            order.ChiTietDHs.Add(new ChiTietDH
            {
                MaSP = sp.MaSP,
                SoLuong = line.SoLuong,
                Gia = sp.Gia // snapshot giá tại thời điểm đặt
            });
        }

        _db.DonHangs.Add(order);

        // Xoá các dòng đã mua khỏi giỏ
        _db.CartLines.RemoveRange(lines);

        await _db.SaveChangesAsync(ct);

        return RedirectToAction(nameof(Success), new { id = order.MaDH });
    }

    // ===== GET /checkout/success/{id} =====
    [HttpGet("success/{id:int}")]
    public async Task<IActionResult> Success(int id, CancellationToken ct)
    {
        var order = await _db.DonHangs
            .Include(o => o.ChiTietDHs).ThenInclude(ctdh => ctdh.SanPham)
            .FirstOrDefaultAsync(o => o.MaDH == id, ct);

        if (order == null) return NotFound();
        return View(order);
    }
}
