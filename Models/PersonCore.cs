using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NVCBManagement.Models
{
    [Table("PersonCore")]
    public class PersonCore
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.None)]
        public int IDCBCS { get; set; }

        // ===== Thông tin cá nhân =====
        public DateTime? NgaySinh { get; set; }

        [MaxLength(200)] public string? DanToc { get; set; }
        [MaxLength(500)] public string? NoiSinh { get; set; }
        [MaxLength(500)] public string? QueQuan { get; set; }
        [MaxLength(500)] public string? NoiO { get; set; }
        [MaxLength(200)] public string? TonGiao { get; set; }

        // ===== Trình độ/chuyên môn =====
        [MaxLength(200)] public string? HocVan { get; set; }
        [MaxLength(200)] public string? NghiepVuCA { get; set; }
        [MaxLength(200)] public string? ChuyenMon { get; set; }
        [MaxLength(200)] public string? LyLuanCT { get; set; }
        [MaxLength(200)] public string? NgoaiNgu { get; set; }

        [Column(TypeName = "date")]
        public DateTime? NgayVaoDangDuBi { get; set; }

        [Column(TypeName = "date")]
        public DateTime? NgayVaoDangChinhThuc { get; set; }

        [Column(TypeName = "date")]
        public DateTime? NgayVaoNganh { get; set; }

        [StringLength(200)]
        public string? DonViTuyen { get; set; }

        // Tham chiếu RefItems
        public int? KtnvId { get; set; }
        public int? KetLuanChinhTriId { get; set; }
        public int? QuyHoachId { get; set; }
        public int? DangDaoTaoId { get; set; }

        [StringLength(20)]
        public string? SoCanCuoc { get; set; }

        [StringLength(20)]
        public string? DienThoai { get; set; }

        public string? TenGoiKhac { get; set; }
        public int? ThanhPhanGiaDinhId { get; set; }   // RefItems
        public string? NgheNghiepTruocCA { get; set; }

        public DateTime? VaoDoanNgay { get; set; }
        public string? VaoDoanNoi { get; set; }
        public string? ToChucDangKetNap { get; set; }

        public int? CongTacChinhId { get; set; }       // RefItems

        public string? SucKhoe { get; set; }
        public string? CanNang { get; set; }
        public string? BenhManTinh { get; set; }
    }

    public class PersonReward
    {
        public long RewardId { get; set; }
        public int IDCBCS { get; set; }
        public DateTime? ThoiGian { get; set; }
        public string? HinhThuc { get; set; }
        public string? CapKhenThuong { get; set; }
        public string? GhiChu { get; set; }
        public Guid? AttachmentId { get; set; }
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
        public Guid? AttachmentId { get; set; }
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

        public CBCS? CBCS { get; set; }
        public RefItem? RefItem { get; set; }
    }

    public class PersonPolicyFamily
    {
        public long PolicyFamId { get; set; }
        public int IDCBCS { get; set; }
        public int RefItemId { get; set; }
        public string? Note { get; set; }
        public CBCS? CBCS { get; set; }
        public RefItem? RefItem { get; set; }
    }


}
