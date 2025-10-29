using System.ComponentModel.DataAnnotations;

namespace NVCBManagement.Models
{
    public class RefCategory
    {
        [Key]
        public string CategoryCode { get; set; } = null!;
        [Required]
        public string Name { get; set; } = null!;

        public ICollection<RefItem> Items { get; set; } = new List<RefItem>();
    }
}
