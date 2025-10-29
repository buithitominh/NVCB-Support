using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NVCBManagement.Common;
using NVCBManagement.Models;
using NVCBManagement.Services;
using X.PagedList.EF;

namespace NVCBManagement.Controllers
{
    [Authorize(Roles = "Admin,User")]
    public class CBCSController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IUrlMappingService _mapping;

        // Helper: chỉ nhận URL local
        private string? EnsureLocal(string? url)
       => !string.IsNullOrEmpty(url) && Url.IsLocalUrl(url) ? url : null;

        public CBCSController(AppDbContext context, IUrlMappingService mapping)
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

        public async Task<IActionResult> Index(int? doiId, int? chucVuId, string? search, int page = 1, int pageSize = 15)
        {
            var q = _context.CBCSs
                .AsNoTracking()
                .Include(c => c.DOI)
                .Include(c => c.CHUCVU)
                .AsQueryable();

            if (doiId.HasValue) q = q.Where(c => c.IDDOI == doiId.Value);
            if (chucVuId.HasValue) q = q.Where(c => c.IDCHUCVU == chucVuId.Value);
            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim();
                q = q.Where(c => c.Hoten.Contains(s));
            }

            q = q.OrderBy(c => c.IDDOI).ThenBy(c => c.IDCHUCVU).ThenBy(c => c.Hoten);

            var vm = new CBCSIndexVM
            {
                Items = await q.ToPagedListAsync(page, pageSize),
                DoiId = doiId,
                ChucVuId = chucVuId,
                Search = search,
                Page = page,
                PageSize = pageSize,
                Dois = await _context.Dois
                    .AsNoTracking()
                    .OrderBy(d => d.TenDoi)
                    .Select(d => new SelectListItem { Value = d.IDDOI.ToString(), Text = d.TenDoi })
                    .ToListAsync(),
                ChucVus = await _context.Chucvus
                    .AsNoTracking()
                    .OrderBy(cv => cv.TENCHUCVU)
                    .Select(cv => new SelectListItem { Value = cv.IDCHUCVU.ToString(), Text = cv.TENCHUCVU })
                    .ToListAsync()
            };

            FillDropdowns().Wait();

            return View(vm);
        }

        [HttpGet]
        public async Task<IActionResult> CreateModal()
        {
            var vm = new CBCSFormVM();
            await FillDropdowns();
            return PartialView("CBCSModals", vm);
        }

        [HttpGet]
        public async Task<IActionResult> EditModal(int id)
        {
            var c = await _context.CBCSs.AsNoTracking().SingleOrDefaultAsync(x => x.IDCBCS == id);
            if (c == null) return NotFound();

            var vm = new CBCSFormVM
            {
                IDCBCS = c.IDCBCS,
                Hoten = c.Hoten,
                IDDOI = c.IDDOI,
                IDCHUCVU = c.IDCHUCVU
            };

            await FillDropdowns();
            return PartialView("CBCSModals", vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(CBCSFormVM vm)
        {
            var nameTaken = await _context.CBCSs
                .AnyAsync(x => x.Hoten.ToLower() == vm.Hoten.ToLower() && x.IDCBCS != vm.IDCBCS);

            if (nameTaken)
            {
                ModelState.AddModelError(nameof(vm.Hoten), "Tên đã tồn tại (*).");
            }

            if (!ModelState.IsValid)
            {
                await FillDropdowns();
                var html = await this.RenderViewAsync("CBCSModals", vm, partial: true);
                return Json(new { ok = false, html });
            }

            CBCS? entity = null;

            if (vm.IDCBCS == 0)
            {
                entity = new CBCS
                {
                    Hoten = vm.Hoten.Trim(),
                    IDDOI = vm.IDDOI,
                    IDCHUCVU = vm.IDCHUCVU
                };
                _context.CBCSs.Add(entity);

                // Ghi log
                var lichsu = new LichuHSNVService(_context);
                lichsu.Ghilichsu($"{vm.Hoten} được thêm mới.");
            }
            else
            {
                entity = await _context.CBCSs.SingleOrDefaultAsync(x => x.IDCBCS == vm.IDCBCS);
                if (entity == null) return NotFound();

                entity.Hoten = vm.Hoten.Trim();
                entity.IDDOI = vm.IDDOI;
                entity.IDCHUCVU = vm.IDCHUCVU;

                // Ghi log
                var lichsu = new LichuHSNVService(_context);
                lichsu.Ghilichsu($"{vm.Hoten} được sửa thông tin.");
            }

            await _context.SaveChangesAsync();
            var id = entity?.IDCBCS ?? 0;
            var redirect = Url.Action("Summary", "TochuCB", new { id });
            return Json(new { ok = true, id , redirect });
        }

        [HttpGet]
        public async Task<IActionResult> IsNameTaken(string hoten, int? id)
        {
            if (string.IsNullOrWhiteSpace(hoten)) return Json(false);
            var lower = hoten.Trim().ToLower();
            var exists = await _context.CBCSs.AnyAsync(x => x.Hoten.ToLower() == lower && x.IDCBCS != (id ?? 0));
            return Json(exists);
        }

        private async Task FillDropdowns()
        {
            ViewBag.DoiList = await _context.Dois
                .AsNoTracking()
                .OrderBy(x => x.TenDoi)
                .Select(x => new SelectListItem { Value = x.IDDOI.ToString(), Text = x.TenDoi })
                .ToListAsync();

            // Đổi "TENCHUCVU" theo đúng tên field thực tế của bạn (TenChucVu, TENCV, …)
            ViewBag.ChucVuList = await _context.Chucvus
                .AsNoTracking()
                .OrderBy(x => x.TENCHUCVU)
                .Select(x => new SelectListItem { Value = x.IDCHUCVU.ToString(), Text = x.TENCHUCVU })
                .ToListAsync();
        }

        [HttpGet]
        public async Task<IActionResult> CBCSByDoi(int iddoi)
        {
            var items = await _context.CBCSs
                .AsNoTracking()
                .Where(x => x.IDDOI == iddoi)
                .OrderBy(x => x.Hoten)
                .Select(x => new { id = x.IDCBCS, text = x.Hoten })
                .ToListAsync();

            return Json(new { ok = true, items });
        }
    }
}
