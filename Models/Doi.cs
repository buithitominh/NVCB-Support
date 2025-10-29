using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace NVCBManagement.Models
{
    [Table("Doi")]
    public class Doi
    {
        [Required]
        [Key]
        [Column("IDDOI")]
        public int IDDOI { get; set; }

        [Required]
        [Column("TENDOI")]
        [MaxLength(50)]
        public string TenDoi { get; set; } = null!;

        public ICollection<CBCS>? CBCS { get; set; } = new List<CBCS>();

        public ICollection<HSNV> HSNV { get; set; } = new List<HSNV>();   
        // THÊM
        public ICollection<HSNVDetails> HSNVDetails { get; set; } = new List<HSNVDetails>(); // THÊM

    }
}
