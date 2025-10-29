using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.Rendering;
using X.PagedList;

namespace NVCBManagement.Models
{
    [Table("CBCS")]
    public class CBCS
    {
        [Key]
        [Column("IDCBCS")]
        public int IDCBCS { get; set; }

        [Column("IDDOI")]
        public int IDDOI { get; set; }

        [Column("IDCHUCVU")]
        public int IDCHUCVU { get; set; }
        
        [Column("HOTEN")]
        public required string Hoten { get; set; }

        public Doi? DOI { get; set; }
        public ChucVu? CHUCVU { get; set; }

        public ICollection<HSNV> HSNV { get; set; } = new List<HSNV>();              // THÊM
        public ICollection<HSNVDetails> HSNVDetails { get; set; } = new List<HSNVDetails>(); // THÊM

        public string? SoHieuCAND { get; set; }
        public string? TenKhac { get; set; }
        public DateTime? NgaySinh { get; set; }
        public string? NoiSinh { get; set; }
        public string? QueQuan { get; set; }
        public string? NoiOHienNay { get; set; }

        public int? DanTocId { get; set; }
        public int? TonGiaoId { get; set; }
        public int? TPXuatThanId { get; set; }
        public int? HocVanId { get; set; }
        public int? NghiepVuCAId { get; set; }
        public int? ChuyenMonId { get; set; }
        public int? LyLuanCTId { get; set; }
        public int? NgoaiNguId { get; set; }

        public DateTime? VaoDoanDate { get; set; }
        public DateTime? NgayTuyenDung { get; set; }
        public string? CoQuanTuyen { get; set; }
        public DateTime? NgayVaoCAND { get; set; }
        public string? DonViTuyen { get; set; }
        public DateTime? NgayVaoDang { get; set; }
        public string? ToChucKetNap { get; set; }
    }

    public class CBCSIndexVM
    {
        // dữ liệu hiển thị
        public IPagedList<CBCS> Items { get; set; } = new StaticPagedList<CBCS>(Enumerable.Empty<CBCS>(), 1, 10, 0);

        // bộ lọc
        public int? DoiId { get; set; }
        public int? ChucVuId { get; set; }
        public string? Search { get; set; }

        // dữ liệu cho dropdown
        public IEnumerable<SelectListItem> Dois { get; set; } = new List<SelectListItem>();
        public IEnumerable<SelectListItem> ChucVus { get; set; } = new List<SelectListItem>();

        // phân trang
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 15;
    }

    public class CBCSFormVM
    {
        public int IDCBCS { get; set; } // 0 = create

        [Required(ErrorMessage = "Họ tên bắt buộc")]
        public string Hoten { get; set; } = null!;

        [Required]
        public int IDDOI { get; set; }

        [Required]
        public int IDCHUCVU { get; set; }
    }

    public class CbcsListItemVM
    {
        public int IDCBCS { get; set; }
        public string Hoten { get; set; } = "";
        public string? TenDoi { get; set; }
        public string? TenChucVu { get; set; }
        public int IDDOI { get; set; }
        public int IDCHUCVU { get; set; }
        public string? Code { get; set; }

        public List<PageLinkVM>? Pages { get; set; }
    }

    public class PageLinkVM
    {
        public int Number { get; set; }
        public string? Code { get; set; }
    }

    public class TochuCBIndexVM
    {
        public string? q { get; set; }
        public int? DoiId { get; set; }
        public int? ChucVuId { get; set; }
        public List<CbcsListItemVM> Items { get; set; } = new();
        public IEnumerable<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem> DoiList { get; set; } = [];
        public IEnumerable<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem> ChucVuList { get; set; } = [];

        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public int Total { get; set; }
        public int TotalPages => (int)Math.Ceiling(Total / (double)PageSize);

    }

    public class SummarySection_Unit
    {
        public long UnitHisId { get; set; }
        public string? DonVi { get; set; }
        public string? ChucVu { get; set; }
        public DateTime FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string? GhiChu { get; set; }
    }

    public class SummarySection_Rank
    {
        public long RankHisId { get; set; }
        public string BacHam { get; set; } = "";
        public string HeSoLuong { get; set; } = "";
        public DateTime EffectiveDate { get; set; }
        public string? GhiChu { get; set; }
    }

    public class SummarySection_Training
    {
        public long TrainingId { get; set; }
        public DateTime FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string? TrinhDo { get; set; }
        public string? HinhThuc { get; set; }
        public string? Truong { get; set; }
        public Guid? DegreeDocId { get; set; }
        public string? FileName { get; set; }
        public string? FilePath { get; set; }
        public string? GhiChu { get; set; }
    }

    public class TochuCBSummaryVM
    {
        public int IDCBCS { get; set; }
        public string? Hoten { get; set; }
        public string? SoHieuCAND { get; set; }

        // Thông tin cơ bản (PersonCore)
        public DateTime? NgaySinh { get; set; }
        public string? DanToc { get; set; }
        public string? NoiSinh { get; set; }
        public string? QueQuan { get; set; }
        public string? NoiOHienNay { get; set; }
        public string? TonGiao { get; set; }
        public string? HocVan { get; set; }
        public string? NghiepVuCA { get; set; }
        public string? ChuyenMon { get; set; }
        public string? LyLuanCT { get; set; }
        public string? NgoaiNgu { get; set; }

        public DateTime? NgayVaoDangDuBi { get; set; }
        public DateTime? NgayVaoDangChinhThuc { get; set; }
        public DateTime? NgayVaoNganh { get; set; }
        public string? DonViTuyen { get; set; }
        public string? DaoTaoKTNV { get; set; }
        public string? KetLuanChinhTri { get; set; }
        public string? QuyHoach { get; set; }
        public string? SoCanCuoc { get; set; }
        public string? DienThoai { get; set; }
        public string? DangDaoTao { get; set; }

        // ===== Các trường bạn vừa thêm vào Summary =====
        public string? TenGoiKhac { get; set; }
        public string? ThanhPhanGiaDinh { get; set; }  // lấy text từ RefItems
        public string? NgheNghiepTruocKhiVaoCA { get; set; }

        public DateTime? VaoDoanDate { get; set; }
        public string? NoiKetNapDoan { get; set; }

        public string? ToChucKetNap { get; set; }      // tổ chức Đảng kết nạp (text)
        public string? CongTacChinh { get; set; }      // lấy text từ RefItems

        public string? SucKhoe { get; set; }
        public string? CanNang { get; set; }
        public string? BenhManTinh { get; set; }

        // ===== Mục 15
        public List<UnitRowVM> UnitRows { get; set; } = new();

        public List<WorkSummaryRow> WorkSummary { get; set; } = new();

        // ===== Mục 19
        public List<RankRowVM> RankRows { get; set; } = new();

        // ===== Mục 25
        public List<TrainingRowVM> TrainingRows { get; set; } = new();

        public List<RewardRow> RewardRows { get; set; } = new();
        
        public List<DisciplineRow> DisciplineRows { get; set; } = new();
        
        public List<FamilyRow> FamilyRows { get; set; } = new();

        public List<PersonWorkSummary> PersonworkSummaries { get; set; } = new();

        // Multi-select hiển thị dạng danh sách tên
        public List<string> ThuongBinhLoai { get; set; } = new();
        public List<string> GiaDinhChinhSach { get; set; } = new();

        public class PersonReward
        {
            public long RewardId { get; set; }
            public int IDCBCS { get; set; }
            public DateTime? ThoiGian { get; set; }
            public string? HinhThuc { get; set; }
            public string? CapKhenThuong { get; set; }
            public string? GhiChu { get; set; }
        }

        public class PersonDiscipline
        {
            public long DisciplineId { get; set; }
            public int IDCBCS { get; set; }
            public DateTime? ThoiGian { get; set; }
            public string? HinhThuc { get; set; }
            public string? NoiDung { get; set; }
            public string? CapQuyetDinh { get; set; }
            public string? GhiChu { get; set; }
        }

        public class PersonFamily
        {
            public long FamilyId { get; set; }
            public int IDCBCS { get; set; }
            public string QuanHe { get; set; } = "";
            public string HoTen { get; set; } = "";
            public int? NamSinh { get; set; }
            public string? NgheNghiep { get; set; }
            public string? GhiChu { get; set; }
        }

        public class PersonWarInvalid
        {
            public long WarInvalidId { get; set; }
            public int IDCBCS { get; set; }
            public int RefItemId { get; set; }
            public string? Note { get; set; }
        }

        public class PersonPolicyFamily
        {
            public long PolicyFamId { get; set; }
            public int IDCBCS { get; set; }
            public int RefItemId { get; set; }
            public string? Note { get; set; }
        }

        public class WorkSummaryRow
        {
            public long WorkSumId { get; set; }
            public DateTime? TuNgay { get; set; }
            public DateTime? DenNgay { get; set; }
            public string? ChucDanh { get; set; }
            public string? CongTacChuyenTrach { get; set; }
            public string? DonVi { get; set; }
            public string? GhiChu { get; set; }
            public Guid? AttachmentId { get; set; }
            [NotMapped] public string? AttachUrl { get; set; }
        }

        // ===== Mục 15
        public class UnitRowVM
        {
            public long UnitHisId { get; set; }
            public int? IDDOI { get; set; }
            public int? IDCHUCVU { get; set; }
            public int? IDDONVI { get; set; }          // nếu khác null là đơn vị ngoài
            public string? TenDoiOrDonVi { get; set; } // Đội (nội bộ) hoặc Đơn vị ngoài
            public string? TenChucVu { get; set; }
            public DateTime? TuNgay { get; set; }
            public DateTime? DenNgay { get; set; }
            public string? GhiChu { get; set; }
        }

        // ===== Mục 19
        public class RankRowVM
        {
            public long TrainingId { get; set; }
            public long RankHisId { get; set; }
            public int BacHamId { get; set; }
            public int? HeSoLuongId { get; set; }
            public string? BacHam { get; set; }
            public string? HeSoLuong { get; set; }
            public DateTime? NgayHieuLuc { get; set; }
            public string? GhiChu { get; set; }
            public Guid? AttachmentId { get; set; }
            [NotMapped] public string? AttachUrl { get; set; }

        }

        // ===== Mục 25
        public class TrainingRowVM
        {
            public long TrainingId { get; set; }
            public DateTime? TuNgay { get; set; }
            public DateTime? DenNgay { get; set; }
            public string? TrinhDo { get; set; }
            public string? HinhThuc { get; set; }
            public string? Truong { get; set; }
            public string? BangCapFileName { get; set; }
            public string? BangCapUrl { get; set; }
            public string? ChuyenNganh { get; set; }
        }

        public class RewardRow
        {
            public long Id { get; set; }
            public DateTime? ThoiGian { get; set; }
            public string? HinhThuc { get; set; }
            public string? CapKhenThuong { get; set; }
            public Guid? AttachmentId { get; set; }
            [NotMapped] public string? AttachUrl { get; set; }

        }

        public class DisciplineRow
        {
            public long Id { get; set; }
            public DateTime? ThoiGian { get; set; }
            public string? HinhThuc { get; set; }
            public string? NoiDung { get; set; }
            public string? CapQuyetDinh { get; set; }
            public Guid? AttachmentId { get; set; }
            [NotMapped] public string? AttachUrl { get; set; }
        }

        public class FamilyRow
        {
            public long Id { get; set; }
            public string QuanHe { get; set; } = "";
            public string HoTen { get; set; } = "";
            public int? NamSinh { get; set; }
            public string? NgheNghiep { get; set; }
        }

        

    }

    public class StatsVM
    {
        [DataType(DataType.Date)] public DateTime From { get; set; }
        [DataType(DataType.Date)] public DateTime To { get; set; }

        public int SoLanDieuChuyenDonVi { get; set; }
        public int SoLanThayDoiBacHam { get; set; }
        public int SoKhoaDaoTao { get; set; }
    }


}
