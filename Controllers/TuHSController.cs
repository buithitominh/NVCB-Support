using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NVCBManagement.Common;
using NVCBManagement.Models;
using NVCBManagement.Services;

namespace NVCBManagement.Controllers
{
    [Authorize(Roles = "Admin")]
    public class TuHSController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IUrlMappingService _mapping;

        // Helper: chỉ nhận URL local
        private string? EnsureLocal(string? url)
       => !string.IsNullOrEmpty(url) && Url.IsLocalUrl(url) ? url : null;

        public TuHSController(AppDbContext context, IUrlMappingService mapping)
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
            var tuhs = _context.TuHS.ToList();
            return View();
        }

        public async Task<IActionResult> Create(string? returnUrl = null)
        {
            var back = EnsureLocal(returnUrl) ?? Url.Action(nameof(Index), "TuHS")!;
            ViewBag.ReturnUrl = await ToEncryptedAsync(back);

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(TuHS tuhs, string? returnUrl)
        {
            if (!ModelState.IsValid)
            {
                var backErr = EnsureLocal(returnUrl) ?? Url.Action(nameof(Index), "TuHS")!;
                ViewBag.ReturnUrl = await ToEncryptedAsync(backErr);
                return View(tuhs);
            }
            _context.TuHS.Add(tuhs);
            await _context.SaveChangesAsync();
            var lichsu = new LichuHSNVService(_context);
            lichsu.Ghilichsu($"Tạo mới Tủ hồ sơ {tuhs.IDTUHOSO}");
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id, string? returnUrl = null)
        {
            var tuhs = await _context.TuHS.FindAsync(id);
            if (tuhs == null)
            {
                return NotFound();
            }
            var back = EnsureLocal(returnUrl) ?? Url.Action(nameof(Index), "TuHS")!;
            ViewBag.ReturnUrl = await ToEncryptedAsync(back);
            return View(tuhs);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(TuHS tuhs, string? returnUrl)
        {
            if (!ModelState.IsValid)
            {
                var backErr = EnsureLocal(returnUrl) ?? Url.Action(nameof(Index), "TuHS")!;
                ViewBag.ReturnUrl = await ToEncryptedAsync(backErr);
                return View(tuhs);
            }
            
            _context.TuHS.Update(tuhs);
            await _context.SaveChangesAsync();
            
            var lichsu = new LichuHSNVService(_context);
            lichsu.Ghilichsu($"Cập nhật Tủ hồ sơ {tuhs.IDTUHOSO}");
            
            return RedirectToAction(nameof(Index));
        }

        // POST Delete: thực sự xoá
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, string? returnUrl)
        {
            var tuhs = await _context.TuHS.FindAsync(id);
            
            if (tuhs == null)
            {
                return NotFound();
            }
            
            _context.TuHS.Remove(tuhs);
            await _context.SaveChangesAsync();
            
            var lichsu = new LichuHSNVService(_context);
            lichsu.Ghilichsu($"Xoá Tủ hồ sơ {tuhs.IDTUHOSO}");
            
            var back = EnsureLocal(returnUrl) ?? Url.Action(nameof(Index), "TuHS")!;
            var target = await ToEncryptedAsync(back);
           
            return Redirect(target);
        }


    }
}
