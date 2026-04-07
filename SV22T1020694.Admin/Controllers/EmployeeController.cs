using Microsoft.AspNetCore.Mvc;
using SV22T1020694.BusinessLayers;
using SV22T1020694.Models.Common;
using SV22T1020694.Models.HR;

namespace SV22T1020694.Admin.Controllers
{
    public class EmployeeController : Controller
    {
        private const int PAGE_SIZE = 10;
        private const string EMPLOYEE_SEARCH_CONDITION = "EmployeeSearchCondition";

        // ====================== INDEX ======================
        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<PaginationSearchInput>(EMPLOYEE_SEARCH_CONDITION);
            if (input == null)
            {
                input = new PaginationSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = ""
                };
            }
            return View(input);
        }

        // ====================== SEARCH ======================
        public async Task<IActionResult> Search(PaginationSearchInput input)
        {
            input.PageSize = ApplicationContext.PageSize;
            ApplicationContext.SetSessionData(EMPLOYEE_SEARCH_CONDITION, input);

            var result = await HRDataService.ListEmployeesAsync(input);
            return View(result);
        }

        // ====================== CREATE ======================
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung nhân viên";
            var model = new Employee()
            {
                EmployeeID = 0,
                IsWorking = true
            };
            return View("Edit", model);
        }

        // ====================== EDIT ======================
        public async Task<IActionResult> Edit(int id = 0)
        {
            ViewBag.Title = "Cập nhật thông tin nhân viên";

            var model = await HRDataService.GetEmployeeAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            return View(model);
        }

        // ====================== SAVE ======================
        [HttpPost]
        public async Task<IActionResult> SaveData(Employee data, IFormFile? uploadPhoto)
        {
            try
            {
                ViewBag.Title = data.EmployeeID == 0 ? "Bổ sung nhân viên" : "Cập nhật thông tin nhân viên";

                // Validate
                if (string.IsNullOrWhiteSpace(data.FullName))
                    ModelState.AddModelError(nameof(data.FullName), "Vui lòng nhập họ tên");

                if (string.IsNullOrWhiteSpace(data.Email))
                    ModelState.AddModelError(nameof(data.Email), "Vui lòng nhập email");
                else if (!await HRDataService.ValidateEmployeeEmailAsync(data.Email, data.EmployeeID))
                    ModelState.AddModelError(nameof(data.Email), "Email đã tồn tại");

                if (!ModelState.IsValid)
                    return View("Edit", data);

                // Upload ảnh
                if (uploadPhoto != null)
                {
                    var fileName = $"{Guid.NewGuid()}{Path.GetExtension(uploadPhoto.FileName)}";
                    var filePath = Path.Combine(ApplicationContext.WWWRootPath, "images/employees", fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await uploadPhoto.CopyToAsync(stream);
                    }

                    data.Photo = fileName;
                }

                // Chuẩn hóa dữ liệu
                data.Address ??= "";
                data.Phone ??= "";
                data.Photo ??= "nophoto.png";

                // Lưu DB
                if (data.EmployeeID == 0)
                    await HRDataService.AddEmployeeAsync(data);
                else
                    await HRDataService.UpdateEmployeeAsync(data);

                return RedirectToAction("Index");
            }
            catch
            {
                ModelState.AddModelError("", "Có lỗi xảy ra, vui lòng thử lại");
                return View("Edit", data);
            }
        }

        // ================= DELETE GET =================
        [HttpGet]
        public async Task<IActionResult> Delete(int id = 0)
        {
            var data = await HRDataService.GetEmployeeAsync(id);
            if (data == null)
                return RedirectToAction("Index");

            ViewBag.AllowDelete = true;

            return View(data);
        }

        // ================= DELETE POST =================
        [HttpPost]
        [ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await HRDataService.DeleteEmployeeAsync(id);
            return RedirectToAction("Index");
        }
        // ================= ĐỔI MẬT KHẨU =================

        [HttpGet]
        public async Task<IActionResult> ChangePassword(int id)
        {
            var employee = await HRDataService.GetEmployeeAsync(id);
            if (employee == null)
                return RedirectToAction("Index");

            return View(employee);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(int id, string newPassword, string confirmPassword)
        {
            var employee = await HRDataService.GetEmployeeAsync(id);
            if (employee == null)
                return RedirectToAction("Index");

            // Validate
            if (string.IsNullOrWhiteSpace(newPassword) || string.IsNullOrWhiteSpace(confirmPassword))
            {
                ModelState.AddModelError("Error", "Vui lòng nhập đầy đủ mật khẩu");
                return View(employee);
            }

            if (newPassword != confirmPassword)
            {
                ModelState.AddModelError("Error", "Mật khẩu xác nhận không khớp");
                return View(employee);
            }

            //  Mã hóa
            employee.Password = CryptHelper.HashMD5(newPassword);

            //  dùng lại Update (ĐÚNG theo bài thầy)
            await HRDataService.UpdateEmployeeAsync(employee);

            ViewBag.Success = "Đổi mật khẩu thành công!";
            return View(employee);
        }
        // ================= PHÂN QUYỀN =================

        [HttpGet]
        public async Task<IActionResult> ChangeRole(int id)
        {
            var employee = await HRDataService.GetEmployeeAsync(id);
            if (employee == null)
                return RedirectToAction("Index");

            return View(employee);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeRole(int id, List<string>? roles)
        {
            var employee = await HRDataService.GetEmployeeAsync(id);
            if (employee == null)
                return RedirectToAction("Index");

            //  Ghép role thành chuỗi
            employee.RoleNames = roles != null ? string.Join(",", roles) : "";

            await HRDataService.UpdateEmployeeAsync(employee);

            ViewBag.Success = "Lưu phân quyền thành công!";
            return View(employee);
        }
    }
}