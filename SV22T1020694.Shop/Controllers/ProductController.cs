using Microsoft.AspNetCore.Mvc;
using SV22T1020694.BusinessLayers;
using SV22T1020694.Models.Catalog;

namespace SV22T1020694.Shop.Controllers
{
    public class ProductController : Controller
    {
        /// <summary>
        /// Xem thông tin chi tiết của mặt hàng
        /// </summary>
        public async Task<IActionResult> Details(int id = 0)
        {
            if (id <= 0)
                return RedirectToAction("Index", "Home");

            var product = await CatalogDataService.GetProductAsync(id);
            if (product == null)
                return RedirectToAction("Index", "Home");

            // Get product photos
            var photos = await CatalogDataService.ListPhotoAsync(id);
            ViewBag.Photos = photos;

            // Get product attributes
            var attributes = await CatalogDataService.ListAttributesAsync(id);
            ViewBag.Attributes = attributes;

            return View(product);
        }
    }
}
