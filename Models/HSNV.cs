                                   using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NVCBManagement.Models
{
    [Table("HSNV")]
    public class HSNV
    {
        [Key]
        [Column("SODK")]
        [Range(1, int.MaxValue)]
        public int SODK { get; set; }

        [Column("NAMDK")]
        [Range(1900, 3000)]
        public int NAMDK { get; set; }

        [DisplayFormat(DataFormatString = "{0:dd/MM/yyyy}", ApplyFormatInEditMode = false)]
        [Column("NGAYLAP")]
        public DateTime NGAYLAP { get; set; }

        [Column("IDCBCS")]
        public int IDCBCS { get; set; }
        [Column("NOIDUNG")]
        public string? NOIDUNG { get; set; }
        [Column("IDDOI")]
        public int IDDOI { get; set; }

        [Column("IDLOAIHS")]
        public int? IDLOAIHS { get; set; }

        public ICollection<HSNVDetails> Details { get; set; } = new List<HSNVDetails>();

        [ForeignKey(nameof(IDCBCS))]
        public CBCS? CBCS { get; set; }

        [ForeignKey(nameof(IDDOI))]
        public Doi? DOI { get; set; }

        [ForeignKey(nameof(IDLOAIHS))]
        public LoaiHS? LoaiHS { get; set; }
    }
}
