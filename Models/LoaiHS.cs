using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NVCBManagement.Models
{
    [Table("LOAIHS")]
    public class LoaiHS
    {
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("IDLOAIHS")]
        public int IDLOAIHS { get; set; }

        [Column("TENLOAI")]
        [Required(ErrorMessage = "Tên loại hồ sơ không được để trống.")]
        public string TENLOAI { get; set; } = default!;
        
    }
}
