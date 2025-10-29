using NVCBManagement.Models;

namespace NVCBManagement.Common
{
    public class LichuHSNVService
    {
        private readonly AppDbContext _context;
        public LichuHSNVService(AppDbContext context)
        {
            _context = context;
        }

        public void GhiLichSuHSNV(int sodk, int tap, string noiDung)
        {
            var log = new LichsuHSNV
            {
                SoDK = sodk,
                Tap = tap,
                Ngay = DateTime.Now,
                Lichsu = noiDung
            };

            _context.lichsuHSNVs.Add(log);
            _context.SaveChanges();
        }

        public void Ghilichsu(string noidung)
        {
            var log = new LichsuHSNV
            {
                SoDK = 0, // Assuming SoDK and Tap are not used here
                Tap = 0,
                Ngay = DateTime.Now,
                Lichsu = noidung
            };
            _context.lichsuHSNVs.Add(log);
            _context.SaveChanges();
        }
    }
}
