using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NVCBManagement.Models
{
    [Table("TUHOSO")]
    public class TuHS
    {
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("IDTUHOSO")]
        [Key]
        public int IDTUHOSO { get; set; }


        [Column("TENTUHS")]
        [Required(ErrorMessage = "Tên từ hồ sơ không được để trống.")]
        public string TENTUHS { get; set; } = default!;

    }
}
