using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NVCBManagement.Models
{
    [Table("TINHTRANGHOSO")]
    public class Tinhtranghoso
    {
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("IDTINHTRANG")]
        [Key]
        public int IDTINHTRANG { get; set; }

        [Column("TINHTRANG")]
        [Required(ErrorMessage = "Tên tình trạng hồ sơ không được để trống.")]
        public string TINHTRANG { get; set; } = default!;
    }
}
