using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace NVCBManagement.Models
{
    [Table("DONVI")]
    public class Donvi
    {
        [Key] public int IDDONVI { get; set; }
        [Required, MaxLength(200)] public string TenDonVi { get; set; } = null!;
        public bool IsActive { get; set; } = true;
    }
}
