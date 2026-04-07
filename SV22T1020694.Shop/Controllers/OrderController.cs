using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020694.BusinessLayers;
using SV22T1020694.Models.Common;
using SV22T1020694.Models.Sales;
using SV22T1020694.Shop.Models;
using System.Text.Json;

namespace SV22T1020694.Shop.Controllers
{
    [Authorize]
    public class OrderController : Controller
    {
        private const string CART_SESSION_KEY = "ShoppingCart";

        private List<CartItem> GetCart()
        {
            var cartJson = HttpContext.Session.GetString(CART_SESSION_KEY);
            if (string.IsNullOrEmpty(cartJson))
                return new List<CartItem>();
            return JsonSerializer.Deserialize<List<CartItem>>(cartJson) ?? new List<CartItem>();
        }

        /// <summary>
        /// Lịch sử mua hàng của cá nhân
        /// </summary>
        public async Task<IActionResult> Index(int page = 1, int status = 0)
        {
            const int PAGE_SIZE = 10;
            int customerId = int.Parse(User.FindFirst("UserId")?.Value ?? "0");
            string customerName = User.Identity?.Name ?? "";

            var input = new OrderSearchInput
            {
                Page = page,
                PageSize = PAGE_SIZE,
                SearchValue = customerName, 
                Status = (OrderStatusEnum)status
            };

            var result = await SalesDataService.ListOrdersAsync(input);
            
            // Filter strictly by CustomerID in memory to avoid name collision issues
            var myOrders = result.DataItems?.Where(o => o.CustomerID == customerId).ToList() ?? new List<OrderViewInfo>();

            ViewBag.CurrentPage = page;
            ViewBag.PageCount = result.PageCount;
            ViewBag.Status = status;

            return View(myOrders);
        }

        /// <summary>
        /// Xem chi tiết đơn hàng
        /// </summary>
        public async Task<IActionResult> Details(int id = 0)
        {
            if (id <= 0)
                return RedirectToAction("Index");

            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null)
                return RedirectToAction("Index");

            // Verify this order belongs to the current customer
            int customerId = int.Parse(User.FindFirst("UserId")?.Value ?? "0");
            if (order.CustomerID != customerId)
                return RedirectToAction("Index");

            var details = await SalesDataService.ListDetailsAsync(id);
            ViewBag.OrderDetails = details;

            return View(order);
        }

        /// <summary>
        /// Trang đặt hàng (Checkout)
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Checkout()
        {
            var cart = GetCart();
            if (!cart.Any())
            {
                TempData["ErrorMessage"] = "Giỏ hàng trống! Vui lòng thêm sản phẩm trước khi đặt hàng.";
                return RedirectToAction("Index", "Cart");
            }

            int customerId = int.Parse(User.FindFirst("UserId")?.Value ?? "0");
            var customer = await PartnerDataService.GetCustomerAsync(customerId);
            ViewBag.Customer = customer;
            ViewBag.Cart = cart;

            return View();
        }

        /// <summary>
        /// Xử lý đặt hàng
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Checkout(string deliveryProvince, string deliveryAddress)
        {
            var cart = GetCart();
            if (!cart.Any())
            {
                TempData["ErrorMessage"] = "Giỏ hàng trống!";
                return RedirectToAction("Index", "Cart");
            }

            if (string.IsNullOrWhiteSpace(deliveryAddress))
            {
                TempData["ErrorMessage"] = "Vui lòng nhập địa chỉ giao hàng";
                return RedirectToAction("Checkout");
            }

            int customerId = int.Parse(User.FindFirst("UserId")?.Value ?? "0");

            // Create order
            var order = new Order
            {
                CustomerID = customerId,
                OrderTime = DateTime.Now,
                DeliveryProvince = deliveryProvince,
                DeliveryAddress = deliveryAddress,
                Status = OrderStatusEnum.New
            };

            // Bước 1: Lưu khung đơn hàng
            int orderId = await SalesDataService.AddOrderAsync(customerId, order);

            if (orderId > 0) // Nếu lưu bảng Orders thành công thì mới làm tiếp
            {
                // Bước 2: Chạy vòng lặp để lưu từng món trong giỏ hàng (Bảng OrderDetails)
                foreach (var item in cart)
                {
                    var detail = new OrderDetail
                    {
                        OrderID = orderId,
                        ProductID = item.ProductID,
                        Quantity = item.Quantity,
                        SalePrice = item.Price
                    };
                    await SalesDataService.AddDetailAsync(detail);
                }

                // Clear the cart
                HttpContext.Session.Remove(CART_SESSION_KEY);

                TempData["SuccessMessage"] = $"Đặt hàng thành công! Mã đơn hàng: #{orderId}";
                return RedirectToAction("Details", new { id = orderId });
            }

            TempData["ErrorMessage"] = "Đặt hàng thất bại. Vui lòng thử lại.";
            return RedirectToAction("Checkout");
        }
    }
}
