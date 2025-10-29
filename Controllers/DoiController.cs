using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.Web.CodeGenerators.Mvc.Templates.Blazor;
using NVCBManagement.Common;
using NVCBManagement.Models;
using NVCBManagement.Services;

namespace NVCBManagement.Controllers
{
    [Authorize(Roles = "Admin")]
    public class DoiController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IUrlMappingService _mapping;

        // Helper: chỉ nhận URL local
        private string? EnsureLocal(string? url)
       => !string.IsNullOrEmpty(url) && Url.IsLocalUrl(url) ? url : null;

        public DoiController(AppDbContext context, IUrlMappingService mapping)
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
            var dois = _context.Dois.ToList();
            return View(dois);
        }

        public async Task<IActionResult> Create(string? returnUrl = null)
        {
            var back = EnsureLocal(returnUrl) ?? Url.Action(nameof(Index), "Doi")!;
            ViewBag.ReturnUrl = await ToEncryptedAsync(back);
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Doi doi, string? returnUrl)
        {
            if (!ModelState.IsValid)
            {
                var backErr = EnsureLocal(returnUrl) ?? Url.Action(nameof(Index), "Doi")!;
                ViewBag.ReturnUrl = await ToEncryptedAsync(backErr);
                return View(doi);
            }
            _context.Dois.Add(doi);
            await _context.SaveChangesAsync();

            var lichsu = new LichuHSNVService(_context);
            lichsu.Ghilichsu("Tạo mới " + doi.TenDoi);

            // ưu tiên returnUrl (đã là /c/ hoặc sẽ map sang /c/)
            var back = EnsureLocal(returnUrl) ?? Url.Action(nameof(Index), "Doi")!;
            var target = await ToEncryptedAsync(back);
            return Redirect(target);
        }

        public async Task<IActionResult> Edit(int id, string? returnUrl = null)
        {
            var doi = await _context.Dois.FindAsync(id);
            if (doi == null) return NotFound();

            // mặc định sau khi lưu quay về Details của chính nó (hoặc Index nếu bạn muốn)
            var back = EnsureLocal(returnUrl) ?? Url.Action(nameof(Details), "Doi", new { id }) ?? Url.Action(nameof(Index), "Doi")!;
            ViewBag.ReturnUrl = await ToEncryptedAsync(back);

            return View(doi);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Doi doi, string? returnUrl)
        {
            if (!ModelState.IsValid)
            {
                var backErr = EnsureLocal(returnUrl) ?? Url.Action(nameof(Index), "Doi")!;
                ViewBag.ReturnUrl = await ToEncryptedAsync(backErr);
                return View(doi);
            }

            _context.Dois.Update(doi);
            await _context.SaveChangesAsync();

            var lichsu = new LichuHSNVService(_context);
            lichsu.Ghilichsu("Cập nhật " + doi.TenDoi);

            var back = EnsureLocal(returnUrl) ?? Url.Action(nameof(Details), "Doi", new { id = doi.IDDOI }) ?? Url.Action(nameof(Index), "Doi")!;
            var target = await ToEncryptedAsync(back);
            return Redirect(target);
        }

        // POST Delete: thực sự xoá
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id, string? returnUrl)
        {
            var doi = await _context.Dois.FindAsync(id);

            if (doi != null)
            {
                _context.Dois.Remove(doi);
                await _context.SaveChangesAsync();
            }

            var lichsu = new LichuHSNVService(_context);
            lichsu.Ghilichsu("Xóa " + (doi?.TenDoi ?? "Đội không xác định"));

            var back = Url.IsLocalUrl(returnUrl) ? returnUrl : Url.Action(nameof(Index), "Doi")!;

            return Redirect(back);
        }

        [HttpGet]
        public async Task<IActionResult> DonviItems()
        {
            var items = await _context.Donvis.AsNoTracking()
                .Where(x => x.IsActive)
                .OrderBy(x => x.TenDonVi)
                .Select(x => new { id = x.IDDONVI, text = x.TenDonVi })
                .ToListAsync();

            return Json(new { ok = true, items });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DonviAdd(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return Json(new { ok = false, message = "Tên đơn vị không được rỗng." });

            var exists = await _context.Donvis.AnyAsync(x => x.TenDonVi == name);
            if (exists) return Json(new { ok = false, message = "Đơn vị đã tồn tại." });

            var d = new Donvi { TenDonVi = name.Trim(), IsActive = true };
            _context.Donvis.Add(d);
            await _context.SaveChangesAsync();
            return Json(new { ok = true, id = d.IDDONVI, text = d.TenDonVi });
        }


    }
}
