using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020694.BusinessLayers;
using SV22T1020694.Models.Common;
using SV22T1020694.Models.Partner;
using System.Security.Claims;

namespace SV22T1020694.Shop.Controllers
{
    public class AccountController : Controller
    {
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            // IsAuthenticated == true : đã login
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");

            ViewBag.ReturnUrl = returnUrl;
            return View();
        }
        [HttpPost]
        public async Task<IActionResult> Login(string email, string password, string? returnUrl = null)
        {
            // bắt lỗi nhập thiếu
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                ViewBag.ErrorMessage = "Vui lòng nhập đầy đủ Email và Mật khẩu";
                return View();
            }

        //Hash: bảo mật , MD5: mã hóa 1 chiều
            string hashedPassword = CryptHelper.HashMD5(password); // Băm mật khẩu ngay khi nhận được
            var account = await SecurityDataService.Authorize(UserTypes.Customer, email, hashedPassword); // Chỉ dùng mã băm để đi so khớp
            if (account == null)
            {
                ViewBag.ErrorMessage = "Đăng nhập thất bại. Email hoặc mật khẩu không đúng.";
                ViewBag.Email = email;
                return View();
            }

            // tạo claims : thông tin ngươig dùng 
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, account.DisplayName),
                new Claim(ClaimTypes.Email, account.Email),
                new Claim("UserId", account.UserId),
                new Claim("Photo", account.Photo ?? ""),
                new Claim(ClaimTypes.Role, "Customer")
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal,
                new AuthenticationProperties { IsPersistent = true });

            // nếu có trang trước thì quay lại, không thì về home
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Index", "Home");
        }

        // GET: Logout
        // xóa Cookie: mất đăng nhập
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }

        // GET: Register
        [HttpGet]
        public IActionResult Register()
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");

            return View();
        }

        // POST: Register
        [HttpPost]
        public async Task<IActionResult> Register(string customerName, string email, string password)
        {
            // Validate: bắt lỗi nhập thiếu 
            if (string.IsNullOrWhiteSpace(customerName) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                ViewBag.ErrorMessage = "Vui lòng nhập đầy đủ họ tên, email và mật khẩu";
                return View();
            }
            if (password.Length < 3)
            {
                ViewBag.ErrorMessage = "Mật khẩu phải có ít nhất 3 ký tự";
                return View();
            }

            // kiểm tra Email tồn tại
            bool emailExists = !(await PartnerDataService.ValidatelCustomerEmailAsync(email, 0));
            if (emailExists)
            {
                ViewBag.ErrorMessage = "Email này đã được sử dụng. Vui lòng chọn email khác.";
                return View();
            }

            // Lấy tỉnh thành đầu tiên làm mặc định (FK constraint)
            var provinces = await DictionaryDataService.ListProvincesAsync();
            var defaultProvince = provinces.FirstOrDefault()?.ProvinceName ?? "";

            // Create customer
            var customer = new Customer
            {
                CustomerName = customerName,
                ContactName = customerName,
                Email = email,
                Phone = "",
                Address = "",
                Province = defaultProvince,
                IsLocked = false
            };
            //lưu DB
            int customerId = await PartnerDataService.AddCustomerAsync(customer);
            if (customerId <= 0)
            {
                ViewBag.ErrorMessage = "Đăng ký thất bại. Vui lòng thử lại.";
                return View();
            }

            // lưu mật khẩu dạng MD5 
            string hashedPassword = CryptHelper.HashMD5(password);
            await SecurityDataService.ChangePassword(UserTypes.Customer, email, hashedPassword);

            TempData["SuccessMessage"] = "Đăng ký thành công! Vui lòng đăng nhập.";
            return RedirectToAction("Login");
        }

        /// <summary>
        /// xem/ sửa hồ sơ
        /// </summary>
        /// <returns></returns>
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            int customerId = int.Parse(User.FindFirst("UserId")?.Value ?? "0");
            var customer = await PartnerDataService.GetCustomerAsync(customerId);
            if (customer == null) return RedirectToAction("Logout");

            ViewBag.Provinces = await DictionaryDataService.ListProvincesAsync();

            return View(customer);
        }
        // update thông tin user
        [Authorize]
        [HttpPost]
        public async Task<IActionResult> Profile(Customer model)
        {
            int customerId = int.Parse(User.FindFirst("UserId")?.Value ?? "0");
            model.CustomerID = customerId;

            var provinces = await DictionaryDataService.ListProvincesAsync();
            ViewBag.Provinces = provinces;

            if (!provinces.Any(p => p.ProvinceName == model.Province))
            {
                TempData["ErrorMessage"] = "Tỉnh/thành không hợp lệ!";
                return View(model);
            }

            bool result = await PartnerDataService.UpdateCustomerAsync(model);

            if (result)
                TempData["SuccessMessage"] = "Cập nhật thông tin thành công!";
            else
                TempData["ErrorMessage"] = "Cập nhật thất bại. Vui lòng thử lại.";

            return RedirectToAction("Profile");
        }
        /// <summary>
        /// đổi mật khẩu
        /// </summary>
        /// <returns></returns>
        [Authorize]
        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View();
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            if (string.IsNullOrWhiteSpace(oldPassword) || string.IsNullOrWhiteSpace(newPassword))
            {
                ViewBag.ErrorMessage = "Vui lòng điền đầy đủ thông tin";
                return View();
            }
            if (newPassword != confirmPassword)
            {
                ViewBag.ErrorMessage = "Mật khẩu xác nhận không khớp";
                return View();
            }
            if (newPassword.Length < 3)
            {
                ViewBag.ErrorMessage = "Mật khẩu mới phải có ít nhất 3 ký tự";
                return View();
            }

            // lấy email từ Claims
            string email = User.FindFirst(ClaimTypes.Email)?.Value ?? "";

            // kiểm tra mật khẩu cũ
            var account = await SecurityDataService.Authorize(UserTypes.Customer, email, CryptHelper.HashMD5(oldPassword));
            if (account == null)
            {
                ViewBag.ErrorMessage = "Mật khẩu cũ không đúng";
                return View();
            }

            // cập nhật mật khẩu mới
            bool result = await SecurityDataService.ChangePassword(UserTypes.Customer, email, CryptHelper.HashMD5(newPassword));
            if (result)
                TempData["SuccessMessage"] = "Đổi mật khẩu thành công!";
            else
                TempData["ErrorMessage"] = "Đổi mật khẩu thất bại";

            return View();
        }
    }
}
