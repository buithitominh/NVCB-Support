using System.Text.Json;
using Humanizer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using NVCBManagement.Common;
using NVCBManagement.Models;
using NVCBManagement.Services;

namespace NVCBManagement.Controllers
{
    [AllowAnonymous]
    public class HomeController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IUrlMappingService _mapping;

        // Helper: chỉ nhận URL local
        private string? EnsureLocal(string? url)
       => !string.IsNullOrEmpty(url) && Url.IsLocalUrl(url) ? url : null;

        public HomeController(AppDbContext context, IUrlMappingService mapping)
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

        [HttpGet]
        public async Task<IActionResult> Index(DateTime? from = null, DateTime? to = null)
        {
            var hsQuery = _context.HSNVs.AsNoTracking();
            var detailsQuery = _context.HSNVDetails.AsNoTracking();

            var vm = new DashboardVM
            {
                Box1 = await BuildBox1Async(hsQuery, detailsQuery),
                Box2 = await BuildBox2Async(hsQuery, detailsQuery)
            };

            // JSON cho Chart.js
            ViewBag.Chart1Labels = System.Text.Json.JsonSerializer.Serialize(vm.Chart1Labels);
            ViewBag.Chart1Data = System.Text.Json.JsonSerializer.Serialize(vm.Chart1Data);
            ViewBag.Chart2Labels = JsonConvert.SerializeObject(vm.Box2.LoaiList.Select(x => x.TenLoai));
            ViewBag.Chart2Actives = JsonConvert.SerializeObject(vm.Box2.LoaiList.Select(x => x.HienHanh));

            return View(vm);
        }

        // VÙNG 1: IDLOAIHS = 1
        private async Task<Box1VM> BuildBox1Async(IQueryable<HSNV> hsQuery, IQueryable<HSNVDetails> detailsQuery)
        {
            var hsLoai1 = hsQuery.Where(h => h.IDLOAIHS == 1);

            // hồ sơ hiện hành: có ít nhất 1 detail chưa kết thúc & chưa số lưu
            var activeSodk = detailsQuery
                .Where(d => d.IDTINHTRANG != 3)
                .Select(d => d.SODK)
                .Distinct();

            var tong = await hsLoai1.CountAsync();
            var hienHanh = await hsLoai1.CountAsync(h => activeSodk.Contains(h.SODK));

            // tổng hồ sơ loại 1 theo đội
            var doiCounts = await (
                from h in hsLoai1
                join d in _context.Dois.AsNoTracking() on h.IDDOI equals d.IDDOI
                group d by new { d.IDDOI, d.TenDoi } into g
                orderby g.Key.IDDOI
                select new DoiCountVM { IDDOI = g.Key.IDDOI, TenDoi = g.Key.TenDoi, Count = g.Count() }
            ).ToListAsync();

            return new Box1VM { TongSo = tong, HienHanh = hienHanh, DoiCounts = doiCounts };
        }

        // VÙNG 2: IDLOAIHS != 1
        private async Task<Box2VM> BuildBox2Async(IQueryable<HSNV> hsQuery, IQueryable<HSNVDetails> detailsQuery)
        {
            var hsOthers = hsQuery.Where(h => h.IDLOAIHS != 1);

            // danh mục các loại != 1 để fill đủ (kể cả 0)
            var otherTypes = await _context.LoaiHSs.AsNoTracking()
                .Where(l => l.IDLOAIHS != 1)
                .OrderBy(l => l.IDLOAIHS)
                .Select(l => new { l.IDLOAIHS, l.TENLOAI })
                .ToListAsync();

            var activeSodk = detailsQuery
                            .Where(d => d.IDTINHTRANG != 3)
                            .Select(d => d.SODK)
                            .Distinct();

            var perType = await (from h in hsOthers
                                group h by h.IDLOAIHS into g
                                select new
                                {
                                    IDLOAIHS = g.Key,
                                    TongSo = g.Count(),
                                    HienHanh = g.Count(x => activeSodk.Contains(x.SODK))
                                }
                            ).ToListAsync();

            // 1) Tạo map: key là int (coerce từ int?)
            var map = perType.ToDictionary(x => x.IDLOAIHS.GetValueOrDefault(-1));

            var loaiList = new List<LoaiQtyVM>();
            foreach (var t in otherTypes)
            {
                if (map.TryGetValue(t.IDLOAIHS, out var v))
                    loaiList.Add(new LoaiQtyVM { IDLOAIHS = t.IDLOAIHS, TenLoai = t.TENLOAI, TongSo = v.TongSo, HienHanh = v.HienHanh });
                else
                    loaiList.Add(new LoaiQtyVM { IDLOAIHS = t.IDLOAIHS, TenLoai = t.TENLOAI, TongSo = 0, HienHanh = 0 });
            }

            // bảng chéo Đội x Loại
            var doiList = await _context.Dois.AsNoTracking()
                .Where(d => d.IDDOI != 7 && d.IDDOI != 8)
                .OrderBy(d => d.IDDOI)
                .Select(d => new { d.IDDOI, d.TenDoi })
                .ToListAsync();

            // Tổng theo (Đội, Loại)
            var rawAll = await (
                from h in hsOthers
                group h by new { h.IDDOI, h.IDLOAIHS } into g
                select new { g.Key.IDDOI, g.Key.IDLOAIHS, Count = g.Count() }
            ).ToListAsync();

            // Hiện hành theo (Đội, Loại): chỉ tính các SODK có chi tiết IDTINHTRANG != 3
            var rawActive = await (
                from h in hsOthers
                where activeSodk.Contains(h.SODK)
                group h by new { h.IDDOI, h.IDLOAIHS } into g
                select new { g.Key.IDDOI, g.Key.IDLOAIHS, Count = g.Count() }
            ).ToListAsync();

            var byDoi = new List<DoiLoaiBreakdownVM>();
            foreach (var doi in doiList)
            {
                var row = new DoiLoaiBreakdownVM { IDDOI = doi.IDDOI, TenDoi = doi.TenDoi };
                foreach (var t in otherTypes)
                {
                    var cAll = rawAll.FirstOrDefault(x => x.IDDOI == doi.IDDOI && x.IDLOAIHS == t.IDLOAIHS)?.Count ?? 0;
                    var cActive = rawActive.FirstOrDefault(x => x.IDDOI == doi.IDDOI && x.IDLOAIHS == t.IDLOAIHS)?.Count ?? 0;

                    // Quan trọng: đưa cả TongSo & HienHanh vào để chart hiển thị đúng
                    row.LoaiCounts.Add(new LoaiQtyVM
                    {
                        IDLOAIHS = t.IDLOAIHS,
                        TenLoai = t.TENLOAI,
                        TongSo = cAll,
                        HienHanh = cActive
                    });
                }
                byDoi.Add(row);
            }

            return new Box2VM { LoaiList = loaiList, ByDoi = byDoi };
        }

        [HttpGet]
        public async Task<IActionResult> ThongKeHS(DateTime? from, DateTime? to, int? idDoi)
        {
            // Khoảng lọc [f..t] (inclusive)
            var f = (from ?? DateTime.Today).Date;
            var t = (to ?? DateTime.Today).Date;
            if (t < f) (f, t) = (t, f);

            var nextOfT = t.AddDays(1); // exclusive
            var prevCut = f.AddDays(-1); // mốc cuối ngày trước from

            // Danh mục loại HS
            var loais = await _context.LoaiHSs.AsNoTracking()
                .OrderBy(l => l.IDLOAIHS)
                .Select(l => new { l.IDLOAIHS, l.TENLOAI })
                .ToListAsync();

            IQueryable<HSNV> BaseHS() => _context.HSNVs.AsNoTracking().Where(h => !idDoi.HasValue || h.IDDOI == idDoi.Value);

            // ACTIVE(h, D): hồ sơ h có ÍT NHẤT MỘT tập đang còn hiệu lực tại mốc D
            //   ⇔ tồn tại detail d: d.SODK == h.SODK && d.NGAYLAP <= D && (d.NGAYKETTHUC == null || d.NGAYKETTHUC > D)

            // Hiện có (tồn đầu kỳ) = số HSNV ACTIVE tại prevCut
            var hienCo = await BaseHS()
                .Where(h => _context.HSNVDetails.Any(d =>
                            d.SODK == h.SODK &&
                            d.NGAYLAP <= prevCut &&
                            (d.NGAYKETTHUC == null || d.NGAYKETTHUC > prevCut)))
                .GroupBy(h => h.IDLOAIHS)
                .Select(g => new { IdLoai = g.Key, Count = g.Count() })
                .ToListAsync();

            // Mở mới: HSNV được lập trong [f..t]
            var moMoi = await BaseHS()
                .Where(h => h.NGAYLAP >= f && h.NGAYLAP < nextOfT)
                .GroupBy(h => h.IDLOAIHS)
                .Select(g => new { IdLoai = g.Key, Count = g.Count() })
                .ToListAsync();

            // Kết thúc: HSNV ACTIVE tại prevCut nhưng KHÔNG ACTIVE tại t (đã kết thúc trong kỳ)
            var ketThuc = await BaseHS()
                .Where(h =>
                    _context.HSNVDetails.Any(d =>
                        d.SODK == h.SODK &&
                        d.NGAYLAP <= prevCut &&
                        (d.NGAYKETTHUC == null || d.NGAYKETTHUC > prevCut))  // active trước kỳ
                    &&
                    !_context.HSNVDetails.Any(d =>
                        d.SODK == h.SODK &&
                        d.NGAYLAP <= t &&
                        (d.NGAYKETTHUC == null || d.NGAYKETTHUC > t)))       // không còn active cuối kỳ
                .GroupBy(h => h.IDLOAIHS)
                .Select(g => new { IdLoai = g.Key, Count = g.Count() })
                .ToListAsync();

            // Ghép số liệu & đảm bảo nhất quán theo HỒ SƠ
            var rows = loais.Select(l =>
            {
                int hc = hienCo.FirstOrDefault(x => x.IdLoai == l.IDLOAIHS)?.Count ?? 0;
                int mm = moMoi.FirstOrDefault(x => x.IdLoai == l.IDLOAIHS)?.Count ?? 0;
                int kt = ketThuc.FirstOrDefault(x => x.IdLoai == l.IDLOAIHS)?.Count ?? 0;
                int tg = mm - kt;            // Tăng/giảm theo yêu cầu
                int hh = hc + tg;            // Hiện hành = Hiện có + (Mở mới − Kết thúc)

                return new ThongKeLoaiRowVM
                {
                    IdLoai = l.IDLOAIHS,
                    TenLoai = l.TENLOAI,
                    HienCo = hc,
                    MoMoi = mm,
                    KetThuc = kt,
                    TangGiam = tg,
                    HienHanh = hh
                };
            }).ToList();

            var vm = new ThongKeLoaiVM
            {
                MonthStart = f,     // tái sử dụng thuộc tính sẵn có
                MonthEnd = t,
                PrevMonthEnd = prevCut,
                Rows = rows
            };

            // Gửi lại filter & danh mục đội cho View
            ViewBag.DoiSelected = idDoi;
            ViewBag.DoiList = await _context.Dois.AsNoTracking()
                .OrderBy(x => x.TenDoi)
                .Select(x => new { x.IDDOI, x.TenDoi })
                .ToListAsync();

            return View(vm);
        }

        //[Route("Home/Error")]
        public IActionResult Error(int? code = null)
        {
            ViewBag.StatusCode = code ?? 500;
            return View();
        }

        // TCCB
        // GET: /Home/Summary
        [HttpGet]
        public async Task<IActionResult> Summary(
            string? q,
            [FromQuery(Name = "doi")] int? DoiId,
            [FromQuery(Name = "chucvu")] int? ChucVuId,
            int? DaoTaoKTNVId,
            string? NghiepvuCA,
            int? QuyHoachId,
            int? KetLuanChinhTriId,
            string? ChuyenNganh,
            int page = 1)
        {
            const int PAGE_SIZE = 15;
            if (page < 1) page = 1;

            // Base: CBCS + navigation để sắp xếp theo Đội/Chức vụ
            var qbase = _context.CBCSs.AsNoTracking();

            // --- Lọc cơ bản (giống TochuCB.Index) ---
            if (!string.IsNullOrWhiteSpace(q))
            {
                var n = q.Trim();
                qbase = qbase.Where(c => c.Hoten.Contains(n));
            }
            if (DoiId.HasValue)
                qbase = qbase.Where(c => c.IDDOI == DoiId.Value);
            if (ChucVuId.HasValue)
                qbase = qbase.Where(c => c.IDCHUCVU == ChucVuId.Value);

            // --- Lọc nâng cao theo PersonCore ---
            if (DaoTaoKTNVId.HasValue)
                qbase = qbase.Where(c => _context.PersonCores.Any(pc => pc.IDCBCS == c.IDCBCS && pc.KtnvId == DaoTaoKTNVId.Value));

            if (!string.IsNullOrWhiteSpace(NghiepvuCA))
            {
                var cm = NghiepvuCA.Trim();
                // PersonCore.ChuyenMon (text) được dùng trong Summary VM bên TochuCB :contentReference[oaicite:2]{index=2}
                qbase = qbase.Where(c => _context.PersonCores.Any(pc => pc.IDCBCS == c.IDCBCS && pc.NghiepVuCA != null && pc.NghiepVuCA.Contains(cm)));
            }

            if (QuyHoachId.HasValue)
                qbase = qbase.Where(c => _context.PersonCores.Any(pc => pc.IDCBCS == c.IDCBCS && pc.QuyHoachId == QuyHoachId.Value));

            if (KetLuanChinhTriId.HasValue)
                qbase = qbase.Where(c => _context.PersonCores.Any(pc => pc.IDCBCS == c.IDCBCS && pc.KetLuanChinhTriId == KetLuanChinhTriId.Value));

            // --- Lọc theo PersonTraining.ChuyenNganh ---
            if (!string.IsNullOrWhiteSpace(ChuyenNganh))
            {
                var cn = ChuyenNganh.Trim();
                // TrainingRowVM.ChuyenNganh được map từ PersonTraining.ChuyenNganh trong Summary :contentReference[oaicite:3]{index=3}
                qbase = qbase.Where(c => _context.PersonTrainings.Any(t => t.IDCBCS == c.IDCBCS && t.ChuyenNganh != null && t.ChuyenNganh.Contains(cn)));
            }

            // --- Project ra item VM ---
            var proj = qbase
                .Include(c => c.DOI)
                .Include(c => c.CHUCVU)
                .Select(c => new HomeSummaryItemVM
            {
                IDCBCS = c.IDCBCS,
                Hoten = c.Hoten,
                IDDOI = c.IDDOI,
                IDCHUCVU = c.IDCHUCVU,
                TenDoi = c.DOI != null ? c.DOI.TenDoi : null,
                TenChucVu = c.CHUCVU != null ? c.CHUCVU.TENCHUCVU : null
            });

            // --- Đếm + phân trang ---
            var total = await proj.CountAsync();
            var items = await proj
                .OrderBy(x => x.IDDOI)         // sắp xếp theo Đội
                .ThenBy(x => x.IDCHUCVU)       // rồi theo Chức vụ
                .Skip((page - 1) * PAGE_SIZE)
                .Take(PAGE_SIZE)
                .ToListAsync();

            // --- Mã hoá link mở ResumeModal (tái dùng modal _ResumeModal.cshtml của TochuCB) ---
            // Route gốc sẽ là /TochuCB/ResumeModal?id={ID} (TochuCB đã có action này) :contentReference[oaicite:4]{index=4}
            foreach (var it in items)
            {
                var real = $"/TochuCB/ResumeModal?id={it.IDCBCS}";
                it.Code = await _mapping.CreateOrGetCodeAsync(real, null, User?.Identity?.Name);
            }

            // --- Build VM trả về View ---
            var vm = new HomeSummaryFilterVM
            {
                q = q,
                DoiId = DoiId,
                ChucVuId = ChucVuId,
                DaoTaoKTNVId = DaoTaoKTNVId,
                NghiepVuCA = NghiepvuCA,
                QuyHoachId = QuyHoachId,
                KetLuanChinhTriId = KetLuanChinhTriId,
                ChuyenNganh = ChuyenNganh,
                Page = page,
                PageSize = PAGE_SIZE,
                Total = total,
                Items = items,
                DoiList = await _context.Dois.AsNoTracking()
                            .OrderBy(d => d.IDDOI)
                            .Select(d => new SelectListItem 
                            { 
                                Value = d.IDDOI.ToString(), 
                                Text = d.TenDoi, 
                                Selected = DoiId == d.IDDOI 
                            })
                            .ToListAsync(),
                ChucVuList = await _context.Chucvus.AsNoTracking()
                                .Where(cv => !DoiId.HasValue
                                || _context.CBCSs.Any(cb => cb.IDDOI == DoiId.Value && cb.IDCHUCVU == cv.IDCHUCVU))
                            .OrderBy(cv => cv.IDCHUCVU)
                            .Select(cv => new SelectListItem 
                            { 
                                Value = cv.IDCHUCVU.ToString(), 
                                Text = cv.TENCHUCVU, 
                                Selected = ChucVuId == cv.IDCHUCVU 
                            })
                            .ToListAsync()
            };

            vm.DaoTaoKTNVList = await LoadRefItemsAsync(RefCats.KTNV, DaoTaoKTNVId);
            vm.QuyHoachList = await LoadRefItemsAsync(RefCats.QUYHOACH, QuyHoachId);
            vm.KetLuanChinhTriList = await LoadRefItemsAsync(RefCats.KETLUAN_CT, KetLuanChinhTriId);

            return View(vm);
        }
        
        private async Task<List<SelectListItem>> LoadRefItemsAsync(string categoryCode, int? selectedId = null)
        {
            // Join với RefCategory để đảm bảo CategoryCode hợp lệ (và có thể lấy tên nhóm nếu cần)
            var query =
                from ri in _context.RefItems.AsNoTracking()
                join rc in _context.RefCategories.AsNoTracking()
                     on ri.CategoryCode equals rc.CategoryCode
                where ri.CategoryCode == categoryCode && ri.IsActive
                orderby ri.Name
                select new { ri.RefItemId, ri.Name };

            var data = await query.ToListAsync();

            return data.Select(x => new SelectListItem
            {
                Value = x.RefItemId.ToString(),
                Text = x.Name,
                Selected = selectedId.HasValue && x.RefItemId == selectedId.Value
            }).ToList();
        }
    }
}
