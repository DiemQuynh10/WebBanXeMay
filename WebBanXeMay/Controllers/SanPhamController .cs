using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebBanXeMay.Models;

public class SanPhamController : Controller
{
    private readonly AppDbContext _db;
    public SanPhamController(AppDbContext db) => _db = db;

    // /SanPham?brand=yamaha&loai=tay-ga&q=vision&page=1
    public async Task<IActionResult> Index(string? brand, string? loai, string? q, int page = 1, int pageSize = 12)
    {
        var query = _db.SanPhams
            .Include(x => x.ThuongHieu)
            .Include(x => x.Loai)
            .Where(x => x.IsActive);

        if (!string.IsNullOrWhiteSpace(brand))
            query = query.Where(x => x.ThuongHieu!.Slug == brand);

        if (!string.IsNullOrWhiteSpace(loai))
            query = query.Where(x => x.Loai!.Slug == loai);

        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(x => x.TenSP.Contains(q));

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(x => x.TenSP)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        ViewBag.Total = total;
        ViewBag.Page = page;
        ViewBag.PageSize = pageSize;
        ViewBag.Brand = brand;
        ViewBag.Loai = loai;
        ViewBag.Q = q;

        ViewBag.Brands = await _db.ThuongHieus.OrderBy(x => x.TenTH).ToListAsync();
        ViewBag.Loais = await _db.Loais.OrderBy(x => x.TenLoai).ToListAsync();

        return View(items);
    }

    [HttpGet]
    [Route("SanPham/Details")]
    public async Task<IActionResult> Details([FromQuery] string slug)
    {
        if (string.IsNullOrWhiteSpace(slug)) return NotFound();

        var sp = await _db.SanPhams
            .Include(x => x.ThuongHieu)
            .Include(x => x.Loai)
            .FirstOrDefaultAsync(x => x.Slug == slug);

        if (sp == null) return NotFound();

        return View(sp); // <<< BẮT BUỘC truyền model
    }
}
