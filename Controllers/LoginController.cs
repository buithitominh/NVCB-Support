using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NVCBManagement.Common;
using NVCBManagement.Models;

namespace NVCBManagement.Controllers
{
    [AllowAnonymous]
    public class LoginController : Controller
    {
        private readonly AppDbContext _db;
        private readonly PasswordHasher<UserLogin> _hasher;

        public LoginController(AppDbContext db)
        {
            _db = db;
            _hasher = new PasswordHasher<UserLogin>();
        }

        [HttpGet]
        public IActionResult Index(string? returnUrl = null)
        {
            // Chặn vòng lặp nếu returnUrl trỏ về Login
            if (!string.IsNullOrEmpty(returnUrl) &&
                returnUrl.Contains("/Login", StringComparison.OrdinalIgnoreCase))
            {
                returnUrl = Url.Content("~/");
            }

            // Chỉ nhận local url
            if (!string.IsNullOrEmpty(returnUrl) && !Url.IsLocalUrl(returnUrl))
                returnUrl = null;

            return View(new LoginVM { ReturnUrl = returnUrl });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(LoginVM vm)
        {
            if (!ModelState.IsValid) return View(vm);

            var user = await _db.UserLogins.SingleOrDefaultAsync(x => x.Username == vm.Username);
            if (user == null)
            {
                ModelState.AddModelError("", "Sai tài khoản hoặc mật khẩu.");
                return View(vm);
            }

            // Nếu trước đây mật khẩu còn plain (IsPasswordHashed=false), tự động chuyển sang hash 1 lần
            if (!user.IsPasswordHashed)
            {
                user.Passsword = _hasher.HashPassword(user, user.Passsword);
                user.IsPasswordHashed = true;
                await _db.SaveChangesAsync();
            }

            var verify = _hasher.VerifyHashedPassword(user, user.Passsword, vm.Password);
            if (verify == PasswordVerificationResult.Failed)
            {
                ModelState.AddModelError("", "Sai tài khoản hoặc mật khẩu.");
                return View(vm);
            }

            // (tùy chọn) nếu cần Rehash theo policy mới
            if (verify == PasswordVerificationResult.SuccessRehashNeeded)
            {
                var newHash = _hasher.HashPassword(user, vm.Password);
                user.Passsword = newHash;
                user.IsPasswordHashed = true;
                await _db.SaveChangesAsync();
            }

            var role = string.Empty;
            
            if (user.Permission == 1)
            {
                role = "Admin";
            }
            else if (user.Permission == 2)
            {
                role = "User";
            }
            else if (user.Permission == 3)
            {
                role = "TCCB";
            }
            else
            {
                ModelState.AddModelError("", "Quyền truy cập không hợp lệ.");
                return View(vm);
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Role, role),
                new Claim("Permission", user.Permission.ToString())
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            var props = new AuthenticationProperties
            {
                IsPersistent = vm.RememberMe,
                ExpiresUtc = DateTimeOffset.UtcNow.AddHours(6)
            };

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, props);

            // Ưu tiên ReturnUrl nếu hợp lệ
            if (!string.IsNullOrEmpty(vm.ReturnUrl) && Url.IsLocalUrl(vm.ReturnUrl))
                return Redirect(vm.ReturnUrl);

            // Ghi log
            var lichsu = new LichuHSNVService(_db);
            lichsu.Ghilichsu($"{role} - {user.Username} đăng nhập hệ thống.");

            return RedirectToAction("Index", "Home");
        }

        [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            return RedirectToAction("Index", "Home");
        }

        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}
