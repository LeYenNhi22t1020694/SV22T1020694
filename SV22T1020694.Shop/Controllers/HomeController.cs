using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using SV22T1020694.BusinessLayers;
using SV22T1020694.Models.Catalog;
using SV22T1020694.Models.Common;
using SV22T1020694.Shop.Models;

namespace SV22T1020694.Shop.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }

        public async Task<IActionResult> Index(int categoryId = 0, string searchValue = "", decimal? minPrice = null, decimal? maxPrice = null, int page = 1)
        {
            const int PAGE_SIZE = 12;

            // Fetch categories for sidebar
            var categoryResult = await CatalogDataService.ListCategoriesAsync(new PaginationSearchInput 
            { 
                Page = 1, 
                PageSize = 100, 
                SearchValue = "" 
            });

            // Prepare search input for products
            var productSearch = new ProductSearchInput
            {
                Page = page,
                PageSize = PAGE_SIZE,
                SearchValue = searchValue ?? "",
                CategoryID = categoryId > 0 ? categoryId : 0,
                SupplierID = 0,
                MinPrice = minPrice ?? 0,
                MaxPrice = maxPrice ?? 0
            };

            var productResult = await CatalogDataService.ListProductsAsync(productSearch);

            // Pass data to view via ViewBag/ViewModel
            ViewBag.Categories = categoryResult.DataItems;
            ViewBag.SearchValue = searchValue;
            ViewBag.CategoryID = categoryId;
            ViewBag.MinPrice = minPrice;
            ViewBag.MaxPrice = maxPrice;
            ViewBag.CurrentPage = page;
            ViewBag.PageCount = productResult.PageCount;

            return View(productResult.DataItems);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
