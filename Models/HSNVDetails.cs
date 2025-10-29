using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NVCBManagement.Models
{
    [Table("HSNVDetails")]
    public class HSNVDetails
    {
        [Column("SODK")]
        public int SODK { get; set; }

        [Column("NAMDK")]
        public int NAMDK { get; set; }

        [Column("TAP")]
        // Prefill mặc định = 1 cho bản ghi đầu tiên
        public int TAP { get; set; } = 1;

        [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy}", ApplyFormatInEditMode = false)]
        [Column("NGAYLAP")]
        public DateTime? NGAYLAP { get; set; }

        [Column("SOLUU")]
        public int? SOLUU { get; set; }

        [Column("NAMLUU")]
        public int? NAMLUU { get; set; }

        [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy}", ApplyFormatInEditMode = false)]
        [Column("NGAYKETTHUC")]
        public DateTime? NGAYKETTHUC { get; set; }

        [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy}", ApplyFormatInEditMode = false)]
        [Column("NGAYNOPLUU")]
        public DateTime? NGAYNOPLUU { get; set; }

        [Column("IDCBCS")]
        public int? IDCBCS { get; set; }

        [Column("NOIDUNG")]
        public string? NOIDUNG { get; set; }

        [Column("IDDOI")]
        public int? IDDOI { get; set; }

        [Column("IDTINHTRANG")]
        public int? IDTINHTRANG { get; set; } = 1;

        // Navigation ngược
        [ForeignKey(nameof(SODK))]
        public HSNV? HSNV { get; set; } = null;

        [ForeignKey(nameof(IDCBCS))]
        public CBCS? CBCS { get; set; }

        [ForeignKey(nameof(IDDOI))]
        public Doi? DOI { get; set; }

        [ForeignKey(nameof(IDTINHTRANG))]
        public Tinhtranghoso? TinhtrangHS { get; set; }
    }
}
