using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace NVCBManagement.Models
{
    public class RefItem
    {
        [Key]
        public int RefItemId { get; set; }

        [Required, MaxLength(50)]
        public string CategoryCode { get; set; } = null!;

        [ForeignKey(nameof(CategoryCode))]
        public RefCategory? Category { get; set; }

        [Required, MaxLength(200)]
        public string Name { get; set; } = null!;

        public bool IsActive { get; set; } = true;
    }
}
