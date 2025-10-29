using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace NVCBManagement.Models
{
    // Bảng lịch sử bậc hàm/hệ số
    [Table("PersonRankHistory")]  // đúng tên bảng trong DB
    public class PersonRankHistory
    {
        [Key] public long RankHisId { get; set; }

        // CHỈ GIỮ CỘT SCALAR – không navigation để EF khỏi sinh shadow-FK
        public int IDCBCS { get; set; }         // FK -> CBCS.IDCBCS
        public int BacHamId { get; set; }       // FK -> RefItem (Bậc hàm)
        public int HeSoLuongId { get; set; }    // FK -> RefItem (Hệ số)

        public DateTime EffectiveDate { get; set; }
        public string? GhiChu { get; set; }
        public Guid? AttachmentId { get; set; }
    }
}
