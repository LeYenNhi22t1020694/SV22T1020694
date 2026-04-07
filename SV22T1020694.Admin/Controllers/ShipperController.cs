using Microsoft.AspNetCore.Mvc;
using SV22T1020694.BusinessLayers;
using SV22T1020694.Models.Common;
using SV22T1020694.Models.Partner;

namespace SV22T1020694.Admin.Controllers
{
    public class ShipperController : Controller
    {
        private const string SHIPPER_SEARCH_INPUT = "ShipperSearchInput";

        // ================= LIST =================
        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<PaginationSearchInput>(SHIPPER_SEARCH_INPUT);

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

        public async Task<IActionResult> Search(PaginationSearchInput input)
        {
            input.PageSize = ApplicationContext.PageSize;
            ApplicationContext.SetSessionData(SHIPPER_SEARCH_INPUT, input);

            var result = await PartnerDataService.ListShippersAsync(input);
            return View(result);
        }

        // ================= CREATE =================
        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung người giao hàng";
            return View("Edit", new Shipper() { ShipperID = 0 });
        }

        // ================= EDIT =================
        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật người giao hàng";

            var model = await PartnerDataService.GetShipperAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            return View(model);
        }

        // ================= SAVE =================
        [HttpPost]
        [ValidateAntiForgeryToken] //  thêm bảo mật
        public async Task<IActionResult> SaveData(Shipper data)
        {
            ViewBag.Title = data.ShipperID == 0 ? "Bổ sung người giao hàng" : "Cập nhật người giao hàng";

            try
            {
                // Validate
                if (string.IsNullOrWhiteSpace(data.ShipperName))
                    ModelState.AddModelError(nameof(data.ShipperName), "Vui lòng nhập tên");

                if (string.IsNullOrWhiteSpace(data.Phone))
                    ModelState.AddModelError(nameof(data.Phone), "Vui lòng nhập điện thoại");

                if (!ModelState.IsValid)
                    return View("Edit", data);

                // Save DB
                if (data.ShipperID == 0)
                    await PartnerDataService.AddShipperAsync(data);
                else
                    await PartnerDataService.UpdateShipperAsync(data);

                return RedirectToAction("Index");
            }
            catch
            {
                ModelState.AddModelError("Error", "Hệ thống đang bận");
                return View("Edit", data);
            }
        }

        // ================= DELETE (GET) =================
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var model = await PartnerDataService.GetShipperAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            // kiểm tra có đang được sử dụng không
            ViewBag.AllowDelete = !(await PartnerDataService.IsUsedShipperAsync(id));

            return View(model);
        }

        // ================= DELETE (POST) =================
        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName("Delete")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            try
            {
                bool isUsed = await PartnerDataService.IsUsedShipperAsync(id);
                if (isUsed)
                {
                    ModelState.AddModelError("Error", "Không thể xóa vì đang được sử dụng");

                    var model = await PartnerDataService.GetShipperAsync(id);
                    ViewBag.AllowDelete = false;
                    return View(model);
                }

                await PartnerDataService.DeleteShipperAsync(id);
                return RedirectToAction("Index");
            }
            catch
            {
                ModelState.AddModelError("Error", "Không thể xóa dữ liệu");

                var model = await PartnerDataService.GetShipperAsync(id);
                ViewBag.AllowDelete = true;
                return View(model);
            }
        }
    }
}