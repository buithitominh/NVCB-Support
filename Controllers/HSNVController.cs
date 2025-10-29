using Azure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.Web.CodeGenerators.Mvc.Templates.Blazor;
using NVCBManagement.Common;
using NVCBManagement.Models;
using NVCBManagement.Services;

namespace NVCBManagement.Controllers
{
    [Authorize(Roles = "Admin")]
    public class HSNVController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IUrlMappingService _mapping;
        private const int TU_LOAI_ID = 1; // Tu dang ky co IDLOAIHS = 1

        // Helper: chỉ nhận URL local
        private string? EnsureLocal(string? url)
       => !string.IsNullOrEmpty(url) && Url.IsLocalUrl(url) ? url : null;

        public HSNVController(AppDbContext context, IUrlMappingService mapping)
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

        public async Task<IActionResult> Index(string? q, int? doi, int? loai, int? tinhtrang, int page = 1, int pageSize = 10)
        {
            // Dùng để hiển thị Số ĐK tiếp theo khi “Tự đăng ký”
            ViewBag.NextSoDK = GetMaxSoDK();

            // Loại “Tự đăng ký” cố định theo ID = 1
            ViewBag.TuDangKyId = TU_LOAI_ID;

            page = page < 1 ? 1 : page;
            pageSize = pageSize is < 5 or > 100 ? 10 : pageSize;

            // Lọc theo ID trước, rồi Select sang VM (nhanh & chính xác)
            var baseQuery = _context.HSNVs
                .AsNoTracking()
                .Include(h => h.CBCS)
                .Include(h => h.DOI)
                .Include(h => h.LoaiHS)
                .AsQueryable();

            if (doi.HasValue)
            {
                baseQuery = baseQuery.Where(h => h.IDDOI == doi.Value);
            }

            if (loai.HasValue)
            {
                baseQuery = baseQuery.Where(h => h.IDLOAIHS == loai.Value);
            }

            if(tinhtrang.HasValue)
            {
                baseQuery = baseQuery.Where(h => h.Details.Any(d => d.IDTINHTRANG == tinhtrang.Value));
            }

            if (!string.IsNullOrWhiteSpace(q))
            {
                var keyword = q.Trim();
                baseQuery = baseQuery.Where(h =>
                    (h.NOIDUNG ?? "").Contains(keyword) ||
                    h.SODK.ToString().Contains(keyword) ||
                    h.NAMDK.ToString().Contains(keyword)
                    );
            }

            var query = baseQuery.Select(h => new HSNVIndexRowVM
            {
                SODK = h.SODK,
                NAMDK = h.NAMDK,
                TenLoai = h.LoaiHS != null ? h.LoaiHS.TENLOAI : "",
                NGAYLAP = h.NGAYLAP,
                CanBo = h.CBCS != null ? h.CBCS.Hoten : "",
                Doi = h.DOI != null ? h.DOI.TenDoi : "",
                NoiDung = h.NOIDUNG ?? "",
                SoTap = h.Details.Count()
            });

            if (doi.HasValue)
            {
                query = query.Where(x => x.Doi != null && x.Doi != "" &&
                _context.Dois.Where(d => d.IDDOI == doi).Select(d => d.TenDoi).Contains(x.Doi));
            }

            if (loai.HasValue)
            {
                query = query.Where(x => _context.LoaiHSs.Where(l => l.IDLOAIHS == loai).Select(l => l.TENLOAI).Contains(x.TenLoai));
            }

            if (tinhtrang.HasValue)
            {
                query = query.Where(x => x.SODK != 0 && _context.HSNVDetails
                    .Where(d => d.IDTINHTRANG == tinhtrang)
                    .Select(d => d.SODK)
                    .Contains(x.SODK));
            }

            var total = await query.CountAsync();

            var items = await query
                .OrderByDescending(x => x.SODK)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            // dropdowns
            var doiList = await _context.Dois.AsNoTracking()
                .OrderBy(d => d.TenDoi)
                .Select(d => new SelectListItem 
                { 
                    Value = d.IDDOI.ToString(), 
                    Text = d.TenDoi, 
                    Selected = (doi == d.IDDOI) 
                }).ToListAsync();

            var loaiList = await _context.LoaiHSs.AsNoTracking()
                .OrderBy(l => l.TENLOAI)
                .Select(l => new SelectListItem 
                { 
                    Value = l.IDLOAIHS.ToString(), 
                    Text = l.TENLOAI, 
                    Selected = (loai == l.IDLOAIHS) 
                }).ToListAsync();

            var tinhtrangList = await _context.Tinhtranghosos.AsNoTracking()
                .OrderBy(t => t.TINHTRANG)
                .Select(t => new SelectListItem 
                { 
                    Value = t.IDTINHTRANG.ToString(), 
                    Text = t.TINHTRANG, 
                    Selected = (tinhtrang == t.IDTINHTRANG) 
                }).ToListAsync();

            var vm = new HSNVIndexVM
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                Total = total,
                q = q,
                DoiId = doi,
                LoaiId = loai,
                DoiList = doiList,
                LoaiList = loaiList,
                TinhtrangList = tinhtrangList
            };

            LoadDropdowns();

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditHSNV(HSNV hs)
        {
            var h = await _context.HSNVs.FirstOrDefaultAsync(x => x.SODK == hs.SODK);
            
            if (h == null) 
                return Json(new { ok = false, message = "Không tìm thấy hồ sơ." });

            // cập nhật
            h.NGAYLAP = hs.NGAYLAP;
            h.IDCBCS = hs.IDCBCS;
            h.IDDOI = hs.IDDOI;
            h.NOIDUNG = hs.NOIDUNG;

            try
            {
                await _context.SaveChangesAsync();

                var lichsu = new LichuHSNVService(_context);
                lichsu.Ghilichsu("Sửa hồ sơ: " + hs.NOIDUNG);

                return Json(new { ok = true });
            }
            catch
            {
                return Json(new { ok = false, message = "Cập nhật không thành công." });
            }
        }

        public async Task<IActionResult> CreateHSNV(HSNV hs)
        {
            // "Tự đăng ký" = IDLOAIHS == 1
            bool tuDangKy = (hs.IDLOAIHS == TU_LOAI_ID);

            int sodk, namdk;

            if (tuDangKy)
            {
                sodk = GetMaxSoDK(); // chỉ tính trên IDLOAIHS == 1
                namdk = hs.NGAYLAP.Year;
            }
            else
            {
                if (hs.SODK <= 0 || hs.NAMDK <= 0)
                    return Json(new { ok = false, message = "Vui lòng nhập Số ĐK và Năm ĐK hợp lệ." });

                sodk = hs.SODK;
                namdk = hs.NAMDK;
            }

            // check trùng SODK
            // Kiểm tra trùng theo loại + năm
            bool duplicate = await _context.HSNVs.AnyAsync(x =>
                x.SODK == sodk && x.NAMDK == namdk && x.IDLOAIHS == hs.IDLOAIHS);

            if (duplicate)
                return Json(new { ok = false, message = "Số ĐK đã tồn tại trong cùng loại và năm." });

            var h = new HSNV
            {
                SODK = sodk,
                NAMDK = namdk,
                NGAYLAP = hs.NGAYLAP,
                IDCBCS = hs.IDCBCS,
                IDDOI = hs.IDDOI,
                IDLOAIHS = hs.IDLOAIHS,
                NOIDUNG = hs.NOIDUNG
            };

            try
            {
                _context.HSNVs.Add(h);
                await _context.SaveChangesAsync(); // trigger sẽ tự tạo Tập 1

                var lichsu = new LichuHSNVService(_context);
                lichsu.Ghilichsu("Thêm hồ sơ: " + hs.NOIDUNG);

                // Ensure Url.Action does not return null before passing to ToEncryptedAsync
                var detailsUrl = Url.Action("Details", "HSNV", new { id = sodk });
                if (detailsUrl == null)
                {
                    return Json(new { ok = false, message = "Không thể tạo URL chi tiết." });
                }

                return Json(new { ok = true, sodk = sodk, redirect = await ToEncryptedAsync(detailsUrl) });
            }
            catch (Exception ex)
            {
                return Json(new { ok = false, message = "Lưu không thành công.", detail = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> Details(int? id, string? returnUrl = null)
        {
            var back = EnsureLocal(returnUrl) ?? Url.Action(nameof(Index), "HSNV")!;

            ViewBag.ReturnUrl = await ToEncryptedAsync(back);

            if (id == null)
            {
                return NotFound();
            }

            var HSNVDetails = await _context.HSNVs
                .Include(x => x.CBCS)
                .Include(x => x.DOI)
                .Include(x => x.LoaiHS)
                .Include(x => x.Details)
                .Include(x => x.Details)
                    .ThenInclude(d => d.TinhtrangHS)
                .Include(x => x.Details)
                    .ThenInclude(d => d.CBCS)
                .AsNoTracking()
                .FirstOrDefaultAsync(h => h.SODK == id);

            LoadDropdowns();

            return View(HSNVDetails);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateDetail(HSNVDetails hsDetails)
        {
            var hsnv = await _context.HSNVs.AsNoTracking().FirstOrDefaultAsync(h => h.SODK == hsDetails.SODK);

            if (hsnv == null)
            {
                return Json(new { ok = false, message = "Hồ sơ không tồn tại." });
            }

            var nextTap = await _context.HSNVDetails
                                .Where(d => d.SODK == hsDetails.SODK && d.NAMDK == hsnv.NAMDK)
                                .Select(d => (int?)d.TAP).MaxAsync() ?? 0;
            var tap = nextTap + 1;

            LoadDropdowns();

            var detail = new HSNVDetails
            {
                SODK = hsnv.SODK,
                NAMDK = hsnv.NAMDK,       // luôn lấy NAMDK từ HSNV cho nhất quán
                TAP = tap,
                NGAYLAP = hsDetails.NGAYLAP,
                NGAYKETTHUC = hsDetails.NGAYKETTHUC,
                NGAYNOPLUU = hsDetails.NGAYNOPLUU,
                IDCBCS = hsDetails.IDCBCS,
                NOIDUNG = hsDetails.NOIDUNG,
                IDDOI = hsDetails.IDDOI,
                IDTINHTRANG = hsDetails.IDTINHTRANG
            };

            _context.HSNVDetails.Add(detail);
            try
            {
                await _context.SaveChangesAsync();
                
                var lichsu = new LichuHSNVService(_context);
                lichsu.Ghilichsu($"Thêm hồ sơ: {hsDetails.NOIDUNG} tập số {hsDetails.TAP}");

                return Json(new { ok = true });
            }
            catch (DbUpdateException)
            {
                // log ex
                return Json(new { ok = false, message = "Không lưu được chi tiết. Vui lòng thử lại." });
            }

        }

        [HttpGet]
        public async Task<IActionResult> EndDetailConfirm(int sodk, int namdk, int tap)
        {
            var d = await _context.HSNVDetails
                            .AsNoTracking()
                            .FirstOrDefaultAsync(x => x.SODK == sodk && x.NAMDK == namdk && x.TAP == tap);

            if (d == null) 
                return Json(new { ok = false, message = "Không tìm thấy tập." });

            // Lấy IDLOAIHS từ Detail; nếu null thì fallback từ HSNV
            var loai = await _context.HSNVDetails
                            .Where(x => x.SODK == sodk && x.NAMDK == namdk && x.TAP == tap)
                            .Select(x => (int?)x.HSNV.IDLOAIHS)  // <-- lấy IDLOAIHS từ HSNV parent
                            .FirstOrDefaultAsync();

            var isTu = (loai == 1);

            if (isTu)
            {
                var so = await GetMaxSoKT();
                return Json(new
                {
                    ok = true,
                    tuDangKy = true,
                    sodk,
                    namdk,
                    tap,
                    soKT = so,
                    ngayKetThuc = DateTime.Today.ToString("yyyy-MM-dd")
                });
            }
            else
            {
                return Json(new
                {
                    ok = true,
                    tuDangKy = false,
                    sodk,
                    namdk,
                    tap,
                    soKT = d.SOLUU,
                    ngayKetThuc = d.NGAYKETTHUC?.ToString("yyyy-MM-dd"),
                    ngayNopLuu = d.NGAYNOPLUU?.ToString("yyyy-MM-dd")
                });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EndDetail(int sodk, int namdk, int tap)
        {
            var d = await _context.HSNVDetails
                .Include(x => x.TinhtrangHS)
                .Include(x => x.HSNV)
                .FirstOrDefaultAsync(x => x.SODK == sodk && x.NAMDK == namdk && x.TAP == tap);

            if (d == null)
                return Json(new { ok = false, message = "Không tìm thấy tập hồ sơ." });
            
            if (d.NGAYKETTHUC != null) 
                return Json(new { ok = false, message = "Tập này đã kết thúc." });

            if (d.TinhtrangHS?.TINHTRANG != "Hồ sơ hiện hành")
                return Json(new { ok = false, message = "Chỉ được kết thúc khi ở trạng thái 'Hồ sơ hiện hành'." });

            var idChuaNopLuu = await GetTinhTrangIdAsync("Hồ sơ chưa nộp lưu");

            if (idChuaNopLuu == null)
                return Json(new { ok = false, message = "Thiếu trạng thái 'Hồ sơ chưa nộp lưu' trong bảng TINHTRANGHOSO." });

            // (tuỳ chọn) lấy số kết thúc
            var soKT = await GetMaxSoKT();

            d.SOLUU = soKT;               // nếu không dùng, bỏ dòng này
            d.NAMLUU = DateTime.Now.Year;  // nếu không dùng, bỏ dòng này
            d.NGAYKETTHUC = DateTime.Now;
            d.IDTINHTRANG = idChuaNopLuu;

            try
            {
                await _context.SaveChangesAsync();

                var lichsu = new LichuHSNVService(_context);
                lichsu.Ghilichsu($"Kết thúc hồ sơ: {d.NOIDUNG} tập số {d.TAP}");

                return Json(new { ok = true, soKT });
            }
            catch
            {
                return Json(new { ok = false, message = "Lưu không thành công." });
            }
        }

        [HttpGet]
        public async Task<IActionResult> NopLuuConfirm(int sodk, int namdk, int tap)
        {
            var d = await _context.HSNVDetails.AsNoTracking()
                .Include(x => x.TinhtrangHS)
                .FirstOrDefaultAsync(x => x.SODK == sodk && x.NAMDK == namdk && x.TAP == tap);

            if (d == null) 
                return Json(new { ok = false, message = "Không tìm thấy tập hồ sơ." });

            if (d.TinhtrangHS?.TINHTRANG != "Hồ sơ chưa nộp lưu")
                return Json(new { ok = false, message = "Chỉ nộp lưu khi ở trạng thái 'Hồ sơ chưa nộp lưu'." });

            return Json(new
            {
                ok = true,
                sodk,
                namdk,
                tap,
                ngayNopLuu = DateTime.Now.ToString("yyyy-MM-dd")
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> NopLuu(int sodk, int namdk, int tap, DateTime? ngayNopLuu)
        {
            var d = await _context.HSNVDetails
                .Include(x => x.TinhtrangHS)
                .FirstOrDefaultAsync(x => x.SODK == sodk && x.NAMDK == namdk && x.TAP == tap);

            if (d == null) 
                return Json(new { ok = false, message = "Không tìm thấy tập hồ sơ." });

            if (d.TinhtrangHS?.TINHTRANG != "Hồ sơ chưa nộp lưu")
                return Json(new { ok = false, message = "Chỉ nộp lưu khi ở trạng thái 'Hồ sơ chưa nộp lưu'." });

            var idNopLuu = await GetTinhTrangIdAsync("Hồ sơ nộp lưu");
            
            if (idNopLuu == null)
                return Json(new { ok = false, message = "Thiếu trạng thái 'Hồ sơ nộp lưu' trong bảng TINHTRANGHOSO." });

            d.IDTINHTRANG = idNopLuu;
            d.NGAYNOPLUU = ngayNopLuu ?? DateTime.Now; // lấy ngày user chọn, mặc định hôm nay

            try
            {
                await _context.SaveChangesAsync();

                var lichsu = new LichuHSNVService(_context);
                lichsu.Ghilichsu($"Nộp lưu hồ sơ: {d.NOIDUNG} tập số {d.TAP}");

                return Json(new { ok = true });
            }
            catch
            {
                return Json(new { ok = false, message = "Lưu không thành công." });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EndDetailManual(int sodk, int namdk, int tap, int soKT, DateTime ngayKetThuc, DateTime? ngayNopLuu)
        {
            var d = await _context.HSNVDetails
                .Include(x => x.TinhtrangHS)
                .Include(x => x.HSNV)
                .FirstOrDefaultAsync(x => x.SODK == sodk && x.NAMDK == namdk && x.TAP == tap);

            if (d == null) 
            { 
                return Json(new { ok = false, message = "Không tìm thấy tập." }); 
            }

            if (d.TinhtrangHS?.TINHTRANG != "Hồ sơ hiện hành")
            {
                return Json(new { ok = false, message = "Chỉ được kết thúc khi ở trạng thái 'Hồ sơ hiện hành'." });
            }

            if (d.HSNV?.IDLOAIHS == 1)
            {
                return Json(new { ok = false, message = "Loại hồ sơ 1 phải kết thúc tự động (không nhập tay SOLUU)." });
            }
            
            if (soKT <= 0)
            {
                return Json(new { ok = false, message = "Số kết thúc phải > 0." });
            }

            if (ngayKetThuc == default)
            {
                return Json(new { ok = false, message = "Ngày kết thúc không hợp lệ." });
            }

            if (d.NGAYLAP != null && ngayKetThuc < d.NGAYLAP)
            {
                return Json(new { ok = false, message = "Ngày kết thúc không thể trước ngày lập." });
            }

            d.SOLUU = soKT;
            d.NGAYKETTHUC = ngayKetThuc;
            d.NGAYNOPLUU = ngayNopLuu;
            d.NAMLUU = ngayKetThuc.Year;

            //cập nhật trạng thái:
            var idNopLuu = await _context.Tinhtranghosos
                                .Where(t => t.TINHTRANG == "Hồ sơ nộp lưu")
                                .Select(t => t.IDTINHTRANG).FirstOrDefaultAsync();

            var idChuaNop = await _context.Tinhtranghosos
                                .Where(t => t.TINHTRANG == "Hồ sơ chưa nộp lưu")
                                .Select(t => t.IDTINHTRANG).FirstOrDefaultAsync();

            d.IDTINHTRANG = ngayNopLuu.HasValue ? idNopLuu : idChuaNop;

            await _context.SaveChangesAsync();

            var lichsu = new LichuHSNVService(_context);
            lichsu.Ghilichsu($"Sửa thông tin hồ sơ: {d.NOIDUNG} tập số {d.TAP}");

            return Json(new { ok = true });
        }

        [HttpGet]
        public async Task<IActionResult> DetailForEdit(int sodk, int namdk, int tap)
        {
            var d = await _context.HSNVDetails
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.SODK == sodk && x.NAMDK == namdk && x.TAP == tap);

            if (d == null) return Json(new { ok = false, message = "Không tìm thấy tập hồ sơ." });

            return Json(new
            {
                ok = true,
                sodk = d.SODK,
                namdk = d.NAMDK,
                tap = d.TAP,
                idcbcs = d.IDCBCS,
                iddoi = d.IDDOI,
                noidung = d.NOIDUNG
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateDetail(HSNVDetails m)
        {
            var d = await _context.HSNVDetails
                .FirstOrDefaultAsync(x => x.SODK == m.SODK && x.NAMDK == m.NAMDK && x.TAP == m.TAP);

            if (d == null) return Json(new { ok = false, message = "Không tìm thấy tập hồ sơ để cập nhật." });

            // (nếu cần chặn theo trạng thái: kiểm tra d.IDTINHTRANG tại đây)

            d.IDCBCS = m.IDCBCS;
            d.IDDOI = m.IDDOI;
            d.NOIDUNG = m.NOIDUNG;

            await _context.SaveChangesAsync();

            var lichsu = new LichuHSNVService(_context);
            lichsu.Ghilichsu($"Sửa thông tin hồ sơ: {d.NOIDUNG} tập số {d.TAP}");

            return Json(new { ok = true });
        }

        private void LoadDropdowns()
        {
            ViewBag.DoiList = _context.Dois
                .AsNoTracking()
                .Select(x => new SelectListItem
                {
                    Value = x.IDDOI.ToString(),   // PHẢI đúng tên cột/thuộc tính
                    Text = x.TenDoi              // PHẢI đúng tên cột/thuộc tính
                })
                .ToList();

            ViewBag.CBCSList = _context.CBCSs
                .AsNoTracking()
                .Select(x => new SelectListItem
                {
                    Value = x.IDCBCS.ToString(), // PHẢI đúng tên cột/thuộc tính
                    Text = x.Hoten            // PHẢI đúng tên cột/thuộc tính
                });

            ViewBag.LoaiHSList = _context.LoaiHSs
                .AsNoTracking()
                .Select(x => new SelectListItem
                {
                    Value = x.IDLOAIHS.ToString(), // PHẢI đúng tên cột/thuộc tính
                    Text = x.TENLOAI            // PHẢI đúng tên cột/thuộc tính
                });

            ViewBag.TinhtrangList = _context.Tinhtranghosos
                .AsNoTracking()
                .Select(x => new SelectListItem
                {
                    Value = x.IDTINHTRANG.ToString(), // PHẢI đúng tên cột/thuộc tính
                    Text = x.TINHTRANG            // PHẢI đúng tên cột/thuộc tính
                });

            ViewBag.TuHSList = _context.TuHS
                .AsNoTracking()
                .Select(x => new SelectListItem
                {
                    Value = x.IDTUHOSO.ToString(), // PHẢI đúng tên cột/thuộc tính
                    Text = x.TENTUHS            // PHẢI đúng tên cột/thuộc tính
                });
        }

        private async Task<int?> GetTinhTrangIdAsync(string tenExact)
        {
            return await _context.Tinhtranghosos
                .Where(x => x.TINHTRANG == tenExact)
                .Select(x => (int?)x.IDTINHTRANG)
                .FirstOrDefaultAsync();
        }

        private int GetMaxSoDK()
        {
            // check if sdk is null or empty
            if (_context.HSNVs == null || !_context.HSNVs.Any())
            {
                return 1; // Nếu không có bản ghi nào, bắt đầu từ 1
            }
            else
            {
                // get max sodk where idloaihs = 1
                return _context.HSNVs
                        .AsEnumerable()
                        .Where(h => h.IDLOAIHS == 1)
                        .Select(h => h.SODK )
                        .DefaultIfEmpty(0)
                        .Max() + 1; // Tự động tăng SODK
            }
        }

        private async Task<int> GetMaxSoKT()
        {
            var max = await _context.HSNVDetails
                            .AsNoTracking()
                            .Where(d => d.SOLUU != null
                                     && d.HSNV != null
                                     && d.HSNV.IDLOAIHS == 1)      // lọc theo loại HS của bản HSNV cha
                            .MaxAsync(d => (int?)d.SOLUU) ?? 0;

            return max + 1;
        }


    }
}
