using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NVCBManagement.Common;
using NVCBManagement.Models;
using NVCBManagement.Services;

namespace NVCBManagement.Controllers
{
    [Authorize(Roles = "Admin")]
    public class LoaiHSController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IUrlMappingService _mapping;

        // Helper: chỉ nhận URL local
        private string? EnsureLocal(string? url)
       => !string.IsNullOrEmpty(url) && Url.IsLocalUrl(url) ? url : null;

        public LoaiHSController(AppDbContext context, IUrlMappingService mapping)
        {
            _context = context;
            _mapping = mapping;
        }
        // Helper: nếu chưa phải /c/{code} thì map sang /c/{code}
        private async Task<string> ToEncryptedAsync(string targetLocalPath)
        {
            if (targetLocalPath.StartsWith("/c/", StringComparison.OrdinalIgnoreCase))
                return targetLocalPath;

            var code = await _mapping.CreateOrGetCodeAsync(targetLocalPath);
            return $"/c/{code}";
        }

        public IActionResult Index()
        {
            var loais = _context.LoaiHSs.ToList();
            return View(loais);
        }

        public async Task<IActionResult> Create(string? returnUrl = null)
        {
            var back = EnsureLocal(returnUrl) ?? Url.Action(nameof(Index), "LoaiHS")!;
            ViewBag.ReturnUrl = await ToEncryptedAsync(back);
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(LoaiHS loaiHS, string? returnUrl)
        {
            if (!ModelState.IsValid)
            {
                var backErr = EnsureLocal(returnUrl) ?? Url.Action(nameof(Index), "LoaiHS")!;
                ViewBag.ReturnUrl = await ToEncryptedAsync(backErr);
                return View(loaiHS);
            }

            _context.LoaiHSs.Add(loaiHS);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id, string? returnUrl = null)
        {
            var loaiHS = await _context.LoaiHSs.FindAsync(id);

            if (loaiHS == null)
            {
                return NotFound();
            }
            var back = EnsureLocal(returnUrl) ?? Url.Action(nameof(Index), "LoaiHS")!;
            ViewBag.ReturnUrl = await ToEncryptedAsync(back);

            var lichsu = new LichuHSNVService(_context);
            lichsu.Ghilichsu("Thêm loại hồ sơ " + loaiHS.TENLOAI);

            return View(loaiHS);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, LoaiHS loaiHS, string? returnUrl)
        {
            if (id != loaiHS.IDLOAIHS)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                var backErr = EnsureLocal(returnUrl) ?? Url.Action(nameof(Index), "LoaiHS")!;
                ViewBag.ReturnUrl = await ToEncryptedAsync(backErr);
                return View(loaiHS);
            }

            _context.LoaiHSs.Update(loaiHS);
            await _context.SaveChangesAsync();

            var lichsu = new LichuHSNVService(_context);
            lichsu.Ghilichsu("Cập nhật loại hồ sơ " + loaiHS.TENLOAI);

            return RedirectToAction(nameof(Index));
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, string? returnUrl = null)
        {
            var loaiHS = await _context.LoaiHSs.FindAsync(id);
            if (loaiHS == null)
            {
                return NotFound();
            }

            var back = EnsureLocal(returnUrl) ?? Url.Action(nameof(Index), "LoaiHS")!;
            ViewBag.ReturnUrl = await ToEncryptedAsync(back);

            var lichsu = new LichuHSNVService(_context);
            lichsu.Ghilichsu("Xoá loại hồ sơ " + loaiHS.TENLOAI);

            return View(loaiHS);
        }


    }
}
