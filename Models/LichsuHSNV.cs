using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NVCBManagement.Models
{
    [Table("LICHSUHSNV")]
    public class LichsuHSNV
    {
        [Key]
        [Column("IDLICHSU")]
        public int IdLichsu { get; set; }

        [Column("SODK")]
        public int SoDK { get; set; } 

        [Column("TAP")]
        public int Tap { get; set; }

        [Column("NGAY")]
        public DateTime Ngay { get; set; }

        [Column("LICHSU")]
        public string Lichsu { get; set; } = null!;

    }
}
