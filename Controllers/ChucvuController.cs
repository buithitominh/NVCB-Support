using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NVCBManagement.Common;
using NVCBManagement.Models;
using NVCBManagement.Services;

namespace NVCBManagement.Controllers
{
    [Authorize(Policy = "AdminOnly")]
    public class ChucvuController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IUrlMappingService _mapping;

        // Helper: chỉ nhận URL local
        private string? EnsureLocal(string? url)
       => !string.IsNullOrEmpty(url) && Url.IsLocalUrl(url) ? url : null;

        public ChucvuController(AppDbContext context, IUrlMappingService mapping)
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
            var chucvus = _context.Chucvus.ToList();
            return View(chucvus);
        }

        public async Task<IActionResult> Create(string? returnUrl = null)
        {
            var back = EnsureLocal(returnUrl) ?? Url.Action(nameof(Index), "Chucvu")!;
            ViewBag.ReturnUrl = await ToEncryptedAsync(back);
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ChucVu chucvu, string? returnUrl)
        {
            if (!ModelState.IsValid)
            {
                var backErr = EnsureLocal(returnUrl) ?? Url.Action(nameof(Index), "Chucvu")!;
                ViewBag.ReturnUrl = await ToEncryptedAsync(backErr);
                return View(chucvu);
            }
            // Thêm chức vụ vào cơ sở dữ liệu
            _context.Chucvus.Add(chucvu);
            await _context.SaveChangesAsync();

            // Ghi log
            var lichsu = new LichuHSNVService(_context);
            lichsu.Ghilichsu("Thêm chức vụ " + chucvu.TENCHUCVU);

            // ưu tiên returnUrl (đã là /c/ hoặc sẽ map sang /c/)
            var back = EnsureLocal(returnUrl) ?? Url.Action(nameof(Index), "Doi")!;
            var target = await ToEncryptedAsync(back);
            return Redirect(target);
        }

        public async Task<IActionResult> Edit(int id, string? returnUrl = null)
        {
            var chucvu = await _context.Chucvus.FindAsync(id);
            if (chucvu == null) 
                return NotFound();

            var back = EnsureLocal(returnUrl) ?? Url.Action(nameof(Index), "Chucvu")!;
            
            ViewBag.ReturnUrl = await ToEncryptedAsync(back);

            return View(chucvu);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(ChucVu chucvu, string? returnUrl)
        {
            if (!ModelState.IsValid)
            {
                var backErr = EnsureLocal(returnUrl) ?? Url.Action(nameof(Index), "Chucvu")!;
                ViewBag.ReturnUrl = await ToEncryptedAsync(backErr);
                return View(chucvu);
            }
            // Kiểm tra xem chức vụ có tồn tại không
            var existingChucvu = await _context.Chucvus.FindAsync(chucvu.IDCHUCVU);

            if (existingChucvu == null)
            {
                ModelState.AddModelError("", "Chức vụ không tồn tại.");
                var backErr = EnsureLocal(returnUrl) ?? Url.Action(nameof(Index), "Chucvu")!;
                ViewBag.ReturnUrl = await ToEncryptedAsync(backErr);
                return View(chucvu);
            }
            // Cập nhật thông tin chức vụ
            existingChucvu.TENCHUCVU = chucvu.TENCHUCVU;

            // Cập nhật chức vụ trong cơ sở dữ liệu
            //_context.Chucvus.Update(chucvu);
            await _context.SaveChangesAsync();

            // Ghi log
            var lichsu = new LichuHSNVService(_context);
            lichsu.Ghilichsu("Cập nhật chức vụ " + chucvu.TENCHUCVU);

            // ưu tiên returnUrl (đã là /c/ hoặc sẽ map sang /c/)
            var back = EnsureLocal(returnUrl) ?? Url.Action(nameof(Index), "Chucvu")!;
            var target = await ToEncryptedAsync(back);
            return Redirect(target);

        }

        // POST Delete: thực sự xoá
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, string? returnUrl)
        {
            var chucvu = await _context.Chucvus.FindAsync(id);

            if (chucvu != null)
            {
                _context.Chucvus.Remove(chucvu);
                await _context.SaveChangesAsync();
            }

            // Ghi log
            var lichsu = new LichuHSNVService(_context);
            lichsu.Ghilichsu("Xóa chức vụ " + (chucvu?.TENCHUCVU ?? "Chức vụ không xác định"));

            // ưu tiên returnUrl (đã là /c/ hoặc sẽ map sang /c/)
            var back = EnsureLocal(returnUrl) ?? Url.Action(nameof(Index), "Chucvu")!;
            var target = await ToEncryptedAsync(back);

            return Redirect(target);
        }

    }
}       
