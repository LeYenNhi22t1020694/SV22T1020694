using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020694.Admin;
using SV22T1020694.Models.Common;
using SV22T1020694.Models.Partner;
using SV22T1020694.BusinessLayers;
using System.Threading.Tasks;

namespace SV22T1020694.Admin.Controllers
{
    [Authorize]
    public class CustomerController : Controller
    {
        //public const int PAGE_SIZE = 10; //Hard code

        /// <summary>
        /// giao dien de nhap dau vao tim kiem va hien thi ket qua tim kiem
        /// </summary>
        /// <param name="searchValue"></param>
        /// <param name="page"></param>
        /// <returns></returns>
        private const string CUSTOMER_SEARCH_INPUT = "CustomerSearchInput";
        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<PaginationSearchInput>("CustomerSearchInput");
            if (input == null)
                input = new PaginationSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = ""
                };
            return View(input);
        }
        /// <summary>
        /// tim kiem va tra vve ket qua duoi dang phan trang
        /// </summary>
        /// <returns></returns>
        public async Task<IActionResult> Search(PaginationSearchInput input)
        {
            var result = await PartnerDataService.ListCustomersAsync(input);
            ApplicationContext.SetSessionData("CUSTOMER_SEARCH_INPUT", input);
            return View(result);
        }
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung Khách hàng";
            var model = new Customer()
            {
                CustomerID = 0
            };
            return View("Edit", model);
        }
        /// <summary>
        /// cap nhat thong tin khach hang
        /// </summary>
        /// <param name="id">ma khach hang can cap nhat thong tin</param>
        /// <returns></returns>

        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật thông tin Khách hàng";
            var model = await PartnerDataService.GetCustomerAsync(id);
            if (model == null)
                return RedirectToAction("Index");
            return View(model);
        }
        [HttpPost]
        public async Task<IActionResult> SaveData(Customer data)
        {
            ViewBag.Title = data.CustomerID == 0 ? "Bổ sung Khách hàng" : "Cập nhật thông tin Khách hàng";

            //TODO: kiem tra tinh hop le cua du lieu va thong bao loi neu du lieu khong hop le

            //su dung ModelState de kiem soat thong bao loi va gui thong tin cho View
            try
            {
                if (string.IsNullOrWhiteSpace(data.CustomerName))
                    ModelState.AddModelError(nameof(data.CustomerName), "Vui lòng nhập tên của khách hàng");

                if (string.IsNullOrWhiteSpace(data.Email))
                    ModelState.AddModelError(nameof(data.Email), "Vui lòng cho biết email của khách hàng");
                else if (!(await PartnerDataService.ValidatelCustomerEmailAsync(data.Email, data.CustomerID)))
                    ModelState.AddModelError(nameof(data.Email), "Email này đã có người sử dụng");

                if (string.IsNullOrWhiteSpace(data.Province))
                    ModelState.AddModelError(nameof(data.Province), "Vui lòng chọn tỉnh/thành");

                //dieu chinh lai cac gia tri du lieu khac theo quy dinh/quy uoc cua app
                if (string.IsNullOrEmpty(data.ContactName)) data.ContactName = ""; //neu null thi cho chuoi rong
                if (string.IsNullOrEmpty(data.Phone)) data.Phone = "";
                if (string.IsNullOrEmpty(data.Address)) data.Address = "";


                if (!ModelState.IsValid)
                {
                    return View("Edit", data);
                }



                //yeu cau luu du lieu vao csdl 
                if (data.CustomerID == 0)
                {
                    await PartnerDataService.AddCustomerAsync(data);
                }
                else
                {
                    await PartnerDataService.UpdateCustomerAsync(data);
                }
                return RedirectToAction("Index");
            }
            catch (Exception)
            {
                //luu lai loi trong ex
                ModelState.AddModelError("Error", "Hệ thống đang bận, vui lòng thử lại sau");
                return View("Edit", data);
            }

        }

        /// <summary>
        /// xoa khach hang
        /// </summary>
        /// <param name="id">ma khach hang can xoa</param>
        /// <returns></returns>
        public async Task<IActionResult> Delete(int id)
        {
            if (Request.Method == "POST")
            {
                await PartnerDataService.DeleteCustomerAsync(id);
                return RedirectToAction("Index");
            }
            var model = await PartnerDataService.GetCustomerAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            ViewBag.AllowDelete = !(await PartnerDataService.IsUsedCustomerAsync(id));

            return View(model);
        }

        public IActionResult ChangePassword(int id)
        {
            ViewBag.Title = "Đổi mật khẩu khách hàng";
            return View();
        }
    }
}