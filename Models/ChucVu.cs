using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NVCBManagement.Models
{
    [Table("CHUCVU")]
    public class ChucVu
    {
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("IDCHUCVU")]
        [Key]
        public int IDCHUCVU { get; set; }

        [Column("TENCHUCVU")]
        [Required(ErrorMessage = "Tên chức vụ không được để trống.")]
        public string TENCHUCVU { get; set; } = default!;

        public ICollection<CBCS>? CBCSs { get; set; }
    }
}
