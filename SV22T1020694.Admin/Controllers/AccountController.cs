using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020694.BusinessLayers;
using SV22T1020694.Models.Security;
using System.Linq;
using System.Threading.Tasks;

namespace SV22T1020694.Admin.Controllers
{
    // Bắt buộc phải đăng nhập mới vào được controller này
    [Authorize]
    public class AccountController : Controller
    {
        /// <summary>
        /// Hiển thị form đổi mật khẩu
        /// </summary>
        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            var userData = User.GetUserData();
            if (userData == null || string.IsNullOrWhiteSpace(userData.UserName))
                return RedirectToAction("Login");

            //  1. CHECK NULL TRƯỚC
            if (string.IsNullOrWhiteSpace(oldPassword) ||
                string.IsNullOrWhiteSpace(newPassword) ||
                string.IsNullOrWhiteSpace(confirmPassword))
            {
                ModelState.AddModelError("Error", "Vui lòng nhập đầy đủ thông tin");
                return View();
            }

            //  2. CHECK MATCH
            if (newPassword != confirmPassword)
            {
                ModelState.AddModelError("Error", "Mật khẩu xác nhận không khớp");
                return View();
            }

            //  3. HASH SAU KHI ĐÃ CHECK
            var oldHash = CryptHelper.HashMD5(oldPassword);

            var userAccount = await SecurityDataService.EmployeeAuthorizeAsync(userData.UserName, oldHash);

            if (userAccount == null)
            {
                ModelState.AddModelError("Error", "Mật khẩu cũ không đúng");
                return View();
            }

            var newHash = CryptHelper.HashMD5(newPassword);
            var success = await SecurityDataService.ChangeEmployeePasswordAsync(userData.UserName, newHash);

            if (!success)
            {
                ModelState.AddModelError("Error", "Không thể đổi mật khẩu.");
                return View();
            }

            ModelState.AddModelError("Success", "Đổi mật khẩu thành công!");
            return View();
        }

        // ================= LOGIN =================

        /// <summary>
        /// Hiển thị form đăng nhập
        /// </summary>
        [HttpGet]
        [AllowAnonymous] // cho phép chưa đăng nhập vẫn vào được
        public IActionResult Login()
        {
            return View();
        }

        /// <summary>
        /// Xử lý đăng nhập
        /// </summary>
        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Login(string username, string password)
        {
            // Giữ lại username nếu login lỗi
            ViewBag.Username = username;

            // 1. Kiểm tra input
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("Error", "Nhập đầy đủ tên đăng nhập và mật khẩu");
                return View();
            }

            // 2. Mã hóa mật khẩu trước khi gửi lên DB
            string hashedPassword = CryptHelper.HashMD5(password);

            // 3. Gọi service để kiểm tra tài khoản
            UserAccount? userAccount = await SecurityDataService.Authorize(
                UserTypes.Employee,
                username,
                hashedPassword
            );

            // 4. Nếu sai tài khoản hoặc mật khẩu
            if (userAccount == null)
            {
                ModelState.AddModelError("Error", "Sai tài khoản hoặc mật khẩu");
                return View();
            }

            // 5. Tạo dữ liệu user để lưu vào cookie
            var userData = new WebUserData()
            {
                UserId = userAccount.UserId,                // ID user
                UserName = userAccount.UserName,            // Username
                DisplayName = userAccount.DisplayName,      // Tên hiển thị
                Email = userAccount.Email,                  // Email
                Photo = userAccount.Photo,                  // Ảnh đại diện
                Roles = (userAccount.RoleNames ?? "")       // Danh sách quyền
                            .Split(',', StringSplitOptions.RemoveEmptyEntries)
                            .ToList()
            };

            // 6. Tạo cookie đăng nhập
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                userData.CreatePrincipal() // tạo ClaimsPrincipal
            );

            // 7. Chuyển về trang chủ
            return RedirectToAction("Index", "Home");
        }

        // ================= LOGOUT =================

        /// <summary>
        /// Đăng xuất
        /// </summary>
        public async Task<IActionResult> Logout()
        {
            // 1. Xóa session
            HttpContext.Session.Clear();

            // 2. Xóa cookie đăng nhập
            await HttpContext.SignOutAsync(
                CookieAuthenticationDefaults.AuthenticationScheme
            );

            // 3. Quay về trang login
            return RedirectToAction("Login");
        }
    }
}