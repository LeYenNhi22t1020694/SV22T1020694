using Microsoft.AspNetCore.Mvc;
using SV22T1020694.BusinessLayers;
using SV22T1020694.Models.Catalog;
using SV22T1020694.Models.Common;
using SV22T1020694.Models.Partner;

namespace SV22T1020694.Admin.Controllers
{
    public class ProductController : Controller
    {
        private const int PAGE_SIZE = 10;
        private const string PRODUCT_SEARCH_CONDITION = "ProductSearchCondition";

        // ======================= HÀM DÙNG CHUNG =======================
        private async Task LoadSelectLists()
        {
            var categories = await CatalogDataService.ListCategoriesAsync(
                new PaginationSearchInput { Page = 1, PageSize = int.MaxValue });
            ViewBag.Categories = categories.DataItems ?? new List<Category>();

            var suppliers = await PartnerDataService.ListSuppliersAsync(
                new PaginationSearchInput { Page = 1, PageSize = int.MaxValue });
            ViewBag.Suppliers = suppliers.DataItems ?? new List<Supplier>();
        }

        // ======================= INDEX =======================
        public async Task<IActionResult> Index()
        {
            var input = ApplicationContext.GetSessionData<ProductSearchInput>(PRODUCT_SEARCH_CONDITION);
            if (input == null)
            {
                input = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = PAGE_SIZE,
                    SearchValue = ""
                };
            }

            await LoadSelectLists();
            return View(input);
        }

        public async Task<IActionResult> Search(ProductSearchInput input)
        {
            input.PageSize = PAGE_SIZE;
            ApplicationContext.SetSessionData(PRODUCT_SEARCH_CONDITION, input);

            var result = await CatalogDataService.ListProductsAsync(input);
            return View(result);
        }

        // ======================= CREATE =======================
        public async Task<IActionResult> Create()
        {
            ViewBag.Title = "Bổ sung Mặt hàng";

            await LoadSelectLists();

            var model = new Product()
            {
                ProductID = 0,
                Photo = "nophoto.png"
            };

            return View("Edit", model);
        }

        // ======================= EDIT =======================
        public async Task<IActionResult> Edit(int id)
        {
            var model = await CatalogDataService.GetProductAsync(id);
            if (model == null) return RedirectToAction("Index");

            ViewBag.ProductID = id;

            await LoadSelectLists();

            ViewBag.Photos = await CatalogDataService.ListPhotoAsync(id);
            ViewBag.Attributes = await CatalogDataService.ListAttributesAsync(id);

            return View(model);
        }

        // ======================= SAVE =======================
        [HttpPost]
        public async Task<IActionResult> SaveData(Product data, IFormFile? uploadPhoto)
        {
            // VALIDATION
            if (string.IsNullOrWhiteSpace(data.ProductName))
                ModelState.AddModelError(nameof(data.ProductName), "Tên mặt hàng không được để trống");

            if (data.CategoryID <= 0)
                ModelState.AddModelError(nameof(data.CategoryID), "Vui lòng chọn loại hàng");

            if (data.SupplierID <= 0)
                ModelState.AddModelError(nameof(data.SupplierID), "Vui lòng chọn nhà cung cấp");

            if (data.Price < 0)
                ModelState.AddModelError(nameof(data.Price), "Giá không hợp lệ");

            if (!ModelState.IsValid)
            {
                await LoadSelectLists();
                return View("Edit", data);
            }

            try
            {
                // Upload ảnh
                if (uploadPhoto != null)
                {
                    string fileName = $"{DateTime.Now.Ticks}_{uploadPhoto.FileName}";
                    string path = Path.Combine(ApplicationContext.WWWRootPath, "images/products", fileName);

                    using (var stream = new FileStream(path, FileMode.Create))
                    {
                        await uploadPhoto.CopyToAsync(stream);
                    }

                    data.Photo = fileName;
                }

                // Lưu DB
                if (data.ProductID == 0)
                    await CatalogDataService.AddProductAsync(data);
                else
                    await CatalogDataService.UpdateProductAsync(data);

                //  THÔNG BÁO SUCCESS
                ModelState.AddModelError("Success", "Cập nhật thông tin thành công!");

                //  LOAD LẠI DỮ LIỆU
                await LoadSelectLists();
                ViewBag.Photos = await CatalogDataService.ListPhotoAsync(data.ProductID);
                ViewBag.Attributes = await CatalogDataService.ListAttributesAsync(data.ProductID);

                return View("Edit", data);
            }
            catch (Exception ex)
            {
                await LoadSelectLists();
                ModelState.AddModelError("", "Lỗi: " + ex.Message);
                return View("Edit", data);
            }
        }

        // ======================= DELETE =======================
        public async Task<IActionResult> Delete(int id)
        {
            if (Request.Method == "POST")
            {
                await CatalogDataService.DeleteProductAsync(id);
                return RedirectToAction("Index");
            }

            var model = await CatalogDataService.GetProductAsync(id);
            if (model == null) return RedirectToAction("Index");

            ViewBag.AllowDelete = !(await CatalogDataService.IsUsedProductAsync(id));
            return View(model);
        }

        // ======================= DETAIL =======================
        public async Task<IActionResult> Detail(int id)
        {
            ViewBag.Title = "Chi tiết mặt hàng";

            var model = await CatalogDataService.GetProductAsync(id);
            if (model == null) return RedirectToAction("Index");

            ViewBag.Attributes = await CatalogDataService.ListAttributesAsync(id);
            ViewBag.Photos = await CatalogDataService.ListPhotoAsync(id);

            return View(model);
        }

        // ======================= ATTRIBUTE =======================
        public IActionResult AddAttribute(int id)
        {
            var model = new ProductAttribute()
            {
                ProductID = id,
                AttributeID = 0,
                DisplayOrder = 1
            };
            return View("EditAttribute", model);
        }

        public async Task<IActionResult> EditAttribute(int id, long attributeId)
        {
            var model = await CatalogDataService.GetAttributeAsync(attributeId);
            if (model == null) return RedirectToAction("Edit", new { id });

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SaveAttribute(ProductAttribute data)
        {
            if (string.IsNullOrWhiteSpace(data.AttributeName))
                ModelState.AddModelError(nameof(data.AttributeName), "Không được để trống");

            if (string.IsNullOrWhiteSpace(data.AttributeValue))
                ModelState.AddModelError(nameof(data.AttributeValue), "Không được để trống");

            if (!ModelState.IsValid)
                return View("EditAttribute", data);

            try
            {
                if (data.AttributeID == 0)
                    await CatalogDataService.AddAttributeAsync(data);
                else
                    await CatalogDataService.UpdateAttributeAsync(data);

                // THÔNG BÁO SUCCESS
                ModelState.AddModelError("Success", "Lưu thuộc tính thành công!");

                // Load lại màn Edit Product
                var product = await CatalogDataService.GetProductAsync(data.ProductID);

                await LoadSelectLists();
                ViewBag.Photos = await CatalogDataService.ListPhotoAsync(data.ProductID);
                ViewBag.Attributes = await CatalogDataService.ListAttributesAsync(data.ProductID);

                return View("Edit", product);
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Lỗi: " + ex.Message);
                return View("EditAttribute", data);
            }
        }

        public async Task<IActionResult> DeleteAttribute(int id, long attributeId)
        {
            try
            {
                await CatalogDataService.DeleteAttributeAsync(attributeId);

                ModelState.AddModelError("Success", "Xóa thuộc tính thành công!");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", "Lỗi: " + ex.Message);
            }

            // Load lại màn Edit
            var product = await CatalogDataService.GetProductAsync(id);

            await LoadSelectLists();
            ViewBag.Photos = await CatalogDataService.ListPhotoAsync(id);
            ViewBag.Attributes = await CatalogDataService.ListAttributesAsync(id);

            return View("Edit", product);
        }

        // ======================= PHOTO =======================
        public IActionResult CreatePhoto(int id)
        {
            var model = new ProductPhoto()
            {
                ProductID = id,
                PhotoID = 0,
                DisplayOrder = 1
            };
            return View("EditPhoto", model);
        }

        public async Task<IActionResult> EditPhoto(int id, long photoId)
        {
            var model = await CatalogDataService.GetPhotoAsync(photoId);
            if (model == null) return RedirectToAction("Edit", new { id });

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> SavePhoto(ProductPhoto data, IFormFile? uploadPhoto)
        {
            if (string.IsNullOrWhiteSpace(data.Description))
                data.Description = "";

            if (string.IsNullOrWhiteSpace(data.Photo))
                data.Photo = "nophoto.png";

            if (uploadPhoto != null)
            {
                string fileName = $"{DateTime.Now.Ticks}_{uploadPhoto.FileName}";
                string path = Path.Combine(ApplicationContext.WWWRootPath, "images/products", fileName);

                using (var stream = new FileStream(path, FileMode.Create))
                {
                    await uploadPhoto.CopyToAsync(stream);
                }

                data.Photo = fileName;
            }

            // Lưu DB
            if (data.PhotoID == 0)
                await CatalogDataService.AddPhotoAsync(data);
            else
                await CatalogDataService.UpdatePhotoAsync(data);

            // THÔNG BÁO
            ModelState.AddModelError("Success", "Lưu ảnh thành công!");

            // LOAD LẠI MÀN EDIT
            var product = await CatalogDataService.GetProductAsync(data.ProductID);

            await LoadSelectLists();
            ViewBag.Photos = await CatalogDataService.ListPhotoAsync(data.ProductID);
            ViewBag.Attributes = await CatalogDataService.ListAttributesAsync(data.ProductID);

            return View("Edit", product);
        }

        public async Task<IActionResult> DeletePhoto(int id, long photoId)
        {
            await CatalogDataService.DeletePhotoAsync(photoId);

            // THÔNG BÁO
            ModelState.AddModelError("Success", "Xóa ảnh thành công!");

            // LOAD LẠI MÀN EDIT
            var product = await CatalogDataService.GetProductAsync(id);

            await LoadSelectLists();
            ViewBag.Photos = await CatalogDataService.ListPhotoAsync(id);
            ViewBag.Attributes = await CatalogDataService.ListAttributesAsync(id);

            return View("Edit", product);
        }
    }
}