using Microsoft.AspNetCore.Mvc;
using SV22T1020694.Admin;
using SV22T1020694.Admin.AppCodes;
using SV22T1020694.BusinessLayers;
using SV22T1020694.Models.Catalog;
using SV22T1020694.Models.Sales;
using SV22T1020694.Models.Common;
using SV22T1020694.Models.Partner;

namespace SV22T1020694.Admin.Controllers
{
    public class OrderController : Controller
    {
        private const int PAGESIZE = 10;
        private const string ORDER_SEARCH = "OrderSearchInput";
        private const string SEARCH_PRODUCT = "SearchProductToSale";

        public IActionResult Index()
        {
            ViewBag.Title = "Quản lý đơn hàng";

            var input = ApplicationContext.GetSessionData<OrderSearchInput>(ORDER_SEARCH);
            if (input == null)
            {
                input = new OrderSearchInput()
                {
                    Page = 1,
                    PageSize = PAGESIZE,
                    SearchValue = "",
                    Status = (OrderStatusEnum)0,
                    DateFrom = null,
                    DateTo = null
                };
            }

            return View(input);
        }

        public async Task<IActionResult> Search(OrderSearchInput input)
        {
            if (input == null)
            {
                input = new OrderSearchInput()
                {
                    Page = 1,
                    PageSize = PAGESIZE,
                    SearchValue = "",
                    Status = (OrderStatusEnum)0,
                    DateFrom = null,
                    DateTo = null
                };
            }

            if (input.Page <= 0)
                input.Page = 1;

            if (input.PageSize <= 0)
                input.PageSize = PAGESIZE;

            if (input.SearchValue == null)
                input.SearchValue = "";

            ApplicationContext.SetSessionData(ORDER_SEARCH, input);

            var result = await SalesDataService.ListOrdersAsync(input);
            return View("SearchResult", result);
        }
        public async Task<IActionResult> Detail(int id)
        {
            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null)
                return RedirectToAction("Index");

            var details = await SalesDataService.ListDetailsAsync(id);

            ViewBag.OrderDetails = details;

            return View(order);
        }

        public IActionResult Create()
        {
            var input = ApplicationContext.GetSessionData<ProductSearchInput>(SEARCH_PRODUCT);
            if (input == null)
            {
                input = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = 3,
                    SearchValue = "",
                    CategoryID = 0,
                    SupplierID = 0,
                    MinPrice = 0,
                    MaxPrice = 0
                };
            }

            return View(input);
        }

        public async Task<IActionResult> SearchProduct(ProductSearchInput input)
        {
            if (input == null)
            {
                input = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = 3,
                    SearchValue = "",
                    CategoryID = 0,
                    SupplierID = 0,
                    MinPrice = 0,
                    MaxPrice = 0
                };
            }

            if (input.Page <= 0)
                input.Page = 1;

            if (input.PageSize <= 0)
                input.PageSize = 3;

            if (input.SearchValue == null)
                input.SearchValue = "";

            var result = await CatalogDataService.ListProductsAsync(input);
            ApplicationContext.SetSessionData("SearchProductToSale", input);
            return View(result);
        }

        public IActionResult ShowCart()
        {
            var cart = ShoppingCartHelper.GetShoppingCart();
            return View(cart);
        }

        [HttpPost]
        public async Task<IActionResult> AddCartItem(int productId = 0, int quantity = 0, decimal price = 0)
        {
            if (productId <= 0)
                return Json(new ApiResult(0, "Mã mặt hàng không hợp lệ"));

            if (quantity <= 0)
                return Json(new ApiResult(0, "Số lượng phải lớn hơn 0"));

            if (price < 0)
                return Json(new ApiResult(0, "Giá bán không hợp lệ"));

            var product = await CatalogDataService.GetProductAsync(productId);
            if (product == null)
                return Json(new ApiResult(0, "Mặt hàng không tồn tại"));

            if (!product.IsSelling)
                return Json(new ApiResult(0, "Mặt hàng này đã ngưng bán"));

            var item = new OrderDetailViewInfo()
            {
                ProductID = productId,
                ProductName = product.ProductName,
                Unit = product.Unit,
                Photo = product.Photo ?? "",
                Quantity = quantity,
                SalePrice = price
            };

            ShoppingCartHelper.AddItemToCart(item);
            return Json(new ApiResult(1, ""));
        }

        public async Task<IActionResult> Delete(int id)
        {
            var data = await SalesDataService.GetOrderAsync(id);
            if (data == null)
                return RedirectToAction("Index");

            ViewBag.Title = "Xóa đơn hàng";
            return View(data);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int orderID, string returnUrl = "")
        {
            try
            {
                bool result = await SalesDataService.DeleteOrderAsync(orderID);
                if (!result)
                    return RedirectToAction("Detail", new { id = orderID });

                if (!string.IsNullOrWhiteSpace(returnUrl))
                    return Redirect(returnUrl);

                return RedirectToAction("Index");
            }
            catch (Exception)
            {
                return RedirectToAction("Detail", new { id = orderID });
            }
        }


        public IActionResult EditCartItem(int productID)
        {
            var item = ShoppingCartHelper.GetCartItem(productID);
            if (item == null)
                return Content("Không có dữ liệu mặt hàng");

            return PartialView(item);
        }

        [HttpPost]
        public IActionResult UpdateCartItem(int productID, int quantity, decimal salePrice)
        {
            if (productID <= 0)
                return Json(new ApiResult(0, "Mã mặt hàng không hợp lệ"));

            if (quantity <= 0)
                return Json(new ApiResult(0, "Số lượng phải lớn hơn 0"));

            if (salePrice < 0)
                return Json(new ApiResult(0, "Giá bán không hợp lệ"));

            ShoppingCartHelper.UpdateCartItem(productID, quantity, salePrice);
            return Json(new ApiResult(1, ""));
        }

        [HttpPost]
        public async Task<IActionResult> CreateOrder(int customerID = 0, string province = "", string address = "")
        {
            var cart = ShoppingCartHelper.GetShoppingCart();
            if (cart == null || cart.Count == 0)
                return Json(new ApiResult(0, "Giỏ hàng đang trống"));

            if (customerID <= 0)
                return Json(new ApiResult(0, "Vui lòng chọn khách hàng"));

            if (string.IsNullOrWhiteSpace(province))
                return Json(new ApiResult(0, "Vui lòng chọn tỉnh/thành giao hàng"));

            if (string.IsNullOrWhiteSpace(address))
                return Json(new ApiResult(0, "Vui lòng nhập địa chỉ giao hàng"));

            try
            {
                var order = new Order()
                {
                    CustomerID = customerID,
                    DeliveryAddress = address,
                    DeliveryProvince = province
                };

                int orderID = await SalesDataService.AddOrderAsync(customerID, order);

                if (orderID <= 0)
                    return Json(new ApiResult(0, "Không thể tạo đơn hàng"));

                foreach (var item in cart)
                {
                    await SalesDataService.AddDetailAsync(new OrderDetail()
                    {
                        OrderID = orderID,
                        ProductID = item.ProductID,
                        Quantity = item.Quantity,
                        SalePrice = item.SalePrice
                    });
                }

                ShoppingCartHelper.ClearCart();
                return Json(new ApiResult(orderID, ""));
            }
            catch (Exception ex)
            {
                return Json(new ApiResult(0, "Lỗi khi tạo đơn hàng: " + ex.Message));
            }
        }

        public async Task<IActionResult> EditDetail(int id, int productId)
        {
            var item = await SalesDataService.GetDetailAsync(id, productId);
            if (item == null)
                return Content("Không có dữ liệu mặt hàng");

            ViewBag.OrderID = id;
            return PartialView(item);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateDetail(int orderID, int productID, int quantity, decimal salePrice)
        {
            if (quantity > 0 && salePrice >= 0)
            {
                var data = new OrderDetail()
                {
                    OrderID = orderID,
                    ProductID = productID,
                    Quantity = quantity,
                    SalePrice = salePrice
                };
                await SalesDataService.UpdateDetailAsync(data);
            }
            return RedirectToAction("Detail", new { id = orderID });
        }

        public async Task<IActionResult> DeleteDetail(int id, int productId)
        {
            if (Request.Method == "POST")
            {
                await SalesDataService.DeleteDetailAsync(id, productId);
                return RedirectToAction("Detail", new { id = id });
            }

            var item = await SalesDataService.GetDetailAsync(id, productId);
            if (item == null)
                return Content("Không có dữ liệu mặt hàng");

            ViewBag.OrderID = id;
            return PartialView(item);
        }

        public IActionResult DeleteCartItem(int productId)
        {
            if (Request.Method == "POST")
            {
                ShoppingCartHelper.RemoveItemFromCart(productId);
                return Json(new ApiResult(1, ""));
            }

            ViewBag.ProductID = productId;
            return PartialView();
        }

        public IActionResult ClearCart()
        {
            if (Request.Method == "POST")
            {
                ShoppingCartHelper.ClearCart();
                return Json(new ApiResult(1, ""));
            }

            return PartialView();
        }


        [HttpGet]
        public IActionResult Accept(int id)
        {
            ViewBag.OrderID = id;
            return PartialView();
        }
        public async Task<IActionResult> Accept(int id, IFormCollection form)
        {
            var order = await SalesDataService.GetOrderAsync(id);
            if (order.Status != OrderStatusEnum.New)
                return RedirectToAction("Detail", new { id });

            int employeeID = 1;
            await SalesDataService.AcceptOrderAsync(id, employeeID);
            return RedirectToAction("Detail", new { id });
        }

        [HttpGet]
        public async Task<IActionResult> Shipping(int id)
        {
            ViewBag.OrderID = id;
            var shippers = await PartnerDataService.ListShippersAsync(new PaginationSearchInput() { Page = 1, PageSize = 99, SearchValue = "" });
            ViewBag.Shippers = shippers.DataItems;
            return PartialView();
        }

        [HttpPost]
        public async Task<IActionResult> Shipping(int id, int shipperID)
        {
            if (shipperID <= 0)
                return RedirectToAction("Detail", new { id = id });

            await SalesDataService.ShipOrderAsync(id, shipperID);
            return RedirectToAction("Detail", new { id = id });
        }

        [HttpGet]
        public IActionResult Finish(int id)
        {
            ViewBag.OrderID = id;
            return PartialView();
        }

        [HttpPost]
        public async Task<IActionResult> Finish(int id, IFormCollection form)
        {
            await SalesDataService.CompleteOrderAsync(id);
            return RedirectToAction("Detail", new { id = id });
        }

        [HttpGet]
        public IActionResult Reject(int id)
        {
            ViewBag.OrderID = id;
            return PartialView();
        }

        [HttpPost]
        public async Task<IActionResult> Reject(int id, IFormCollection form)
        {
            var order = await SalesDataService.GetOrderAsync(id);
            if (order.Status != OrderStatusEnum.New)
                return RedirectToAction("Detail", new { id });

            int employeeID = 1;
            await SalesDataService.RejectOrderAsync(id, employeeID);
            return RedirectToAction("Detail", new { id });
        }

        [HttpGet]
        public IActionResult Cancel(int id)
        {
            ViewBag.OrderID = id;
            return PartialView();
        }

        [HttpPost]
        public async Task<IActionResult> Cancel(int id, IFormCollection form)
        {
            var order = await SalesDataService.GetOrderAsync(id);
            if (order.Status != OrderStatusEnum.New && order.Status != OrderStatusEnum.Accepted)
                return RedirectToAction("Detail", new { id });

            await SalesDataService.CancelOrderAsync(id);
            return RedirectToAction("Detail", new { id });
        }

        /// <summary>
        /// Helper method to parse string date to nullable DateTime
        /// </summary>
        private DateTime? ParseDateString(string dateString)
        {
            if (string.IsNullOrWhiteSpace(dateString))
                return null;

            if (DateTime.TryParse(dateString, out var result))
                return result;

            return null;
        }
    }
}