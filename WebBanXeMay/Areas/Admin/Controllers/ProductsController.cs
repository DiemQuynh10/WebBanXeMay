using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using WebBanXeMay.Data;
using WebBanXeMay.Models;
using Microsoft.AspNetCore.Authorization;
using System.Text.RegularExpressions;
using WebBanXeMay.Areas.Admin.ViewModels;

namespace WebBanXeMay.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Policy = "AdminOnly")]
    public class ProductsController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;

        public ProductsController(AppDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // ================================================================
        // INDEX (có tìm kiếm + phân trang)
        // ================================================================
        public async Task<IActionResult> Index(string? q, int? maLoai, int? maTH, int page = 1)
        {
            int pageSize = 10;
            var query = _context.SanPhams
                                .Include(s => s.Loai)
                                .Include(s => s.ThuongHieu)
                                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(q))
                query = query.Where(x => x.TenSP.Contains(q) || x.Slug.Contains(q));

            if (maLoai.HasValue) query = query.Where(x => x.MaLoai == maLoai.Value);
            if (maTH.HasValue) query = query.Where(x => x.MaTH == maTH.Value);

            int totalItems = await query.CountAsync();
            var list = await query.OrderByDescending(x => x.MaSP)
                                  .Skip((page - 1) * pageSize)
                                  .Take(pageSize)
                                  .ToListAsync();

            ViewBag.TotalPages = (int)Math.Ceiling((double)totalItems / pageSize);
            ViewBag.PageIndex = page;
            ViewBag.TotalItems = totalItems;
            ViewBag.CurrentSearch = q;
            ViewBag.CurrentLoai = maLoai;
            ViewBag.CurrentTH = maTH;

            ViewBag.LoaiList = new SelectList(await _context.Loais.ToListAsync(), "MaLoai", "TenLoai", maLoai);
            ViewBag.THList = new SelectList(await _context.ThuongHieus.ToListAsync(), "MaTH", "TenTH", maTH);

            return View(list);
        }

        // ================================================================
        // CREATE (GET)
        // ================================================================
        public async Task<IActionResult> Create()
        {
            await FillDropdowns();
            return View(new ProductCreateViewModel());
        }

        // ================================================================
        // CREATE (POST)
        // ================================================================
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProductCreateViewModel model, IFormFile? image)
        {
            if (!ModelState.IsValid)
            {
                await FillDropdowns();
                return View(model);
            }

            var slug = ToSlug(model.TenSP);
            if (await _context.SanPhams.AnyAsync(s => s.Slug == slug))
            {
                ModelState.AddModelError("TenSP", "Sản phẩm này đã tồn tại (slug trùng).");
                await FillDropdowns();
                return View(model);
            }

            string? imageUrl = null;
            if (image != null && image.Length > 0)
            {
                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(image.FileName)}";
                var path = Path.Combine(_env.WebRootPath, "images", "products", fileName);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                using var fs = new FileStream(path, FileMode.Create);
                await image.CopyToAsync(fs);
                imageUrl = $"/images/products/{fileName}";
            }

            var sp = new SanPham
            {
                TenSP = model.TenSP,
                Gia = model.Gia,
                SoLuong = model.SoLuong,
                CC = model.CC,
                MoTa = model.MoTa,
                IsActive = model.IsActive,
                MaLoai = model.MaLoai,
                MaTH = model.MaTH,
                Slug = slug,
                ImageUrl = imageUrl
            };

            _context.SanPhams.Add(sp);
            await _context.SaveChangesAsync();

            // Thêm thông báo thành công
            TempData["SuccessMessage"] = "Thêm sản phẩm thành công!";
            return RedirectToAction(nameof(Index));
        }

        // ================================================================
        // EDIT (GET)
        // ================================================================
        public async Task<IActionResult> Edit(int id)
        {
            var sp = await _context.SanPhams.AsNoTracking().FirstOrDefaultAsync(x => x.MaSP == id);
            if (sp == null) return NotFound();

            var vm = new ProductEditViewModel
            {
                MaSP = sp.MaSP,
                TenSP = sp.TenSP,
                Gia = sp.Gia,
                SoLuong = sp.SoLuong,
                CC = sp.CC,
                MoTa = sp.MoTa,
                IsActive = sp.IsActive,
                MaLoai = sp.MaLoai,
                MaTH = sp.MaTH,
                ImageUrl = sp.ImageUrl,
                LoaiXeList = new SelectList(await _context.Loais.ToListAsync(), "MaLoai", "TenLoai", sp.MaLoai),
                HangXeList = new SelectList(await _context.ThuongHieus.ToListAsync(), "MaTH", "TenTH", sp.MaTH)
            };

            return View(vm);
        }

        // ================================================================
        // EDIT (POST)
        // ================================================================
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ProductEditViewModel model, IFormFile? NewImageFile)
        {
            if (id != model.MaSP)
                return BadRequest();

            var sp = await _context.SanPhams.FirstOrDefaultAsync(s => s.MaSP == id);
            if (sp == null)
                return NotFound();

            if (!ModelState.IsValid)
            {
                model.LoaiXeList = new SelectList(await _context.Loais.ToListAsync(), "MaLoai", "TenLoai", model.MaLoai);
                model.HangXeList = new SelectList(await _context.ThuongHieus.ToListAsync(), "MaTH", "TenTH", model.MaTH);
                return View(model);
            }

            if (NewImageFile != null && NewImageFile.Length > 0)
            {
                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(NewImageFile.FileName)}";
                var path = Path.Combine(_env.WebRootPath, "images", "products", fileName);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);

                using var fs = new FileStream(path, FileMode.Create);
                await NewImageFile.CopyToAsync(fs);

                sp.ImageUrl = $"/images/products/{fileName}";
            }

            sp.TenSP = model.TenSP;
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

                // Thêm thông báo thành công
                TempData["SuccessMessage"] = "Cập nhật sản phẩm thành công!";
                return RedirectToAction(nameof(Index));
            }
            catch (DbUpdateConcurrencyException)
            {
                ModelState.AddModelError(string.Empty, "Dữ liệu vừa bị người khác chỉnh sửa. Vui lòng thử lại.");
                model.LoaiXeList = new SelectList(await _context.Loais.ToListAsync(), "MaLoai", "TenLoai", model.MaLoai);
                model.HangXeList = new SelectList(await _context.ThuongHieus.ToListAsync(), "MaTH", "TenTH", model.MaTH);
                return View(model);
            }
        }

        // ================================================================
        // DELETE
        // ================================================================
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var sp = await _context.SanPhams.FindAsync(id);
            if (sp == null) return NotFound();

            _context.SanPhams.Remove(sp);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Xóa sản phẩm thành công!";
            return RedirectToAction(nameof(Index));
        }

        // ================================================================
        // HELPER FUNCTIONS
        // ================================================================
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

            var decomp = s.Normalize(System.Text.NormalizationForm.FormD);
            var sb = new System.Text.StringBuilder(decomp.Length);
            foreach (var ch in decomp)
            {
                var cat = System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch);
                if (cat != System.Globalization.UnicodeCategory.NonSpacingMark)
                    sb.Append(ch);
            }

            s = sb.ToString().Normalize(System.Text.NormalizationForm.FormC);
            s = Regex.Replace(s, @"\s+", "-");
            s = Regex.Replace(s, @"[^a-z0-9\\-]", "");
            s = Regex.Replace(s, @"-+", "-").Trim('-');
            return s;
        }
    }
}