using Microsoft.AspNetCore.Mvc.Rendering;

namespace NVCBManagement.Models
{
    public class HomeSummaryItemVM
    {
        public int IDCBCS { get; set; }
        public int IDDOI { get; set; }
        public int IDCHUCVU { get; set; }
        public string Hoten { get; set; } = "";
        public string? TenDoi { get; set; }
        public string? TenChucVu { get; set; }
        // Link mã hoá để mở ResumeModal
        public string? Code { get; set; }
    }

    public class HomeSummaryFilterVM
    {
        // Lọc cơ bản
        public string? q { get; set; }
        public int? DoiId { get; set; }
        public int? ChucVuId { get; set; }

        // Lọc nâng cao (yêu cầu)
        public int? DaoTaoKTNVId { get; set; }        // map PersonCore.KtnvId
        public string? NghiepVuCA { get; set; }        // map PersonCore.ChuyenMon (text)
        public int? QuyHoachId { get; set; }          // map PersonCore.QuyHoachId
        public int? KetLuanChinhTriId { get; set; }   // map PersonCore.KetLuanChinhTriId
        public string? ChuyenNganh { get; set; }      // map PersonTraining.ChuyenNganh (text)

        // Phân trang
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 15;
        public int Total { get; set; }
        public int TotalPages => (int)Math.Ceiling(Total / (double)PageSize);

        // Dữ liệu dropdown
        public IEnumerable<SelectListItem> DoiList { get; set; } = [];
        public IEnumerable<SelectListItem> ChucVuList { get; set; } = [];

        public IEnumerable<SelectListItem> DaoTaoKTNVList { get; set; } = Enumerable.Empty<SelectListItem>();
        public IEnumerable<SelectListItem> QuyHoachList { get; set; } = Enumerable.Empty<SelectListItem>();
        public IEnumerable<SelectListItem> KetLuanChinhTriList { get; set; } = Enumerable.Empty<SelectListItem>();

        // Kết quả
        public List<HomeSummaryItemVM> Items { get; set; } = new();
    }
    
}
