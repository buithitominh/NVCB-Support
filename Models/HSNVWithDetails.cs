namespace NVCBManagement.Models
{
    public class HSNVWithDetails
    {
        public HSNV HSNV { get; set; } = null!;
        public List<HSNVDetails> Details { get; set; } = new();
        public HSNVDetails? Tap1 => Details.FirstOrDefault(d => d.TAP == 1);
    }
}
