using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NVCBManagement.Common;
using NVCBManagement.Models;
using NVCBManagement.Services;

namespace NVCBManagement.Controllers
{
    [Authorize(Roles = "Admin")]
    public class TinhtranghosoController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IUrlMappingService _mapping;

        // Helper: chỉ nhận URL local
        private string? EnsureLocal(string? url)
       => !string.IsNullOrEmpty(url) && Url.IsLocalUrl(url) ? url : null;

        // Helper: nếu chưa phải /c/{code} thì map sang /c/{code}
        private async Task<string> ToEncryptedAsync(string targetLocalPath)
        {
            if (targetLocalPath.StartsWith("/c/", StringComparison.OrdinalIgnoreCase))
                return targetLocalPath;

            var code = await _mapping.CreateOrGetCodeAsync(targetLocalPath);
            return $"/c/{code}";
        }

        public TinhtranghosoController(AppDbContext context, IUrlMappingService mapping)
        {
            _context = context;
            _mapping = mapping;
        }

        public IActionResult Index()
        {
            var tinhtranghosos = _context.Tinhtranghosos.ToList();
            return View(tinhtranghosos);
        }

        public async Task<IActionResult> Create(string? returnUrl = null)
        {
            var back = EnsureLocal(returnUrl) ?? Url.Action(nameof(Index), "Tinhtranghoso")!;

            ViewBag.ReturnUrl = await ToEncryptedAsync(back);

            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Tinhtranghoso tinhtranghoso, string? returnUrl)
        {
            if (!ModelState.IsValid)
            {
                var backErr = EnsureLocal(returnUrl) ?? Url.Action(nameof(Index), "Tinhtranghoso")!;
                ViewBag.ReturnUrl = await ToEncryptedAsync(backErr);
                return View(tinhtranghoso);
            }

            _context.Tinhtranghosos.Add(tinhtranghoso);
            await _context.SaveChangesAsync();

            var lichsu = new LichuHSNVService(_context);
            lichsu.Ghilichsu($"Tạo mới tình trạng hồ sơ {tinhtranghoso.IDTINHTRANG}");

            // ưu tiên returnUrl (đã là /c/ hoặc sẽ map sang /c/)
            var back = EnsureLocal(returnUrl) ?? Url.Action(nameof(Index), "Tinhtranghoso")!;
            var target = await ToEncryptedAsync(back);
            return Redirect(target);
        }

        public async Task<IActionResult> Edit(int id, string? returnUrl = null)
        {
            var tinhtranghoso = await _context.Tinhtranghosos.FindAsync(id);

            if (tinhtranghoso == null)
            {
                return NotFound();
            }

            var back = EnsureLocal(returnUrl) ?? Url.Action(nameof(Index), "Tinhtranghoso")!;
            
            ViewBag.ReturnUrl = await ToEncryptedAsync(back);
            
            return View(tinhtranghoso);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Tinhtranghoso tinhtranghoso, string? returnUrl)
        {
            if (id != tinhtranghoso.IDTINHTRANG)
            {
                return NotFound();
            }
            if (!ModelState.IsValid)
            {
                var backErr = EnsureLocal(returnUrl) ?? Url.Action(nameof(Index), "Tinhtranghoso")!;
                ViewBag.ReturnUrl = await ToEncryptedAsync(backErr);
                return View(tinhtranghoso);
            }
            _context.Update(tinhtranghoso);
            await _context.SaveChangesAsync();
            var lichsu = new LichuHSNVService(_context);
            lichsu.Ghilichsu($"Cập nhật tình trạng hồ sơ {tinhtranghoso.IDTINHTRANG}");

            // ưu tiên returnUrl (đã là /c/ hoặc sẽ map sang /c/)
            var back = EnsureLocal(returnUrl) ?? Url.Action(nameof(Index), "Tinhtranghoso")!;
            var target = await ToEncryptedAsync(back);
            return Redirect(target);
        }

        // POST Delete: thực sự xoá
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, string? returnUrl)
        {
            var tinhtranghoso = await _context.Tinhtranghosos.FindAsync(id);

            if (tinhtranghoso == null)
            {
                return NotFound();
            }

            _context.Tinhtranghosos.Remove(tinhtranghoso);
            await _context.SaveChangesAsync();

            var lichsu = new LichuHSNVService(_context);
            lichsu.Ghilichsu($"Xoá tình trạng hồ sơ {tinhtranghoso.IDTINHTRANG}");

            // ưu tiên returnUrl (đã là /c/ hoặc sẽ map sang /c/)
            var back = EnsureLocal(returnUrl) ?? Url.Action(nameof(Index), "Tinhtranghoso")!;
            var target = await ToEncryptedAsync(back);
            return Redirect(target);
        }


    }
}
