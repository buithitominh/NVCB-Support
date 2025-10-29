using System.ComponentModel.DataAnnotations;

namespace NVCBManagement.Models
{
    public class Document
    {
        [Key]
        public Guid DocumentId { get; set; }
        public string FileName { get; set; } = null!;
        public string FilePath { get; set; } = null!;
        public string? ContentType { get; set; }
        public DateTime UploadedAt { get; set; }
        public int? UploadedBy { get; set; }   // IDCBCS hoặc UserId tuỳ hệ thống
    }
}
