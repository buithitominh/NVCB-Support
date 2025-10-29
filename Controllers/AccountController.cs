using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using NVCBManagement.Common;
using NVCBManagement.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Cryptography.KeyDerivation;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using NVCBManagement.Services;

namespace NVCBManagement.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AccountController : Controller
    {
        private readonly AppDbContext _context;
        private readonly PasswordHasher<UserLogin> _hasher;

        private readonly IUrlMappingService _mapping;
        // Helper: chỉ nhận URL local
        public AccountController(AppDbContext context, IUrlMappingService mapping)
        {
            _context = context;
            _hasher = new PasswordHasher<UserLogin>();
            _mapping = mapping;
        }

        // GET: UserLogin
        public async Task<IActionResult> Index()
        {
            var users = await _context.UserLogins.AsNoTracking().ToListAsync();
            return View(users);
        }

        // GET: mở modal create
        [HttpGet]
        public IActionResult CreateModal()
        {
            var vm = new UserLoginFormVM { IsEdit = false };
            return PartialView("UserLoginModal", vm);
        }

        // GET: mở modal edit
        [HttpGet]
        public async Task<IActionResult> EditModal(string id)
        {
            var user = await _context.UserLogins.FindAsync(id);
            if (user == null) return NotFound();

            var vm = new UserLoginFormVM
            {
                Username = user.Username,
                Permission = user.Permission,
                IsEdit = true
            };
            return PartialView("UserLoginModal", vm);
        }

        // POST: lưu create/edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(UserLoginFormVM vm)
        {
            if (!ModelState.IsValid)
            {
                var html = await this.RenderViewAsync("UserLoginModal", vm, true);
                return Json(new { ok = false, html });
            }

            if (!vm.IsEdit) // create
            {
                if (await _context.UserLogins.AnyAsync(x => x.Username == vm.Username))
                {
                    ModelState.AddModelError("Username", "Tài khoản đã tồn tại.");
                    var html = await this.RenderViewAsync("UserLoginModal", vm, true);
                    return Json(new { ok = false, html });
                }

                var entity = new UserLogin
                {
                    Username = vm.Username,
                    Passsword = _hasher.HashPassword(null!, vm.Passsword!),
                    IsPasswordHashed = true,
                    Permission = vm.Permission
                };
                _context.Add(entity);

                // Ghi log
                var lichsu = new LichuHSNVService(_context);
                lichsu.Ghilichsu($"{vm.Username} được thêm mới.");
            }
            else // edit
            {
                var user = await _context.UserLogins.FindAsync(vm.Username);
                if (user == null) return NotFound();

                user.Permission = vm.Permission;

                if (!string.IsNullOrWhiteSpace(vm.Passsword))
                {
                    user.Passsword = _hasher.HashPassword(user, vm.Passsword!);
                    user.IsPasswordHashed = true;
                }

                // Ghi log
                var lichsu = new LichuHSNVService(_context);
                lichsu.Ghilichsu($"{vm.Username} được sửa thông tin.");
            }

            await _context.SaveChangesAsync();
            return Json(new { ok = true });
        }

        // POST: delete
        [HttpPost]
        public async Task<IActionResult> Delete(string id)
        {
            var user = await _context.UserLogins.FindAsync(id);
            if (user == null) return NotFound();

            _context.UserLogins.Remove(user);
            await _context.SaveChangesAsync();
            return Json(new { ok = true });
        }
    }
}
