namespace NVCBManagement.Models
{
    public class UrlMapping
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Code { get; set; } = null!;
        public string RealPath { get; set; } = null!;
        public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
        public DateTimeOffset? ExpiresAt { get; set; }
        public bool IsActive { get; set; } = true;
        public int Clicks { get; set; }
        public string? CreatedBy { get; set; }
    }
}
