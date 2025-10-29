using DocumentFormat.OpenXml.Spreadsheet;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NVCBManagement.Common;
using NVCBManagement.Models;
using NVCBManagement.Services;
using TemplateEngine.Docx;

namespace NVCBManagement.Controllers
{
    [Authorize(Roles = "Admin, TCCB")]
    public class TochuCBController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly IUrlMappingService _urlMappingService;

        #region Method
        public TochuCBController(AppDbContext context, IWebHostEnvironment env, IUrlMappingService urlMappingService)
        {
            _context = context;
            _env = env;
            _urlMappingService = urlMappingService;
        }

        private async Task<string> ToEncryptedAsync(string targetLocalPath)
        {
            if (targetLocalPath.StartsWith("/c/", StringComparison.OrdinalIgnoreCase))
                return targetLocalPath;

            var code = await _urlMappingService.CreateOrGetCodeAsync(targetLocalPath);
            return $"/c/{code}";
        }

        [HttpGet]
        public async Task<IActionResult> Index([FromQuery] string? q, [FromQuery(Name = "doi")] int? DoiId,
                                [FromQuery(Name = "chucvu")] int? ChucVuId, int page = 1)
        {
            const int PAGE_SIZE = 15;
            if (page < 1) page = 1;

            var qbase = _context.CBCSs.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(q))
                qbase = qbase.Where(c => c.Hoten.Contains(q.Trim()));

            if (DoiId.HasValue)
                qbase = qbase.Where(c => c.IDDOI == DoiId.Value);

            if (ChucVuId.HasValue)
                qbase = qbase.Where(c => c.IDCHUCVU == ChucVuId.Value);

            var query = qbase
                .Include(c => c.DOI)
                .Include(c => c.CHUCVU)
                .Select(c => new CbcsListItemVM
                {
                    IDCBCS = c.IDCBCS,
                    Hoten = c.Hoten,
                    IDDOI = c.IDDOI,
                    IDCHUCVU = c.IDCHUCVU,
                    TenDoi = c.DOI != null ? c.DOI.TenDoi : null,
                    TenChucVu = c.CHUCVU != null ? c.CHUCVU.TENCHUCVU : null
                });

            var total = await query.CountAsync();
            var items = await query.OrderBy(x => x.IDDOI)
                                   .ThenBy(x => x.IDCHUCVU)
                                   .Skip((page - 1) * PAGE_SIZE)
                                   .Take(PAGE_SIZE)
                                   .ToListAsync();

            foreach (var it in items)
            {
                var real = $"/TochuCB/Summary?id={it.IDCBCS}";
                it.Code= await _urlMappingService.CreateOrGetCodeAsync(real, null, User?.Identity?.Name);
            }

            var vm = new TochuCBIndexVM
            {
                q = q,
                DoiId = DoiId,
                ChucVuId = ChucVuId,
                Items = items,
                Page = page,
                PageSize = PAGE_SIZE,
                Total = total,
                DoiList = await _context.Dois.AsNoTracking()
                    .OrderBy(d => d.IDDOI)
                    .Select(d => new SelectListItem
                    {
                        Value = d.IDDOI.ToString(),
                        Text = d.TenDoi,
                        Selected = DoiId == d.IDDOI
                    }).ToListAsync(),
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

            return View(vm);
        }
        #endregion

        #region Summary
        [HttpGet]
        public async Task<IActionResult> Summary(int id, string? returnUrl = null)
        {
            var vm = await BuildSummaryVM(id);

            if (vm == null)
            {
                return NotFound();
            }
            return View(vm);
        }

        private async Task<TochuCBSummaryVM?> BuildSummaryVM(int id)
        {
            // 1) Header + Core
            var cbRow = await _context.CBCSs.AsNoTracking().FirstOrDefaultAsync(x => x.IDCBCS == id);
            var coreRow = await _context.PersonCores.AsNoTracking().FirstOrDefaultAsync(x => x.IDCBCS == id);
            if (cbRow == null) return null;

            var vm = new TochuCBSummaryVM
            {
                IDCBCS = cbRow.IDCBCS,
                Hoten = cbRow.Hoten,
                SoHieuCAND = cbRow.SoHieuCAND,

                NgaySinh = coreRow?.NgaySinh,
                DanToc = coreRow?.DanToc,
                NoiSinh = coreRow?.NoiSinh,
                QueQuan = coreRow?.QueQuan,
                NoiOHienNay = coreRow?.NoiO,
                TonGiao = coreRow?.TonGiao,
                HocVan = coreRow?.HocVan,
                NghiepVuCA = coreRow?.NghiepVuCA,
                ChuyenMon = coreRow?.ChuyenMon,
                LyLuanCT = coreRow?.LyLuanCT,
                NgoaiNgu = coreRow?.NgoaiNgu,

                // mở rộng
                NgayVaoDangDuBi = coreRow?.NgayVaoDangDuBi,
                NgayVaoDangChinhThuc = coreRow?.NgayVaoDangChinhThuc,
                NgayVaoNganh = coreRow?.NgayVaoNganh,
                DonViTuyen = coreRow?.DonViTuyen,
                SoCanCuoc = coreRow?.SoCanCuoc,
                DienThoai = coreRow?.DienThoai,

                TenGoiKhac = coreRow?.TenGoiKhac,
                NgheNghiepTruocKhiVaoCA = coreRow?.NgheNghiepTruocCA,
                VaoDoanDate = coreRow?.VaoDoanNgay,
                NoiKetNapDoan = coreRow?.VaoDoanNoi,
                ToChucKetNap = coreRow?.ToChucDangKetNap,
                SucKhoe = coreRow?.SucKhoe,
                CanNang = coreRow?.CanNang,
                BenhManTinh = coreRow?.BenhManTinh
            };

            // Map combobox RefItems bằng helper 
            vm.ThanhPhanGiaDinh = await GetRefName(coreRow?.ThanhPhanGiaDinhId);
            vm.DaoTaoKTNV = await GetRefName(coreRow?.KtnvId);
            vm.KetLuanChinhTri = await GetRefName(coreRow?.KetLuanChinhTriId);
            vm.QuyHoach = await GetRefName(coreRow?.QuyHoachId);
            vm.DangDaoTao = await GetRefName(coreRow?.DangDaoTaoId);
            vm.CongTacChinh = await GetRefName(coreRow?.CongTacChinhId);

            vm.UnitRows = await (
                from u in _context.PersonUnitHistories.AsNoTracking().Where(x => x.IDCBCS == id)
                join d in _context.Dois.AsNoTracking() on u.IDDOI equals d.IDDOI into gd
                from doi in gd.DefaultIfEmpty()
                join cv in _context.Chucvus.AsNoTracking() on u.IDCHUCVU equals cv.IDCHUCVU into gcv
                from chuc in gcv.DefaultIfEmpty()
                join dv in _context.Donvis.AsNoTracking() on u.IDDONVI equals dv.IDDONVI into gdv
                from donvi in gdv.DefaultIfEmpty()
                orderby u.FromDate ascending, u.ToDate ascending, u.UnitHisId ascending
                select new TochuCBSummaryVM.UnitRowVM
                {
                    UnitHisId = u.UnitHisId,
                    IDDOI = u.IDDOI,
                    IDCHUCVU = u.IDCHUCVU,
                    IDDONVI = u.IDDONVI,
                    TenDoiOrDonVi = (u.IDDONVI != null && donvi != null) ? donvi.TenDonVi : (doi != null ? doi.TenDoi : null),
                    TenChucVu = chuc != null ? chuc.TENCHUCVU : null,
                    TuNgay = u.FromDate,
                    DenNgay = u.ToDate,
                    GhiChu = u.GhiChu
                }
            ).ToListAsync();

            vm.RankRows = await (
                            from r in _context.PersonRankHistories.AsNoTracking().Where(x => x.IDCBCS == id)
                            join dbh in _context.RefItems.AsNoTracking() on r.BacHamId equals dbh.RefItemId into gbh
                            from bh in gbh.DefaultIfEmpty()
                            join dhs in _context.RefItems.AsNoTracking() on r.HeSoLuongId equals dhs.RefItemId into ghs
                            from hs in ghs.DefaultIfEmpty()
                            join d in _context.Documents.AsNoTracking() on r.AttachmentId equals d.DocumentId into gd
                            from doc in gd.DefaultIfEmpty()
                            orderby r.EffectiveDate, r.RankHisId
                            select new TochuCBSummaryVM.RankRowVM
                            {
                                RankHisId = r.RankHisId,
                                BacHamId = r.BacHamId,
                                HeSoLuongId = r.HeSoLuongId,
                                BacHam = bh != null ? bh.Name : null,
                                HeSoLuong = hs != null ? hs.Name : null,
                                NgayHieuLuc = r.EffectiveDate,
                                GhiChu = r.GhiChu,
                                AttachmentId = r.AttachmentId
                            }
                        ).ToListAsync();

            // Mã hoá URL
            foreach (var row in vm.RankRows)
            {
                // Nếu có file đính kèm thì tạo link mã hoá
                if (row.AttachmentId.HasValue)
                {
                    var real = $"/TochuCB/DegreePreview?id={row.AttachmentId}";
                    row.AttachUrl = await ToEncryptedAsync(real);
                }
                else
                {
                    row.AttachUrl = null; // bảo đảm không sót giá trị cũ
                }
            }

            vm.TrainingRows = await (
                from t in _context.PersonTrainings.AsNoTracking().Where(x => x.IDCBCS == id)
                join dc in _context.Documents.AsNoTracking() on t.DegreeDocId equals dc.DocumentId into gdc
                from dc in gdc.DefaultIfEmpty()
                orderby t.FromDate ascending, t.ToDate ascending, t.TrainingId ascending
                select new TochuCBSummaryVM.TrainingRowVM
                {
                    TrainingId = t.TrainingId,
                    TuNgay = t.FromDate,
                    DenNgay = t.ToDate,
                    TrinhDo = _context.RefItems.Where(it => it.RefItemId == t.TrinhDoId)
                                                      .Select(it => it.Name).FirstOrDefault(),
                    HinhThuc = _context.RefItems.Where(it => it.RefItemId == t.HinhThucId)
                                                      .Select(it => it.Name).FirstOrDefault(),
                    Truong = _context.RefItems.Where(it => it.RefItemId == t.TruongId)
                                                      .Select(it => it.Name).FirstOrDefault(),
                    BangCapFileName = dc != null ? dc.FileName : null,
                    BangCapUrl = dc != null ? dc.DocumentId.ToString() : null,
                    ChuyenNganh = t.ChuyenNganh
                }
            ).ToListAsync();

            for (int i = 0; i < vm.TrainingRows.Count; i++)
            {
                var row = vm.TrainingRows[i];
                if (!string.IsNullOrWhiteSpace(row.BangCapUrl))
                {
                    // row.BangCapUrl hiện đang là DocumentId (string)
                    var real = $"/TochuCB/DegreePreview?id={row.BangCapUrl}";
                    // Dùng helper có sẵn để mã hoá sang /c/{code}
                    row.BangCapUrl = await ToEncryptedAsync(real);
                }
            }

            vm.RewardRows = await (
                from x in _context.PersonRewards.AsNoTracking().Where(x => x.IDCBCS == id)
                join d in _context.Documents.AsNoTracking() on x.AttachmentId equals d.DocumentId into gd
                from doc in gd.DefaultIfEmpty()
                orderby x.ThoiGian, x.RewardId
                select new TochuCBSummaryVM.RewardRow
                {
                    Id = x.RewardId,
                    ThoiGian = x.ThoiGian,
                    HinhThuc = x.HinhThuc,
                    CapKhenThuong = x.CapKhenThuong,
                    AttachmentId = x.AttachmentId
                }
            ).ToListAsync();

            foreach (var row in vm.RewardRows)
            {
                // Nếu có file đính kèm thì tạo link mã hoá
                if (row.AttachmentId.HasValue)
                {
                    var real = $"/TochuCB/DegreePreview?id={row.AttachmentId}";
                    row.AttachUrl = await ToEncryptedAsync(real);
                }
                else
                {
                    row.AttachUrl = null; // bảo đảm không sót giá trị cũ
                }
            }

            vm.DisciplineRows = await (
                from x in _context.PersonDisciplines.AsNoTracking().Where(x => x.IDCBCS == id)
                join d in _context.Documents.AsNoTracking() on x.AttachmentId equals d.DocumentId into gd
                from doc in gd.DefaultIfEmpty()
                orderby x.ThoiGian, x.DisciplineId
                select new TochuCBSummaryVM.DisciplineRow
                {
                    Id = x.DisciplineId,
                    ThoiGian = x.ThoiGian,
                    HinhThuc = x.HinhThuc,
                    NoiDung = x.NoiDung,
                    CapQuyetDinh = x.CapQuyetDinh,
                    AttachmentId = x.AttachmentId
                }
            ).ToListAsync();

            if (vm.DisciplineRows != null && vm.DisciplineRows.Count > 0)
            {
                foreach (var row in vm.DisciplineRows)
                {
                    // Nếu có file đính kèm thì tạo link mã hoá
                    if (row.AttachmentId.HasValue)
                    {
                        var real = $"/TochuCB/DegreePreview?id={row.AttachmentId}";
                        row.AttachUrl = await ToEncryptedAsync(real);
                    }
                    else
                    {
                        row.AttachUrl = null; // bảo đảm không sót giá trị cũ
                    }
                }
            }

            vm.FamilyRows = await _context.PersonFamilies.AsNoTracking()
                .Where(x => x.IDCBCS == id)
                .OrderBy(x => x.FamilyId)
                .Select(x => new TochuCBSummaryVM.FamilyRow
                { Id = x.FamilyId, QuanHe = x.QuanHe, HoTen = x.HoTen, NamSinh = x.NamSinh, NgheNghiep = x.NgheNghiep })
                .ToListAsync();

            // 7) Multi-select (thương binh / gia đình chính sách)
            vm.ThuongBinhLoai = await (
                from m in _context.PersonWarInvalids.AsNoTracking().Where(x => x.IDCBCS == id)
                join r in _context.RefItems.AsNoTracking() on m.RefItemId equals r.RefItemId
                select r.Name
            ).ToListAsync();

            vm.GiaDinhChinhSach = await (
                from m in _context.PersonPolicyFamilies.AsNoTracking().Where(x => x.IDCBCS == id)
                join r in _context.RefItems.AsNoTracking() on m.RefItemId equals r.RefItemId
                select r.Name
            ).ToListAsync();

            // 8) Tóm tắt quá trình công tác (mục mới)
            vm.PersonworkSummaries = await (
                        from x in _context.PersonWorkSummaries.AsNoTracking().Where(x => x.IDCBCS == id)
                        join d in _context.Documents.AsNoTracking() on x.AttachmentId equals d.DocumentId into gd
                        from doc in gd.DefaultIfEmpty()
                        orderby x.FromDate, x.ToDate, x.WorkSumId
                        select new PersonWorkSummary
                        {
                            WorkSumId = x.WorkSumId,
                            FromDate = x.FromDate,
                            ToDate = x.ToDate,
                            ChucDanh = x.ChucDanh,
                            CongTacChuyenTrach = x.CongTacChuyenTrach,
                            DonVi = x.DonVi,
                            AttachmentId = x.AttachmentId,
                        }
                    ).ToListAsync();

            if (vm.PersonworkSummaries != null && vm.PersonworkSummaries.Count > 0)
            {
                foreach (var row in vm.PersonworkSummaries)
                {
                    // Nếu có file đính kèm thì tạo link mã hoá
                    if (row.AttachmentId.HasValue)
                    {
                        var real = $"/TochuCB/DegreePreview?id={row.AttachmentId}";
                        row.AttachUrl = await ToEncryptedAsync(real);
                    }
                    else
                    {
                        row.AttachUrl = null; // bảo đảm không sót giá trị cũ
                    }
                }
            }

            return vm;
        }

        [HttpGet]
        public async Task<IActionResult> ResumeModal(int id)
        {
            var vm = await BuildSummaryVM(id);
            if (vm == null) return Content("Không tìm thấy hồ sơ.", "text/plain; charset=utf-8");

            return PartialView("_ResumeModal", vm);
        }
        #endregion

        #region Core
        [HttpGet]
        public async Task<IActionResult> CoreModal(int id)
        {
            var cb = await _context.CBCSs.AsNoTracking().FirstOrDefaultAsync(x => x.IDCBCS == id);
            if (cb == null) return Content("Không tìm thấy cán bộ.", "text/plain; charset=utf-8");

            var core = await _context.PersonCores.AsNoTracking().FirstOrDefaultAsync(x => x.IDCBCS == id)
                       ?? new PersonCore { IDCBCS = id };

            ViewBag.SoHieuCAND = cb.SoHieuCAND;
            return PartialView("_CoreModal", core);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CoreSave(int IDCBCS, string? SoHieuCAND)
        {
            // Lấy/khởi tạo PersonCore
            var core = await _context.PersonCores
                         .FirstOrDefaultAsync(x => x.IDCBCS == IDCBCS);

            var isNew = false;
            if (core == null)
            {
                core = new PersonCore { IDCBCS = IDCBCS };
                _context.PersonCores.Add(core);
                isNew = true;
            }

            // Bind trực tiếp từ form vào entity đang track
            var okBind = await TryUpdateModelAsync(core, prefix: "",
                x => x.NgaySinh,
                x => x.DanToc,
                x => x.NoiSinh,
                x => x.QueQuan,
                x => x.NoiO,
                x => x.TonGiao,
                x => x.HocVan,
                x => x.NghiepVuCA,
                x => x.ChuyenMon,
                x => x.LyLuanCT,
                x => x.NgoaiNgu,
                // ==== BỔ SUNG MỚI ====
                x => x.NgayVaoDangDuBi,
                x => x.NgayVaoDangChinhThuc,
                x => x.NgayVaoNganh,
                x => x.DonViTuyen,
                x => x.KtnvId,
                x => x.KetLuanChinhTriId,
                x => x.QuyHoachId,
                x => x.SoCanCuoc,
                x => x.DienThoai,
                x => x.DangDaoTaoId,
                x => x.TenGoiKhac,
                x => x.ThanhPhanGiaDinhId,
                x => x.NgheNghiepTruocCA,
                x => x.VaoDoanNgay,
                x => x.VaoDoanNoi,
                x => x.ToChucDangKetNap,
                x => x.CongTacChinhId,
                x => x.SucKhoe,
                x => x.CanNang,
                x => x.BenhManTinh
            );

            if (!okBind)
                return Json(new { ok = false, message = "Dữ liệu không hợp lệ." });

            // Cập nhật SoHieuCAND trong CBCS
            var cb = await _context.CBCSs.FirstOrDefaultAsync(x => x.IDCBCS == IDCBCS);
            if (cb != null && SoHieuCAND != null)
                cb.SoHieuCAND = SoHieuCAND.Trim();

            try
            {
                await _context.SaveChangesAsync();
                return Json(new { ok = true, created = isNew });
            }
            catch (Exception ex)
            {
                return Json(new { ok = false, message = "Không lưu được.", detail = ex.GetBaseException().Message });
            }
        }
        #endregion

        #region Refitem
        [HttpGet]
        public async Task<IActionResult> RefItems(string category)
        {
            if (string.IsNullOrWhiteSpace(category)) return BadRequest();
            var items = await _context.RefItems.AsNoTracking()
                .Where(r => r.CategoryCode == category && r.IsActive)
                .OrderBy(r => r.Name)
                .Select(r => new { id = r.RefItemId, text = r.Name })
                .ToListAsync();
            return Json(new { ok = true, items });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RefItemsAdd(string category, string name)
        {
            if (string.IsNullOrWhiteSpace(category) || string.IsNullOrWhiteSpace(name))
                return Json(new { ok = false, message = "Thiếu dữ liệu." });

            // Đảm bảo Category tồn tại để không vướng FK
            var hasCategory = await _context.RefCategories
                .AnyAsync(c => c.CategoryCode == category);
            if (!hasCategory)
            {
                _context.RefCategories.Add(new RefCategory
                {
                    CategoryCode = category,
                    Name = category,
                });
                await _context.SaveChangesAsync();
            }

            var exist = await _context.RefItems.AnyAsync(r => r.CategoryCode == category && r.Name == name);
            if (exist)
            {
                var id = await _context.RefItems.Where(r => r.CategoryCode == category && r.Name == name).Select(r => r.RefItemId).FirstAsync();
                return Json(new { ok = true, id, name });
            }

            var it = new RefItem { CategoryCode = category, Name = name, IsActive = true };
            _context.RefItems.Add(it);
            await _context.SaveChangesAsync();
            return Json(new { ok = true, id = it.RefItemId, name = it.Name });
        }

        static readonly Dictionary<int, string> _refCache = new();
        private async Task<string?> GetRefName(int? id)
        {
            if (!id.HasValue) return null;
            if (_refCache.TryGetValue(id.Value, out var name)) return name;

            var n = await _context.RefItems.AsNoTracking()
                            .Where(r => r.RefItemId == id.Value)
                            .Select(r => r.Name)
                            .FirstOrDefaultAsync();
            if (n != null) _refCache[id.Value] = n;
            return n;
        }
        #endregion

        #region ĐƠN VỊ CÔNG TÁC (MODAL) UnitHistory
        [HttpGet]
        public async Task<IActionResult> UnitHistoryModal(int id) // id = IDCBCS
        {
            ViewBag.DoiList = await _context.Dois.AsNoTracking()
                .OrderBy(d => d.TenDoi)
                .Select(d => new SelectListItem { Value = d.IDDOI.ToString(), Text = d.TenDoi })
                .ToListAsync();

            ViewBag.ChucVuList = await _context.Chucvus.AsNoTracking()
                .OrderBy(c => c.TENCHUCVU)
                .Select(c => new SelectListItem { Value = c.IDCHUCVU.ToString(), Text = c.TENCHUCVU })
                .ToListAsync();

            ViewBag.DonViList = await _context.Donvis.AsNoTracking()
                .Where(x => x.IsActive)
                .OrderBy(x => x.TenDonVi)
                .Select(x => new SelectListItem { Value = x.IDDONVI.ToString(), Text = x.TenDonVi })
                .ToListAsync();

            ViewBag.IDCBCS = id;
            return PartialView("_UnitHistoryModal");
        }

        [HttpGet]
        public IActionResult UnitHistoryCreate(int idcbcs)
        {
            ViewBag.IDCBCS = idcbcs;
            ViewBag.DoiList = _context.Dois.AsNoTracking()
                .OrderBy(x => x.TenDoi)
                .Select(x => new SelectListItem { Value = x.IDDOI.ToString(), Text = x.TenDoi })
                .ToList();
            ViewBag.DonviList = _context.Donvis.AsNoTracking()
                .OrderBy(x => x.TenDonVi)
                .Select(x => new SelectListItem { Value = x.IDDONVI.ToString(), Text = x.TenDonVi })
                .ToList();
            ViewBag.ChucvuList = _context.Chucvus.AsNoTracking()
                .OrderBy(x => x.TENCHUCVU)
                .Select(x => new SelectListItem { Value = x.IDCHUCVU.ToString(), Text = x.TENCHUCVU })
                .ToList();

            return PartialView("_UnitHistoryModal", new PersonUnitHistory { IDCBCS = idcbcs });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UnitHistoryAdd(PersonUnitHistory m, string LoaiDonVi)
        {
            // Nếu là ngoài cơ quan thì bỏ IDDOI; nếu trong cơ quan thì bỏ IDDONVI
            if (string.Equals(LoaiDonVi, "out", StringComparison.OrdinalIgnoreCase)) m.IDDOI = null;
            else m.IDDONVI = null;

            _context.PersonUnitHistories.Add(m);
            try { await _context.SaveChangesAsync(); return Json(new { ok = true }); }
            catch (Exception ex) { return Json(new { ok = false, message = "Không lưu được (DB).", detail = ex.GetBaseException().Message }); }
        }

        [HttpGet]
        public async Task<IActionResult> UnitHistoryGet(long id)
        {
            var m = await _context.PersonUnitHistories.AsNoTracking().FirstOrDefaultAsync(x => x.UnitHisId == id);
            if (m == null) return Json(new { ok = false, message = "Không tìm thấy." });

            // chuẩn bị list y như Create
            ViewBag.IDCBCS = m.IDCBCS;
            ViewBag.DoiList = _context.Dois.AsNoTracking().Select(x => new SelectListItem { Value = x.IDDOI.ToString(), Text = x.TenDoi }).ToList();
            ViewBag.DonviList = _context.Donvis.AsNoTracking().Select(x => new SelectListItem { Value = x.IDDONVI.ToString(), Text = x.TenDonVi }).ToList();
            ViewBag.ChucvuList = _context.Chucvus.AsNoTracking().Select(x => new SelectListItem { Value = x.IDCHUCVU.ToString(), Text = x.TENCHUCVU }).ToList();

            // dùng lại modal nhưng bind giá trị
            return PartialView("_UnitHistoryEditModal", m);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UnitHistoryUpdate(PersonUnitHistory m, string LoaiDonVi)
        {
            if (string.Equals(LoaiDonVi, "out", StringComparison.OrdinalIgnoreCase)) m.IDDOI = null; else m.IDDONVI = null;
            var db = await _context.PersonUnitHistories.FirstOrDefaultAsync(x => x.UnitHisId == m.UnitHisId);
            if (db == null) return Json(new { ok = false, message = "Không tìm thấy." });

            // cập nhật trường
            db.IDDOI = m.IDDOI; db.IDDONVI = m.IDDONVI; db.IDCHUCVU = m.IDCHUCVU;
            db.FromDate = m.FromDate; db.ToDate = m.ToDate; db.GhiChu = m.GhiChu;

            try { await _context.SaveChangesAsync(); return Json(new { ok = true }); }
            catch (Exception ex) { return Json(new { ok = false, message = "Không lưu được (DB).", detail = ex.GetBaseException().Message }); }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UnitHistoryDelete(long id)
        {
            var m = await _context.PersonUnitHistories.FirstOrDefaultAsync(x => x.UnitHisId == id);
            if (m == null) return Json(new { ok = false, message = "Không tìm thấy." });
            _context.PersonUnitHistories.Remove(m);
            try { await _context.SaveChangesAsync(); return Json(new { ok = true }); }
            catch (Exception ex) { return Json(new { ok = false, message = "Không xóa được (DB).", detail = ex.GetBaseException().Message }); }
        }
        #endregion

        #region BẬC HÀM/HSL RankHistory
        [HttpGet]
        public async Task<IActionResult> RankHistoryModal(int id, long? rid)
        {
            // id = IDCBCS
            PersonRankHistory? personRankHistory;
            if (rid.HasValue)
            {
                personRankHistory = await _context.PersonRankHistories.AsNoTracking()
                        .FirstOrDefaultAsync(x => x.RankHisId == rid.Value);
                if (personRankHistory == null) 
                    return Content("Không tìm thấy bản ghi.", "text/plain; charset=utf-8");
                // đảm bảo đúng IDCBCS cho view
                ViewBag.IDCBCS = personRankHistory.IDCBCS;
            }
            else
            {
                personRankHistory = new PersonRankHistory
                {
                    IDCBCS = id,
                    EffectiveDate = DateTime.Today
                };
                ViewBag.IDCBCS = id;
            }
            return PartialView("_RankHistoryModal", personRankHistory);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RankHistoryAdd(int idcbcs, int bacHamId, int heSoLuongId, DateTime effectiveDate, string? note)
        {
            if (idcbcs <= 0 || bacHamId <= 0 || heSoLuongId <= 0 || effectiveDate == default)
                return Json(new { ok = false, message = "Thiếu dữ liệu bắt buộc." });

            try
            {
                var row = new PersonRankHistory
                {
                    IDCBCS = idcbcs,
                    BacHamId = bacHamId,
                    HeSoLuongId = heSoLuongId,
                    EffectiveDate = effectiveDate.Date,
                    GhiChu = note
                };
                _context.PersonRankHistories.Add(row);
                await _context.SaveChangesAsync();
                return Json(new { ok = true });
            }
            catch (DbUpdateException ex)
            {
                return Json(new { ok = false, message = "Không lưu được (DB).", detail = ex.GetBaseException().Message });
            }
            catch (Exception ex)
            {
                return Json(new { ok = false, message = "Lỗi không xác định.", detail = ex.Message });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RankHistorySave(PersonRankHistory m, IFormFile? attachFile, Guid? attachmentId, bool removeFile = false)
        {
            if (m.IDCBCS <= 0 || m.BacHamId <= 0 || m.EffectiveDate == default)
                return Json(new { ok = false, message = "Thiếu dữ liệu bắt buộc." });

            try
            {
                Guid? newDocId = attachmentId;
                Guid? oldDocToDelete = null;

                if (removeFile && attachmentId.HasValue)
                {
                    oldDocToDelete = attachmentId;
                    newDocId = null;
                }

                if (attachFile != null && attachFile.Length > 0)
                {
                    var (id, error) = await SavePdfAsync(attachFile, "attachments");
                    if (error != null) return Json(new { ok = false, message = error });
                    newDocId = id;
                    if (attachmentId.HasValue) oldDocToDelete = attachmentId;
                }

                if (m.RankHisId > 0)
                {
                    var db = await _context.PersonRankHistories.FirstOrDefaultAsync(x => x.RankHisId == m.RankHisId);
                    if (db == null) return Json(new { ok = false, message = "Không tìm thấy bản ghi." });

                    db.BacHamId = m.BacHamId;
                    db.HeSoLuongId = m.HeSoLuongId;
                    db.EffectiveDate = m.EffectiveDate.Date;
                    db.GhiChu = m.GhiChu;
                    db.AttachmentId = newDocId;
                }
                else
                {
                    m.EffectiveDate = m.EffectiveDate.Date;
                    m.AttachmentId = newDocId;
                    _context.PersonRankHistories.Add(m);
                }

                await _context.SaveChangesAsync();

                if (oldDocToDelete.HasValue) await DeleteDocumentAsync(oldDocToDelete.Value);

                return Json(new { ok = true });
            }
            catch (DbUpdateException ex)
            {
                return Json(new { ok = false, message = "Không lưu được (DB).", detail = ex.GetBaseException().Message });
            }
            catch (Exception ex)
            {
                return Json(new { ok = false, message = "Lỗi không xác định.", detail = ex.Message });
            }
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RankHistoryDelete(long id)
        {
            var row = await _context.PersonRankHistories.FirstOrDefaultAsync(x => x.RankHisId == id);
            if (row == null) return Json(new { ok = false, message = "Không tìm thấy." });

            var docId = row.AttachmentId;
            _context.PersonRankHistories.Remove(row);
            try
            {
                await _context.SaveChangesAsync();
                if (docId.HasValue) await DeleteDocumentAsync(docId.Value);
                return Json(new { ok = true });
            }
            catch (Exception ex)
            {
                return Json(new { ok = false, message = "Không xoá được (DB).", detail = ex.GetBaseException().Message });
            }
        }
        #endregion

        #region Training
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TrainingAdd(int idcbcs, DateTime fromDate, DateTime? toDate, int? trinhDoId, int? hinhThucId, int? truongId, string? chuyenNganh, IFormFile? degreeFile, string? note)
        {
            if (idcbcs <= 0 || fromDate == default)
                return Json(new { ok = false, message = "Thiếu dữ liệu bắt buộc." });

            Guid? docId = null;
            try
            {
                if (degreeFile != null && degreeFile.Length > 0)
                {
                    var ext = Path.GetExtension(degreeFile.FileName) ?? "";
                    var ct = (degreeFile.ContentType ?? "").ToLowerInvariant();
                    if (!ext.Equals(".pdf", StringComparison.OrdinalIgnoreCase) || ct != "application/pdf")
                        return Json(new { ok = false, message = "Bằng cấp chỉ nhận file PDF." });

                    if (degreeFile.Length > 10 * 1024 * 1024)
                        return Json(new { ok = false, message = "File tối đa 10MB." });

                    var uploads = Path.Combine(_env.WebRootPath, "uploads", "degrees");
                    Directory.CreateDirectory(uploads);

                    var fileName = $"{Guid.NewGuid():N}.pdf";
                    var savePath = Path.Combine(uploads, fileName);
                    using (var fs = new FileStream(savePath, FileMode.Create))
                        await degreeFile.CopyToAsync(fs);

                    var doc = new Models.Document
                    {
                        FileName = Path.GetFileName(degreeFile.FileName),
                        FilePath = $"/uploads/degrees/{fileName}",
                        ContentType = "application/pdf",
                        UploadedAt = DateTime.Now
                    };

                    _context.Documents.Add(doc);
                    await _context.SaveChangesAsync();
                    docId = doc.DocumentId;
                }

                var row = new PersonTraining
                {
                    IDCBCS = idcbcs,
                    FromDate = fromDate.Date,
                    ToDate = toDate?.Date ?? default, // Fix: Ensure `toDate` is not null before accessing `.Date`
                    TrinhDoId = trinhDoId,
                    HinhThucId = hinhThucId,
                    TruongId = truongId,
                    ChuyenNganh = chuyenNganh,
                    DegreeDocId = docId,
                    GhiChu = note
                };
                _context.PersonTrainings.Add(row);
                await _context.SaveChangesAsync();
                return Json(new { ok = true });
            }
            catch (DbUpdateException ex)
            {
                return Json(new { ok = false, message = "Không lưu được (DB).", detail = ex.GetBaseException().Message });
            }
            catch (Exception ex)
            {
                return Json(new { ok = false, message = "Lỗi không xác định.", detail = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> TrainingModal(int id, int? tid)
        {
            if (tid.HasValue)
            {
                PersonTraining? personTrain = await _context.PersonTrainings
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => x.TrainingId == tid.Value);

                if (personTrain is null)
                    return Content("không tìm thấy dữ liệu.", "text/plain; charset=utf-8");

                ViewBag.IDCBCS = id;
                return PartialView("_TrainingModal", personTrain); // personTrain chắc chắn != null ở đây
            }

            var vm = new PersonTraining { IDCBCS = id };
            ViewBag.IDCBCS = id;
            return PartialView("_TrainingModal", vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TrainingDelete(long id)
        {
            var row = await _context.PersonTrainings.FirstOrDefaultAsync(x => x.TrainingId == id);
            if (row == null) return Json(new { ok = false, message = "Không tìm thấy." });

            // nếu bạn muốn xoá luôn file đính kèm (nếu có)
            Guid? docId = row.DegreeDocId;
            _context.PersonTrainings.Remove(row);

            try
            {
                await _context.SaveChangesAsync();

                if (docId.HasValue)
                {
                    var d = await _context.Documents.FirstOrDefaultAsync(x => x.DocumentId == docId.Value);
                    if (d != null)
                    {
                        // xóa file vật lý nếu tồn tại
                        if (!string.IsNullOrWhiteSpace(d.FilePath))
                        {
                            var phys = Path.Combine(_env.WebRootPath, d.FilePath.TrimStart('\\', '/').Replace('/', Path.DirectorySeparatorChar));
                            if (System.IO.File.Exists(phys)) System.IO.File.Delete(phys);
                        }
                        _context.Documents.Remove(d);
                        await _context.SaveChangesAsync();
                    }
                }

                return Json(new { ok = true });
            }
            catch (Exception ex)
            {
                return Json(new { ok = false, message = "Không xoá được (DB).", detail = ex.GetBaseException().Message });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TrainingSave(PersonTraining m, IFormFile? degreeFile, Guid? degreeDocId, bool removeDegree = false)
        {
            if (m.IDCBCS <= 0 || m.FromDate == null)
                return Json(new { ok = false, message = "Thiếu dữ liệu bắt buộc." });

            try
            {
                // 1) Tính toán DegreeDocId mới + đánh dấu doc cũ cần xóa nếu bị thay thế/xóa
                Guid? newDocId = degreeDocId;
                Guid? oldDocIdToDelete = null;

                // Nếu chọn xóa file cũ
                if (removeDegree && degreeDocId.HasValue)
                {
                    oldDocIdToDelete = degreeDocId;
                    newDocId = null;
                }

                // Nếu upload file mới => lưu, set newDocId; đồng thời đánh dấu xóa file cũ (nếu có)
                if (degreeFile != null && degreeFile.Length > 0)
                {
                    var ext = Path.GetExtension(degreeFile.FileName) ?? "";
                    var ct = (degreeFile.ContentType ?? "").ToLowerInvariant();
                    if (!ext.Equals(".pdf", StringComparison.OrdinalIgnoreCase) || ct != "application/pdf")
                        return Json(new { ok = false, message = "Bằng cấp chỉ nhận file PDF." });

                    if (degreeFile.Length > 10 * 1024 * 1024)
                        return Json(new { ok = false, message = "File tối đa 10MB." });

                    var uploads = Path.Combine(_env.WebRootPath, "uploads", "degrees");
                    Directory.CreateDirectory(uploads);

                    var fileName = $"{Guid.NewGuid():N}.pdf";
                    var savePath = Path.Combine(uploads, fileName);
                    using (var fs = new FileStream(savePath, FileMode.Create))
                        await degreeFile.CopyToAsync(fs);

                    var doc = new Models.Document
                    {
                        FileName = Path.GetFileName(degreeFile.FileName),
                        FilePath = $"/uploads/degrees/{fileName}",
                        ContentType = "application/pdf",
                        UploadedAt = DateTime.Now
                    };
                    _context.Documents.Add(doc);
                    await _context.SaveChangesAsync();

                    newDocId = doc.DocumentId;
                    if (degreeDocId.HasValue) oldDocIdToDelete = degreeDocId; // thay thế => xóa doc cũ
                }

                // 2) Thêm/Sửa bản ghi PersonTraining
                if (m.TrainingId > 0)
                {
                    var db = await _context.PersonTrainings.FirstOrDefaultAsync(x => x.TrainingId == m.TrainingId);
                    if (db == null) return Json(new { ok = false, message = "Không tìm thấy bản ghi." });

                    db.FromDate = m.FromDate.Date;
                    db.ToDate = m.ToDate.Date;
                    db.TrinhDoId = m.TrinhDoId;
                    db.HinhThucId = m.HinhThucId;
                    db.TruongId = m.TruongId;
                    db.ChuyenNganh = m.ChuyenNganh;
                    db.GhiChu = m.GhiChu;
                    db.DegreeDocId = newDocId;
                }
                else
                {
                    m.FromDate = m.FromDate.Date;
                    m.ToDate = m.ToDate.Date;
                    m.DegreeDocId = newDocId;
                    _context.PersonTrainings.Add(m);
                }

                await _context.SaveChangesAsync();

                // 3) Xóa vật lý + record Document cũ (nếu có)
                if (oldDocIdToDelete.HasValue)
                {
                    var d = await _context.Documents.FirstOrDefaultAsync(x => x.DocumentId == oldDocIdToDelete.Value);
                    if (d != null)
                    {
                        if (!string.IsNullOrWhiteSpace(d.FilePath))
                        {
                            var phys = Path.Combine(_env.WebRootPath, d.FilePath.TrimStart('\\', '/').Replace('/', Path.DirectorySeparatorChar));
                            if (System.IO.File.Exists(phys)) System.IO.File.Delete(phys);
                        }
                        _context.Documents.Remove(d);
                        await _context.SaveChangesAsync();
                    }
                }

                return Json(new { ok = true });
            }
            catch (Exception ex)
            {
                return Json(new { ok = false, message = "Không lưu được (DB).", detail = ex.GetBaseException().Message });
            }
        }
        #endregion

        #region Discipline
        [HttpGet]
        public async Task<IActionResult> DisciplineModal(int id, long? rowId)
        {
            PersonDiscipline m;
            if (rowId.HasValue)
            {
                m = await _context.PersonDisciplines.AsNoTracking()
                        .FirstOrDefaultAsync(x => x.DisciplineId == rowId.Value);
                if (m == null) return Content("Không tìm thấy bản ghi.", "text/plain; charset=utf-8");
            }
            else m = new PersonDiscipline { IDCBCS = id };

            ViewBag.IDCBCS = id;
            return PartialView("_DisciplineModal", m);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DisciplineSave(PersonDiscipline m, IFormFile? attachFile, Guid? attachmentId, bool removeFile = false)
        {
            if (m.IDCBCS <= 0) return Json(new { ok = false, message = "Thiếu IDCBCS." });

            try
            {
                Guid? newDocId = attachmentId;
                Guid? oldDocToDelete = null;

                if (removeFile && attachmentId.HasValue)
                {
                    oldDocToDelete = attachmentId;
                    newDocId = null;
                }

                if (attachFile != null && attachFile.Length > 0)
                {
                    var (id, error) = await SavePdfAsync(attachFile, "attachments");
                    if (error != null) return Json(new { ok = false, message = error });
                    newDocId = id;
                    if (attachmentId.HasValue) oldDocToDelete = attachmentId;
                }

                if (m.DisciplineId > 0)
                {
                    var db = await _context.PersonDisciplines.FirstOrDefaultAsync(x => x.DisciplineId == m.DisciplineId);
                    if (db == null) return Json(new { ok = false, message = "Không tìm thấy." });

                    db.ThoiGian = m.ThoiGian?.Date;
                    db.HinhThuc = m.HinhThuc;
                    db.NoiDung = m.NoiDung;
                    db.CapQuyetDinh = m.CapQuyetDinh;
                    db.AttachmentId = newDocId;
                }
                else
                {
                    m.ThoiGian = m.ThoiGian?.Date;
                    m.AttachmentId = newDocId;
                    _context.PersonDisciplines.Add(m);
                }

                await _context.SaveChangesAsync();

                if (oldDocToDelete.HasValue) await DeleteDocumentAsync(oldDocToDelete.Value);

                return Json(new { ok = true });
            }
            catch (Exception ex)
            {
                return Json(new { ok = false, message = "Không lưu được (DB).", detail = ex.GetBaseException().Message });
            }
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DisciplineDelete(long id)
        {
            var r = await _context.PersonDisciplines.FindAsync(id);
            if (r == null) return Json(new { ok = false, message = "Không tìm thấy." });

            var docId = r.AttachmentId;
            _context.PersonDisciplines.Remove(r);
            try
            {
                await _context.SaveChangesAsync();
                if (docId.HasValue) await DeleteDocumentAsync(docId.Value);
                return Json(new { ok = true });
            }
            catch (Exception ex)
            {
                return Json(new { ok = false, message = "Không xoá được (DB).", detail = ex.GetBaseException().Message });
            }
        }
        #endregion

        #region Quan hệ gia đình
        [HttpGet]
        public async Task<IActionResult> FamilyModal(int id, long? rowId)
        {
            PersonFamily m;
            if (rowId.HasValue)
            {
                m = await _context.PersonFamilies.AsNoTracking()
                        .FirstOrDefaultAsync(x => x.FamilyId == rowId.Value);
                if (m == null) return Content("Không tìm thấy bản ghi.", "text/plain; charset=utf-8");
            }
            else m = new PersonFamily { IDCBCS = id };

            ViewBag.IDCBCS = id;
            return PartialView("_FamilyModal", m);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> FamilySave(PersonFamily m)
        {
            if (m.IDCBCS <= 0) return Json(new { ok = false, message = "Thiếu IDCBCS." });

            try
            {
                if (m.FamilyId > 0)
                {
                    var db = await _context.PersonFamilies.FirstOrDefaultAsync(x => x.FamilyId == m.FamilyId);
                    if (db == null) return Json(new { ok = false, message = "Không tìm thấy." });
                    db.QuanHe = m.QuanHe;
                    db.HoTen = m.HoTen;
                    db.NamSinh = m.NamSinh;              // int? (năm), đúng kiểu model
                    db.NgheNghiep = m.NgheNghiep;
                }
                else
                {
                    _context.PersonFamilies.Add(m);
                }

                await _context.SaveChangesAsync();
                return Json(new { ok = true });
            }
            catch (Exception ex)
            {
                return Json(new { ok = false, message = "Không lưu được (DB).", detail = ex.GetBaseException().Message });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> FamilyDelete(long id)
        {
            var r = await _context.PersonFamilies.FindAsync(id);
            if (r == null) return Json(new { ok = false, message = "Không tìm thấy." });

            _context.PersonFamilies.Remove(r);
            try { await _context.SaveChangesAsync(); return Json(new { ok = true }); }
            catch (Exception ex) { return Json(new { ok = false, message = "Không xoá được (DB).", detail = ex.GetBaseException().Message }); }
        }

        #endregion

        #region REWARD (Khen thưởng)
        [HttpGet]
        public async Task<IActionResult> RewardModal(int id, long? rowId)
        {
            PersonReward? m;
            if (rowId.HasValue)
            {
                m = await _context.PersonRewards.AsNoTracking()
                        .FirstOrDefaultAsync(x => x.RewardId == rowId.Value);
                if (m == null) return Content("Không tìm thấy bản ghi.", "text/plain; charset=utf-8");
            }
            else m = new PersonReward { IDCBCS = id };

            ViewBag.IDCBCS = id;
            return PartialView("_RewardModal", m);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RewardSave(PersonReward m, IFormFile? attachFile, Guid? attachmentId, bool removeFile = false)
        {
            if (m.IDCBCS <= 0) return Json(new { ok = false, message = "Thiếu IDCBCS." });

            try
            {
                Guid? newDocId = attachmentId;
                Guid? oldDocToDelete = null;

                if (removeFile && attachmentId.HasValue)
                {
                    oldDocToDelete = attachmentId;
                    newDocId = null;
                }

                if (attachFile != null && attachFile.Length > 0)
                {
                    var (id, error) = await SavePdfAsync(attachFile, "attachments");
                    if (error != null) return Json(new { ok = false, message = error });
                    newDocId = id;
                    if (attachmentId.HasValue) oldDocToDelete = attachmentId;
                }

                if (m.RewardId > 0)
                {
                    var db = await _context.PersonRewards.FirstOrDefaultAsync(x => x.RewardId == m.RewardId);
                    if (db == null) return Json(new { ok = false, message = "Không tìm thấy." });

                    db.ThoiGian = m.ThoiGian?.Date;
                    db.HinhThuc = m.HinhThuc;
                    db.CapKhenThuong = m.CapKhenThuong;
                    db.AttachmentId = newDocId;
                }
                else
                {
                    m.ThoiGian = m.ThoiGian?.Date;
                    m.AttachmentId = newDocId;
                    _context.PersonRewards.Add(m);
                }

                await _context.SaveChangesAsync();

                if (oldDocToDelete.HasValue) await DeleteDocumentAsync(oldDocToDelete.Value);

                return Json(new { ok = true });
            }
            catch (Exception ex)
            {
                return Json(new { ok = false, message = "Không lưu được (DB).", detail = ex.GetBaseException().Message });
            }
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RewardAdd(PersonReward m)
        {
            _context.PersonRewards.Add(m);
            try { await _context.SaveChangesAsync(); return Json(new { ok = true }); }
            catch (Exception ex) { return Json(new { ok = false, message = "Không lưu được (DB).", detail = ex.GetBaseException().Message }); }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RewardDelete(long id)
        {
            var r = await _context.PersonRewards.FindAsync(id);
            if (r == null) return Json(new { ok = false, message = "Không tìm thấy." });

            var docId = r.AttachmentId;
            _context.PersonRewards.Remove(r);
            try
            {
                await _context.SaveChangesAsync();
                if (docId.HasValue) await DeleteDocumentAsync(docId.Value);
                return Json(new { ok = true });
            }
            catch (Exception ex)
            {
                return Json(new { ok = false, message = "Không xóa được (DB).", detail = ex.GetBaseException().Message });
            }
        }
        #endregion

        #region Document 
        [HttpGet]
        public async Task<IActionResult> DegreePreview(Guid id)
        {
            var doc = await _context.Documents.AsNoTracking()
                .FirstOrDefaultAsync(x => x.DocumentId == id);
            if (doc == null) return NotFound("Không tìm thấy bản ghi tài liệu.");

            string why;
            var phys = ResolveDocPath(doc.FilePath, _env.WebRootPath, out why);
            if (string.IsNullOrWhiteSpace(phys) || !System.IO.File.Exists(phys))
                return NotFound("File không tồn tại trên máy chủ.");

            try
            {
                var stream = new FileStream(phys, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                return new FileStreamResult(stream, "application/pdf")
                {
                    EnableRangeProcessing = true
                };
            }
            catch (UnauthorizedAccessException)
            {
                return StatusCode(403, "Máy chủ không có quyền đọc file.");
            }
            catch (Exception)
            {
                return StatusCode(500, "Không mở được file PDF.");
            }
        }

        // Export word
        [HttpGet]
        public async Task<IActionResult> ExportSummaryDocx(int id)
        {
            var vm = await BuildSummaryVM(id);
            if (vm == null) return NotFound();

            var templatePath = Path.Combine(_env.WebRootPath, "template", "TTLL.docx");
            if (!System.IO.File.Exists(templatePath))
                return Content("Không tìm thấy template TOM_TAT_LY_LICH_CC.docx", "text/plain; charset=utf-8");

            // ===== helpers =====
            string D(DateTime? d) => d.HasValue ? d.Value.ToString("dd/MM/yyyy") : "";
            string MY(DateTime? d) => d.HasValue ? d.Value.ToString("MM/yyyy") : "";
            string J(IEnumerable<string>? arr) => arr == null ? "" : string.Join("; ", arr.Where(s => !string.IsNullOrWhiteSpace(s)));

            string currentChucVu = vm.UnitRows?
                .OrderByDescending(r => r.TuNgay ?? DateTime.MinValue)
                .Select(r => r.TenChucVu)
                .FirstOrDefault(s => !string.IsNullOrWhiteSpace(s)) ?? "";

            // ===== build content items =====
            var items = new List<IContentItem>
            {
                new FieldContent("SOHIEUCAND", vm.SoHieuCAND ?? ""),
                new FieldContent("HOTEN", vm.Hoten ?? ""),
                new FieldContent("TENGOIKHAC", vm.TenGoiKhac ?? ""),
                new FieldContent("NGAYSINH", D(vm.NgaySinh)),
                new FieldContent("NOISINH", vm.NoiSinh ?? ""),
                new FieldContent("QUEQUAN", vm.QueQuan ?? ""),
                new FieldContent("NOIHIENTAI", vm.NoiOHienNay ?? ""),
                new FieldContent("DANTOC", vm.DanToc ?? ""),
                new FieldContent("TONGIAO", vm.TonGiao ?? ""),
                new FieldContent("TPGIAODINH", vm.ThanhPhanGiaDinh ?? ""),
                new FieldContent("NGHETRUOCCA", vm.NgheNghiepTruocKhiVaoCA ?? ""),

                new FieldContent("HOCVAN", vm.HocVan ?? ""),
                new FieldContent("NGHIEPVUCA", vm.NghiepVuCA ?? ""),
                new FieldContent("CHUYENMON", vm.ChuyenMon ?? ""),
                new FieldContent("LYLUANCT", vm.LyLuanCT ?? ""),
                new FieldContent("NGOAINGU", vm.NgoaiNgu ?? ""),

                new FieldContent("VAODOAN", D(vm.VaoDoanDate)),
                new FieldContent("NOIVAODOAN", vm.NoiKetNapDoan ?? ""),

                new FieldContent("NGAYTUYENDUNG", D(vm.NgayVaoNganh)),
                new FieldContent("COQUANTUYEN", vm.DonViTuyen ?? ""),

                new FieldContent("NGAYVAOCAND", D(vm.NgayVaoNganh)),
                new FieldContent("DONVITUYEN", vm.DonViTuyen ?? ""),

                new FieldContent("NGAYVAODANG", D(vm.NgayVaoDangDuBi ?? vm.NgayVaoDangChinhThuc)),
                new FieldContent("TOCHUCDANGKETNAP", vm.ToChucKetNap ?? ""),

                
                

                new FieldContent("SUCKHOE", vm.SucKhoe ?? ""),
                new FieldContent("CANNANG", vm.CanNang ?? ""),
                new FieldContent("BENHMAN", vm.BenhManTinh ?? ""),

                new FieldContent("THUONGBINHLOAI", J(vm.ThuongBinhLoai)),
                new FieldContent("GIADINHCHINHSACH", J(vm.GiaDinhChinhSach)),
            };

            // ===== TABLE_UNIT =====
            var tUnit = new TableContent("TABLE_UNIT");
            foreach (var r in vm.UnitRows ?? new())
            {
                tUnit.AddRow(
                    new FieldContent("Unit_Time", $"{MY(r.TuNgay)} - {MY(r.DenNgay)}"),
                    new FieldContent("Unit_DonVi", r.TenDoiOrDonVi ?? ""),
                    new FieldContent("Unit_ChucVu", r.TenChucVu ?? ""),
                    new FieldContent("Unit_GhiChu", r.GhiChu ?? "")
                );
            }
            items.Add(tUnit);

            // ===== TABLE_RANK =====
            var tRank = new TableContent("TABLE_RANK");
            foreach (var r in (vm.RankRows ?? new()).OrderBy(x => x.NgayHieuLuc))
            {
                tRank.AddRow(
                    new FieldContent("Rank_ThangNam", MY(r.NgayHieuLuc)),
                    new FieldContent("Rank_CapBac", r.BacHam ?? ""),
                    new FieldContent("Rank_HeSoLuong", r.HeSoLuong ?? ""),
                    new FieldContent("Rank_GhiChu", r.GhiChu ?? "")
                );
            }
            items.Add(tRank);

            // ===== TABLE_TRAINING =====
            var tTrain = new TableContent("TABLE_TRAINING");
            foreach (var t in vm.TrainingRows ?? new())
            {
                tTrain.AddRow(
                    new FieldContent("Train_Time", $"{MY(t.TuNgay)} - {MY(t.DenNgay)}"),
                    new FieldContent("Train_ChuyenNganh", t.ChuyenNganh ?? ""), // hoặc để "" nếu bạn không muốn map tạm
                    new FieldContent("Train_HinhThuc", t.HinhThuc ?? ""),
                    new FieldContent("Train_Truong", t.Truong ?? ""),
                    new FieldContent("Train_TrinhDo", t.TrinhDo ?? "")
                );
            }
            items.Add(tTrain);

            // ===== TABLE_WORKSUMMARY =====
            var tWS = new TableContent("TABLE_WORKSUMMARY");
            foreach (var w in vm.PersonworkSummaries ?? new())
            {
                tWS.AddRow(
                    new FieldContent("WS_Time", $"{MY(w.FromDate)} - {MY(w.ToDate)}"),
                    new FieldContent("WS_ChucDanhChucVu", BuildChucDanhChucVu(w.ChucDanh, null)),
                    new FieldContent("WS_CongTacChuyenTrach", w.CongTacChuyenTrach ?? ""),
                    new FieldContent("WS_DonVi", w.DonVi ?? "")
                );
            }
            items.Add(tWS);

            // ===== TABLE_REWARD =====
            var tReward = new TableContent("TABLE_REWARD");
            foreach (var r in vm.RewardRows ?? new())
            {
                tReward.AddRow(
                    new FieldContent("Reward_Time", MY(r.ThoiGian)),
                    new FieldContent("Reward_HinhThuc", r.HinhThuc ?? ""),
                    new FieldContent("Reward_CapKT", r.CapKhenThuong ?? "")
                );
            }
            items.Add(tReward);

            // ===== TABLE_DISCIPLINE =====
            var tDisc = new TableContent("TABLE_DISCIPLINE");
            foreach (var d in vm.DisciplineRows ?? new())
            {
                tDisc.AddRow(
                    new FieldContent("Disc_Time", MY(d.ThoiGian)),
                    new FieldContent("Disc_HinhThuc", d.HinhThuc ?? ""),
                    new FieldContent("Disc_NoiDung", d.NoiDung ?? ""),
                    new FieldContent("Disc_CapQD", d.CapQuyetDinh ?? "")
                );
            }
            items.Add(tDisc);

            // ===== TABLE_FAMILY =====
            var tFam = new TableContent("TABLE_FAMILY");
            foreach (var f in vm.FamilyRows ?? new())
            {
                tFam.AddRow(
                    new FieldContent("Fam_QuanHe", f.QuanHe),
                    new FieldContent("Fam_HoTen", f.HoTen),
                    new FieldContent("Fam_NamSinh", f.NamSinh?.ToString() ?? ""),
                    new FieldContent("Fam_NgheNghiep", f.NgheNghiep ?? "")
                );
            }
            items.Add(tFam);

            string unitLatestTime = "";
            string unitlast = "";
            string unitlastCongtac = "";
            string unitelastChucVu = "";
            var unitLatest = (vm.PersonworkSummaries ?? new())
                // coi DenNgay == null là "đến nay" => ưu tiên mới nhất
                .OrderByDescending(r => r.FromDate ?? DateTime.MinValue)
                .ThenByDescending(r => r.WorkSumId)
                .FirstOrDefault();

            if (unitLatest != null)
            {
                unitLatestTime = unitLatest.FromDate.Value.ToString("MM/yyyy");
                unitlast = unitLatest.DonVi;
                unitlastCongtac = unitLatest.CongTacChuyenTrach;
                unitelastChucVu = unitLatest.ChucDanh;
            }

            // ===== Lấy mốc mới nhất cho Mục 19 (Bậc hàm / Hệ số)
            var rankLatest = (vm.RankRows ?? new())
                .OrderByDescending(r => r.NgayHieuLuc ?? DateTime.MinValue)
                .ThenByDescending(r => r.RankHisId)
                .FirstOrDefault();

            var rankLatestDate = rankLatest?.NgayHieuLuc?.ToString("dd/MM/yyyy") ?? "";
            var rankLatestCapBac = rankLatest?.BacHam ?? "";
            var rankLatestHeSo = rankLatest?.HeSoLuong ?? "";

            // ===== Thêm vào danh sách content items
            items.AddRange(new IContentItem[]
            {
                new FieldContent("UNIT_LATEST", unitlast),
                new FieldContent("UNIT_LATEST_TIME", unitLatestTime),
                new FieldContent("RANK_LATEST_BAC_HAM", rankLatestCapBac),
                new FieldContent("RANK_LATEST_HE_SO", rankLatestHeSo),
                new FieldContent("RANK_LATEST_DATE", rankLatestDate),
                new FieldContent("CONGTACCHINH", unitlastCongtac),
                new FieldContent("CHUCVUHIENTAI", unitelastChucVu),
            });

            var content = new Content(items.ToArray());

            // ===== process to a temp file then return as download =====
            var tmp = Path.Combine(Path.GetTempPath(), $"TTL_{Guid.NewGuid():N}.docx");
            System.IO.File.Copy(templatePath, tmp, overwrite: true);

            using (var output = new TemplateProcessor(tmp).SetRemoveContentControls(true))
            {
                output.FillContent(content);
                output.SaveChanges();              // ghi đè file tạm
            }

            var bytes = await System.IO.File.ReadAllBytesAsync(tmp);
            System.IO.File.Delete(tmp);

            var safeName = (vm.Hoten ?? "TomTatLyLich").Replace('/', '_').Replace('\\', '_');
            return File(bytes,
                "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                $"TomTatLyLich_{safeName}.docx");

            // local func
            static string BuildChucDanhChucVu(string? chucDanh, string? chucVu)
                => $" {(chucDanh ?? "")}\n {(chucVu ?? "")}";


        }

        private static string? ResolveDocPath(string? filePath, string webRootPath, out string debug)
        {
            debug = "";
            if (string.IsNullOrWhiteSpace(filePath)) { debug = "empty FilePath"; return null; }

            var raw = filePath.Trim();

            // 1) Nếu là đường dẫn tuyệt đối & tồn tại -> dùng luôn
            var isAbs = Path.IsPathRooted(raw) || raw.StartsWith(@"\\") || raw.StartsWith("//");
            if (isAbs && System.IO.File.Exists(raw)) return raw;

            // 2) Ưu tiên coi là tương đối trong wwwroot
            var rel = raw.TrimStart('~', '/', '\\')
                         .Replace('/', Path.DirectorySeparatorChar)
                         .Replace('\\', Path.DirectorySeparatorChar);
            var candidate = Path.Combine(webRootPath, rel);
            if (System.IO.File.Exists(candidate)) return candidate;

            // 3) Fallback: cắt từ "\uploads\" nếu raw là tuyệt đối nhưng khác gốc
            var norm = raw.Replace('/', Path.DirectorySeparatorChar)
                          .Replace('\\', Path.DirectorySeparatorChar);
            var marker = Path.DirectorySeparatorChar + "uploads" + Path.DirectorySeparatorChar;
            var idx = norm.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (idx >= 0)
            {
                var tail = norm.Substring(idx + 1); // bỏ slash đầu
                candidate = Path.Combine(webRootPath, tail);
                if (System.IO.File.Exists(candidate)) return candidate;
            }

            debug = $"resolve failed. raw={raw}, webroot={webRootPath}, tried={candidate}";
            return null;
        }

        private async Task<(Guid? id, string? error)> SavePdfAsync(IFormFile file, string subFolder = "attachments")
        {
            if (file == null || file.Length <= 0) return (null, "File rỗng.");
            var ext = Path.GetExtension(file.FileName) ?? "";
            var ct = (file.ContentType ?? "").ToLowerInvariant();
            if (!ext.Equals(".pdf", StringComparison.OrdinalIgnoreCase) || ct != "application/pdf")
                return (null, "Chỉ chấp nhận PDF.");
            if (file.Length > 10 * 1024 * 1024)
                return (null, "File tối đa 10MB.");

            var uploads = Path.Combine(_env.WebRootPath, "uploads", subFolder);
            Directory.CreateDirectory(uploads);

            var newName = $"{Guid.NewGuid():N}.pdf";
            var savePath = Path.Combine(uploads, newName);
            using (var fs = new FileStream(savePath, FileMode.Create))
                await file.CopyToAsync(fs);

            var doc = new Models.Document
            {
                FileName = Path.GetFileName(file.FileName),
                FilePath = $"/uploads/{subFolder}/{newName}",
                ContentType = "application/pdf",
                UploadedAt = DateTime.Now
            };
            _context.Documents.Add(doc);
            await _context.SaveChangesAsync();
            return (doc.DocumentId, null);
        }

        private async Task DeleteDocumentAsync(Guid docId)
        {
            var d = await _context.Documents.FirstOrDefaultAsync(x => x.DocumentId == docId);
            if (d != null)
            {
                if (!string.IsNullOrWhiteSpace(d.FilePath))
                {
                    var phys = Path.Combine(_env.WebRootPath, d.FilePath.TrimStart('\\', '/').Replace('/', Path.DirectorySeparatorChar));
                    if (System.IO.File.Exists(phys)) System.IO.File.Delete(phys);
                }
                _context.Documents.Remove(d);
                await _context.SaveChangesAsync();
            }
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> Download(Guid id)
        {
            var d = await _context.Documents.AsNoTracking().FirstOrDefaultAsync(x => x.DocumentId == id);
            if (d == null) return NotFound();

            var phys = Path.Combine(_env.WebRootPath, d.FilePath.TrimStart('\\', '/').Replace('/', Path.DirectorySeparatorChar));
            if (!System.IO.File.Exists(phys)) return NotFound();

            var stream = new FileStream(phys, FileMode.Open, FileAccess.Read, FileShare.Read);
            return File(stream, d.ContentType ?? "application/octet-stream", d.FileName);
        }
        #endregion

        #region WorkSummary
        [HttpGet]
        public async Task<IActionResult> WorkSummaryModal(int id, long? rowId)
        {
            PersonWorkSummary? personWorkSummary;

            if (rowId.HasValue)
            {
                personWorkSummary = await _context.PersonWorkSummaries.AsNoTracking()
                        .FirstOrDefaultAsync(x => x.WorkSumId == rowId.Value);
                if (personWorkSummary == null)
                {
                    return Content("Không tìm thấy bản ghi.", "text/plain; charset=utf-8");
                }
            }
            else
            {
                personWorkSummary = new PersonWorkSummary { IDCBCS = id };
            }

            ViewBag.IDCBCS = id;
            return PartialView("_WorkSummaryModal", personWorkSummary);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> WorkSummarySave(PersonWorkSummary m, IFormFile? attachFile, Guid? attachmentId, bool removeFile = false)
        {
            if (m.IDCBCS <= 0)
            {
                return Json(new { ok = false, message = "Thiếu IDCBCS." });
            }

            try
            {
                Guid? newDocId = attachmentId;
                Guid? oldDocToDelete = null;

                if (removeFile && attachmentId.HasValue)
                {
                    oldDocToDelete = attachmentId;
                    newDocId = null;
                }

                // Upload mới
                if (attachFile != null && attachFile.Length > 0)
                {
                    var ext = Path.GetExtension(attachFile.FileName);
                    var ct = attachFile.ContentType.ToLowerInvariant();
                    if (ext != ".pdf" || ct != "application/pdf")
                        return Json(new { ok = false, message = "Chỉ nhận file PDF." });

                    if (attachFile.Length > 10 * 1024 * 1024)
                        return Json(new { ok = false, message = "File tối đa 10MB." });

                    var uploads = Path.Combine(_env.WebRootPath, "uploads", "attachments");
                    Directory.CreateDirectory(uploads);

                    var newName = $"{Guid.NewGuid():N}.pdf";
                    var path = Path.Combine(uploads, newName);
                    using (var fs = new FileStream(path, FileMode.Create))
                        await attachFile.CopyToAsync(fs);

                    var doc = new Document
                    {
                        FileName = attachFile.FileName,
                        FilePath = $"/uploads/attachments/{newName}",
                        ContentType = "application/pdf",
                        UploadedAt = DateTime.Now
                    };

                    _context.Documents.Add(doc);
                    await _context.SaveChangesAsync();

                    newDocId = doc.DocumentId;
                    if (attachmentId.HasValue)
                        oldDocToDelete = attachmentId;
                }

                if (m.WorkSumId > 0)
                {
                    var db = await _context.PersonWorkSummaries.FirstOrDefaultAsync(x => x.WorkSumId == m.WorkSumId);
                    if (db == null) return Json(new { ok = false, message = "Không tìm thấy." });
                    db.FromDate = m.FromDate?.Date;
                    db.ToDate = m.ToDate?.Date;
                    db.ChucDanh = m.ChucDanh;
                    db.CongTacChuyenTrach = m.CongTacChuyenTrach;
                    db.DonVi = m.DonVi;
                    db.AttachmentId = newDocId;
                }
                else
                {
                    m.FromDate = m.FromDate?.Date;
                    m.ToDate = m.ToDate?.Date;
                    m.AttachmentId = newDocId;
                    _context.PersonWorkSummaries.Add(m);
                }
                await _context.SaveChangesAsync();

                // Xóa file cũ nếu có
                if (oldDocToDelete.HasValue)
                {
                    var d = await _context.Documents.FirstOrDefaultAsync(x => x.DocumentId == oldDocToDelete.Value);
                    if (d != null)
                    {
                        var phys = Path.Combine(_env.WebRootPath, d.FilePath.TrimStart('\\', '/').Replace('/', Path.DirectorySeparatorChar));
                        if (System.IO.File.Exists(phys)) System.IO.File.Delete(phys);
                        _context.Documents.Remove(d);
                        await _context.SaveChangesAsync();
                    }
                }

                return Json(new { ok = true });
            }
            catch (Exception ex)
            {
                return Json(new { ok = false, message = "Không lưu được (DB).", detail = ex.GetBaseException().Message });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> WorkSummaryDelete(long id)
        {
            var row = await _context.PersonWorkSummaries.FirstOrDefaultAsync(x => x.WorkSumId == id);
            if (row == null) return Json(new { ok = false, message = "Không tìm thấy." });

            var docId = row.AttachmentId;
            _context.PersonWorkSummaries.Remove(row);
            try
            {
                await _context.SaveChangesAsync();
                if (docId.HasValue) await DeleteDocumentAsync(docId.Value);
                return Json(new { ok = true });
            }
            catch (Exception ex)
            {
                return Json(new { ok = false, message = "Không xoá được (DB).", detail = ex.GetBaseException().Message });
            }
        }
        #endregion

        #region WarInva
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> WarInvalidAdd(int idcbcs, int refItemId, string? note)
        {
            _context.PersonWarInvalids.Add(new PersonWarInvalid { IDCBCS = idcbcs, RefItemId = refItemId, Note = note });
            try { await _context.SaveChangesAsync(); return Json(new { ok = true }); }
            catch (Exception ex) { return Json(new { ok = false, message = "Không lưu được (DB).", detail = ex.GetBaseException().Message }); }
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> WarInvalidDelete(long id)
        {
            var r = await _context.PersonWarInvalids.FindAsync(id);
            if (r == null) return Json(new { ok = false, message = "Không tìm thấy." });
            _context.PersonWarInvalids.Remove(r);
            try { await _context.SaveChangesAsync(); return Json(new { ok = true }); }
            catch (Exception ex) { return Json(new { ok = false, message = "Không xoá được (DB).", detail = ex.GetBaseException().Message }); }
        }
        #endregion

        #region PolicyFamily
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> PolicyFamilyAdd(int idcbcs, int refItemId, string? note)
        {
            _context.PersonPolicyFamilies.Add(new PersonPolicyFamily { IDCBCS = idcbcs, RefItemId = refItemId, Note = note });
            try { await _context.SaveChangesAsync(); return Json(new { ok = true }); }
            catch (Exception ex) { return Json(new { ok = false, message = "Không lưu được (DB).", detail = ex.GetBaseException().Message }); }
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> PolicyFamilyDelete(long id)
        {
            var r = await _context.PersonPolicyFamilies.FindAsync(id);
            if (r == null) return Json(new { ok = false, message = "Không tìm thấy." });
            _context.PersonPolicyFamilies.Remove(r);
            try { await _context.SaveChangesAsync(); return Json(new { ok = true }); }
            catch (Exception ex) { return Json(new { ok = false, message = "Không xoá được (DB).", detail = ex.GetBaseException().Message }); }
        }
        #endregion

    }
}
