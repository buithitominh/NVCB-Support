using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NVCBManagement.Models
{
    [Table("PersonTraining")]
    public class PersonTraining
    {
        [Key] public long TrainingId { get; set; }
        public int IDCBCS { get; set; }
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public string? ChuyenNganh { get; set; }
        public int? TrinhDoId { get; set; }
        public int? HinhThucId { get; set; }
        public int? TruongId { get; set; }
        public Guid? DegreeDocId { get; set; }
        public string? GhiChu { get; set; }
    }
}
