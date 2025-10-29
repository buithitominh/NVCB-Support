using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NVCBManagement.Common;
using NVCBManagement.Models;
using NVCBManagement.Services;

namespace NVCBManagement.Controllers
{
    [Authorize]
    public class CanboController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IUrlMappingService _mapping;

        // Helper: chỉ nhận URL local
        private string? EnsureLocal(string? url)
       => !string.IsNullOrEmpty(url) && Url.IsLocalUrl(url) ? url : null;

        public CanboController(AppDbContext context, IUrlMappingService mapping)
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

        // Trang DataTables
        [HttpGet]
        public IActionResult Index() => View();

        // DataTables: dữ liệu HSNV (server-side)
        // Dùng GET để khỏi dính AntiForgery
        [HttpGet]
        public async Task<IActionResult> HSNVData()
        {
            // DataTables params
            var draw = Request.Query["draw"].ToString();
            var start = int.TryParse(Request.Query["start"], out var st) ? st : 0;
            var length = int.TryParse(Request.Query["length"], out var ln) ? ln : 10;
            var searchValue = Request.Query["search[value]"].ToString()?.Trim() ?? "";

            var baseQuery =
                        from h in _context.HSNVs.AsNoTracking()
                        join l in _context.LoaiHSs.AsNoTracking() on h.IDLOAIHS equals l.IDLOAIHS into lj
                        from l in lj.DefaultIfEmpty()
                        join c in _context.CBCSs.AsNoTracking() on h.IDCBCS equals c.IDCBCS into cj
                        from c in cj.DefaultIfEmpty()
                        join d in _context.Dois.AsNoTracking() on h.IDDOI equals d.IDDOI into dj
                        from d in dj.DefaultIfEmpty()
                        join dt in _context.HSNVDetails.AsNoTracking() on h.SODK equals dt.SODK into gdt
                        select new HSNVListRow
                        {
                            SODK = h.SODK,
                            NAMDK = h.NAMDK,
                            NGAYLAP = h.NGAYLAP,
                            Loai = l != null ? l.TENLOAI : "",
                            CBCS = c != null ? c.Hoten : "",
                            DOI = d != null ? d.TenDoi : "",
                            NOIDUNG = h.NOIDUNG,
                            TapCount = gdt.Count()
                        };

            var recordsTotal = await baseQuery.CountAsync();

            if (!string.IsNullOrWhiteSpace(searchValue))
            {
                baseQuery = baseQuery.Where(x =>
                    x.SODK.ToString().Contains(searchValue) ||
                    x.NAMDK.ToString().Contains(searchValue) ||
                    x.Loai.Contains(searchValue) ||
                    x.CBCS.Contains(searchValue) ||
                    x.DOI.Contains(searchValue) ||
                    (x.NOIDUNG ?? "").Contains(searchValue)
                );
            }

            // Sort (mặc định SODK desc)
            var orderCol = Request.Query["order[0][column]"].ToString();
            var orderDir = Request.Query["order[0][dir]"].ToString().ToLowerInvariant();
            var col = int.TryParse(orderCol, out var oc) ? oc : 1; // 1 = SODK (vì 0 là nút +)

            IOrderedQueryable<HSNVListRow> ordered = col switch
            {
                1 => (orderDir == "asc" ? baseQuery.OrderBy(x => x.SODK) : baseQuery.OrderByDescending(x => x.SODK)),
                2 => (orderDir == "asc" ? baseQuery.OrderBy(x => x.NAMDK) : baseQuery.OrderByDescending(x => x.NAMDK)),
                3 => (orderDir == "asc" ? baseQuery.OrderBy(x => x.NGAYLAP) : baseQuery.OrderByDescending(x => x.NGAYLAP)),
                4 => (orderDir == "asc" ? baseQuery.OrderBy(x => x.Loai) : baseQuery.OrderByDescending(x => x.Loai)),
                5 => (orderDir == "asc" ? baseQuery.OrderBy(x => x.CBCS) : baseQuery.OrderByDescending(x => x.CBCS)),
                6 => (orderDir == "asc" ? baseQuery.OrderBy(x => x.DOI) : baseQuery.OrderByDescending(x => x.DOI)),
                7 => (orderDir == "asc" ? baseQuery.OrderBy(x => x.TapCount) : baseQuery.OrderByDescending(x => x.TapCount)),
                _ => baseQuery.OrderByDescending(x => x.SODK)
            };

            var recordsFiltered = await ordered.CountAsync();

            // Lấy trang; KHÔNG format DateTime trong SQL (EF không dịch ToString(format))
            // gửi ISO string hoặc format ở client; nếu cần format ở server thì làm sau khi materialize.
            var page = await ordered.Skip(start).Take(length).ToListAsync();

            // shape json (format ngày sau khi đã materialize)
            var data = page.Select(x => new {
                sodk = x.SODK,
                namdk = x.NAMDK,
                ngaylap = x.NGAYLAP.ToString("dd/MM/yyyy"),
                loai = x.Loai,
                cbcs = x.CBCS,
                doi = x.DOI,
                tapCount = x.TapCount,
                noidung = x.NOIDUNG ?? "",
                actions = ""
            });

            return Json(new
            {
                draw,
                recordsTotal,
                recordsFiltered,
                data
            });
        }

        // Child rows: chi tiết theo SODK
        [HttpGet]
        public async Task<IActionResult> HSNVDetailsData(int sodk)
        {
            var list = await
                (from d in _context.HSNVDetails.AsNoTracking()
                 join c in _context.CBCSs.AsNoTracking() on d.IDCBCS equals c.IDCBCS into cj
                 from c in cj.DefaultIfEmpty()
                 join t in _context.Tinhtranghosos.AsNoTracking() on d.IDTINHTRANG equals t.IDTINHTRANG into tj
                 from t in tj.DefaultIfEmpty()
                 where d.SODK == sodk
                 orderby d.TAP
                 select new
                 {
                     tap = d.TAP,
                     noidung = d.NOIDUNG ?? "",
                     cbcs = c != null ? c.Hoten : "",
                     ngaylap = d.NGAYLAP.HasValue ? d.NGAYLAP.Value.ToString("dd/MM/yyyy") : "",
                     sokt = (d.SOLUU.HasValue && d.NAMLUU.HasValue) ? (d.SOLUU + "/" + d.NAMLUU) : "",
                     ngaykt = d.NGAYKETTHUC.HasValue ? d.NGAYKETTHUC.Value.ToString("dd/MM/yyyy") : "",
                     nopluu = d.NGAYNOPLUU.HasValue ? d.NGAYNOPLUU.Value.ToString("dd/MM/yyyy") : "",
                     tinhtrang = t != null ? t.TINHTRANG : ""
                 })
                .ToListAsync();

            return Json(new { ok = true, items = list });
        }


    }
}
