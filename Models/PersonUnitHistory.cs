using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NVCBManagement.Models
{
    [Table("PersonUnitHistory")]
    public class PersonUnitHistory
    {
        [Key] public long UnitHisId { get; set; }
        public int IDCBCS { get; set; }
        public int? IDDOI { get; set; }
        public int? IDCHUCVU { get; set; }
        public int? IDDONVI { get; set; }
        public DateTime FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string? GhiChu { get; set; }
    }
}
