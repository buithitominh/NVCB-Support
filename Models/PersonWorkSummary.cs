using System.ComponentModel.DataAnnotations.Schema;

namespace NVCBManagement.Models
{
    public class PersonWorkSummary
    {
        public long WorkSumId { get; set; }
        public int IDCBCS { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string? ChucDanh { get; set; }
        public string? CongTacChuyenTrach { get; set; }
        public string? DonVi { get; set; }
        public string? GhiChu { get; set; }
        public CBCS? CBCS { get; set; }
        public Guid? AttachmentId { get; set; }
        [NotMapped] public string? AttachUrl { get; set; }

    }
}
