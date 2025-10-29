using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebBanXeMay.Data;
using WebBanXeMay.Models;

namespace WebBanXeMay.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Microsoft.AspNetCore.Authorization.Authorize(Policy = "AdminOnly")]
    public class ProductsController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;

        public ProductsController(AppDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // GET: /Admin/Products
        public async Task<IActionResult> Index(string? q, int? maLoai, int? maTH)
        {
            var query = _context.SanPhams
                                .Include(s => s.Loai)
                                .Include(s => s.ThuongHieu)
                                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(q))
                query = query.Where(x => x.TenSP.Contains(q) || x.Slug.Contains(q));

            if (maLoai.HasValue) query = query.Where(x => x.MaLoai == maLoai.Value);
            if (maTH.HasValue) query = query.Where(x => x.MaTH == maTH.Value);

            ViewBag.LoaiList = new SelectList(await _context.Loais.ToListAsync(), "MaLoai", "TenLoai", maLoai);
            ViewBag.THList = new SelectList(await _context.ThuongHieus.ToListAsync(), "MaTH", "TenTH", maTH);

            var list = await query.OrderByDescending(x => x.MaSP).ToListAsync();
            return View(list);
        }

        // GET: /Admin/Products/Create
        public async Task<IActionResult> Create()
        {
            await FillDropdowns();
            return View(new SanPham());
        }

        // POST: /Admin/Products/Create
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(SanPham model, IFormFile? image)
        {
            if (string.IsNullOrWhiteSpace(model.Slug))
                model.Slug = ToSlug(model.TenSP);

            if (await _context.SanPhams.AnyAsync(s => s.Slug == model.Slug))
                ModelState.AddModelError(nameof(model.Slug), "Slug đã tồn tại.");

            if (image != null && image.Length > 0)
            {
                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(image.FileName)}";
                var path = Path.Combine(_env.WebRootPath, "images", "products", fileName);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                using var fs = new FileStream(path, FileMode.Create);
                await image.CopyToAsync(fs);
                model.ImageUrl = $"/images/products/{fileName}";
            }

            if (!ModelState.IsValid)
            {
                await FillDropdowns();
                return View(model);
            }

            _context.SanPhams.Add(model);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // GET: /Admin/Products/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var sp = await _context.SanPhams.FindAsync(id);
            if (sp == null) return NotFound();
            await FillDropdowns(sp.MaLoai, sp.MaTH);
            return View(sp);
        }

        // POST: /Admin/Products/Edit/5  (có kiểm soát cạnh tranh RowVersion)
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, SanPham model, IFormFile? image)
        {
            if (id != model.MaSP) return BadRequest();

            var sp = await _context.SanPhams.FirstOrDefaultAsync(s => s.MaSP == id);
            if (sp == null) return NotFound();

            // Check slug trùng (trừ chính nó)
            if (string.IsNullOrWhiteSpace(model.Slug))
                model.Slug = ToSlug(model.TenSP);
            var slugTrung = await _context.SanPhams.AnyAsync(s => s.Slug == model.Slug && s.MaSP != id);
            if (slugTrung) ModelState.AddModelError(nameof(model.Slug), "Slug đã tồn tại.");

            if (!ModelState.IsValid)
            {
                await FillDropdowns(model.MaLoai, model.MaTH);
                return View(model);
            }

            // Gắn original RowVersion để bắt concurrency
            if (model.RowVersion != null)
                _context.Entry(sp).Property(nameof(sp.RowVersion)).OriginalValue = model.RowVersion;

            // Upload ảnh mới (nếu có)
            if (image != null && image.Length > 0)
            {
                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(image.FileName)}";
                var path = Path.Combine(_env.WebRootPath, "images", "products", fileName);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                using var fs = new FileStream(path, FileMode.Create);
                await image.CopyToAsync(fs);
                sp.ImageUrl = $"/images/products/{fileName}";
            }

            // Cập nhật field
            sp.TenSP = model.TenSP;
            sp.Slug = model.Slug;
            sp.Gia = model.Gia;
            sp.SoLuong = model.SoLuong;
            sp.CC = model.CC;
            sp.MoTa = model.MoTa;
            sp.IsActive = model.IsActive;
            sp.MaLoai = model.MaLoai;
            sp.MaTH = model.MaTH;

            try
            {
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateConcurrencyException)
            {
                ModelState.AddModelError(string.Empty, "Sản phẩm vừa được chỉnh sửa bởi người khác. Vui lòng tải lại và thử lại.");
                await FillDropdowns(model.MaLoai, model.MaTH);
                return View(model);
            }
        }

        // POST: /Admin/Products/Delete/5
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var sp = await _context.SanPhams.FindAsync(id);
            if (sp == null) return NotFound();
            _context.SanPhams.Remove(sp);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // ===== Helpers =====
        private async Task FillDropdowns(int? maLoai = null, int? maTH = null)
        {
            ViewBag.LoaiList = new SelectList(await _context.Loais.ToListAsync(), "MaLoai", "TenLoai", maLoai);
            ViewBag.THList = new SelectList(await _context.ThuongHieus.ToListAsync(), "MaTH", "TenTH", maTH);
        }

        private static string ToSlug(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return "";
            var s = text.Trim().ToLowerInvariant();
            s = s.Replace('đ', 'd');

            // Bỏ dấu tiếng Việt
            var decomp = s.Normalize(System.Text.NormalizationForm.FormD);
            var sb = new System.Text.StringBuilder(decomp.Length);
            foreach (var ch in decomp)
            {
                var cat = System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch);
                if (cat != System.Globalization.UnicodeCategory.NonSpacingMark)
                    sb.Append(ch);
            }
            s = sb.ToString().Normalize(System.Text.NormalizationForm.FormC);

            // Chuẩn hóa slug
            s = System.Text.RegularExpressions.Regex.Replace(s, @"\s+", "-");
            s = System.Text.RegularExpressions.Regex.Replace(s, @"[^a-z0-9\-]", "");
            s = System.Text.RegularExpressions.Regex.Replace(s, @"-+", "-").Trim('-');
            return s;
        }

    }
}
