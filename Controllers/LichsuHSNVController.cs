using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NVCBManagement.Common;
using X.PagedList.EF;

namespace NVCBManagement.Controllers
{
    [Authorize]
    public class LichsuHSNVController : Controller
    {
        private readonly AppDbContext _context;
        public LichsuHSNVController(AppDbContext context)
        {
            _context = context;
        }
        // GET: LichsuHSNVController
        public async Task<ActionResult> Index(int? page)
        {
            int pageSize = 10;              // số bản ghi mỗi trang
            int pageNumber = page ?? 1;     // trang hiện tại

            // get list of lichsuHSNVs from the database with LINQ sodk = 0 and tap = 0
            var lichsuHSNVs = _context.lichsuHSNVs.Where(ls => ls.SoDK == 0 && ls.Tap == 0)
                .OrderByDescending(ls => ls.Ngay);

            var pagedList = await lichsuHSNVs.ToPagedListAsync(pageNumber, pageSize);

            return View(pagedList);
        }

    }
}
