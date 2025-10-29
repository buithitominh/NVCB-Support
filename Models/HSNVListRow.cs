namespace NVCBManagement.Models
{
    public class HSNVListRow
    {
        public int SODK { get; set; }
        public int NAMDK { get; set; }
        public DateTime NGAYLAP { get; set; }
        public string Loai { get; set; } = "";
        public string CBCS { get; set; } = "";
        public string DOI { get; set; } = "";
        public string? NOIDUNG { get; set; }
        public int TapCount { get; set; }
    }
}
