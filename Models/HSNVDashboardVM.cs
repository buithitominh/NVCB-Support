using Microsoft.AspNetCore.Mvc.Rendering;

namespace NVCBManagement.Models
{
    public class HSNVIndexRowVM
    {
        public int SODK { get; set; }
        public int NAMDK { get; set; }
        public string TenLoai { get; set; } = "";
        public DateTime NGAYLAP { get; set; }
        public string CanBo { get; set; } = "";
        public string Doi { get; set; } = "";
        public string NoiDung { get; set; } = "";
        public int SoTap { get; set; }
    }

    public class HSNVIndexVM
    {
        public List<HSNVIndexRowVM> Items { get; set; } = new();
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int Total { get; set; }
        public int TotalPages => (int)Math.Ceiling((double)Total / Math.Max(1, PageSize));

        public string? q { get; set; }
        public int? DoiId { get; set; }
        public int? LoaiId { get; set; }

        public IEnumerable<SelectListItem> DoiList { get; set; } = Enumerable.Empty<SelectListItem>();
        public IEnumerable<SelectListItem> LoaiList { get; set; } = Enumerable.Empty<SelectListItem>();

        public IEnumerable<SelectListItem> TinhtrangList { get; set; } = new List<SelectListItem>() { };
    }

    // ===== Dashboard (mới) =====

    // Đếm theo Đội (vùng 1)
    public class DoiCountVM
    {
        public int IDDOI { get; set; }
        public string TenDoi { get; set; } = "—";
        public int Count { get; set; }
    }

    // Số lượng theo Loại
    public class LoaiQtyVM
    {
        public int? IDLOAIHS { get; set; }
        public string TenLoai { get; set; } = "—";
        public int TongSo { get; set; }
        public int HienHanh { get; set; } // nếu cần biểu đồ stacked
    }

    // Bảng chéo Đội x Loại (vùng 2)
    public class DoiLoaiBreakdownVM
    {
        public int IDDOI { get; set; }
        public string TenDoi { get; set; } = "—";
        public List<LoaiQtyVM> LoaiCounts { get; set; } = new(); // luôn đủ các loại, thiếu = 0
    }

    // Vùng 1: IDLOAIHS = 1
    public class Box1VM
    {
        public int TongSo { get; set; }
        public int HienHanh { get; set; }                       // có ≥1 tập NGAYKETTHUC==null && SOLUU==null
        public int KetThuc => TongSo - HienHanh;
        public List<DoiCountVM> DoiCounts { get; set; } = new();// Đội 1..n: xx hồ sơ (tổng)
    }

    // Vùng 2: IDLOAIHS != 1
    public class Box2VM
    {
        public List<LoaiQtyVM> LoaiList { get; set; } = new();        // từng loại, thiếu = 0
        public List<DoiLoaiBreakdownVM> ByDoi { get; set; } = new();   // bảng chéo Đội x Loại

        public int TongSo => LoaiList.Sum(x => x.TongSo);
        public int HienHanh => LoaiList.Sum(x => x.HienHanh);
    }

    // Root model cho Home/Index
    public class DashboardVM
    {
        public Box1VM Box1 { get; set; } = new();
        public Box2VM Box2 { get; set; } = new();

        // dữ liệu đưa cho chart
        public string[] Chart1Labels => new[] { "Hiện hành", "Kết thúc" };
        public int[] Chart1Data => new[] { Box1.HienHanh, Box1.KetThuc };

        public string[] Chart2Labels => Box2.LoaiList.Select(l => l.TenLoai).ToArray();
        public int[] Chart2Totals => Box2.LoaiList.Select(l => l.TongSo).ToArray();
    }

    public class ThongKeLoaiRowVM
    {
        public int IdLoai { get; set; }
        public string TenLoai { get; set; } = "";

        public int HienCo { get; set; }     // tồn đầu kỳ = hiện hành cuối tháng trước
        public int MoMoi { get; set; }      // trong tháng
        public int KetThuc { get; set; }    // trong tháng
        public int TangGiam { get; set; }   // hiện hành cuối tháng - hiện hành cuối tháng trước
        public int HienHanh { get; set; }   // hiện hành cuối tháng
    }

    public class ThongKeLoaiVM
    {
        public DateTime MonthStart { get; set; }
        public DateTime MonthEnd { get; set; }
        public DateTime PrevMonthEnd { get; set; }
        public List<ThongKeLoaiRowVM> Rows { get; set; } = new();

        public int TotalHienCo => Rows.Sum(r => r.HienCo);
        public int TotalMoMoi => Rows.Sum(r => r.MoMoi);
        public int TotalKetThuc => Rows.Sum(r => r.KetThuc);
        public int TotalTangGiam => Rows.Sum(r => r.TangGiam);
        public int TotalHienHanh => Rows.Sum(r => r.HienHanh);
    }
}
