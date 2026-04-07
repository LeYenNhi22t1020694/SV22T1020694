using Microsoft.AspNetCore.Mvc;
using SV22T1020694.Models.Sales;

namespace SV22T1020694.Admin.AppCodes
{
    /// <summary>
    /// lop cung cap cac chuc nang xu ly tren gio hang
    /// (gio hang duoc luu trong session)
    /// </summary>
    public static class ShoppingCartHelper
    {
        private const string CART = "ShoppingCart";
        /// <summary>
        /// lay gio hang tu session
        /// </summary>
        /// <returns></returns>
        public static List<OrderDetailViewInfo> GetShoppingCart()
        {
            var cart = ApplicationContext.GetSessionData<List<OrderDetailViewInfo>>(CART);
            if (cart == null)
            {
                cart = new List<OrderDetailViewInfo>();
                ApplicationContext.SetSessionData(CART, cart);
            }
            return cart;
        }
        /// <summary>
        /// lay thong tin 1 mat hang tu gio hang
        /// </summary>
        /// <param name="productID"></param>
        /// <returns></returns>
        public static OrderDetailViewInfo? GetCartItem(int productID)
        {
            var cart = GetShoppingCart();
            var item = cart.Find(m => m.ProductID == productID);
            return item;
        }

        /// <summary>
        /// them hang vao gio hang
        /// </summary>
        /// <param name="item"></param>
        public static void AddItemToCart(OrderDetailViewInfo item)
        {
            var cart = GetShoppingCart();
            var exisItem = cart.Find(m => m.ProductID == item.ProductID);
            if (exisItem == null)
            {
                cart.Add(item);
            }
            else
            {
                exisItem.Quantity += item.Quantity;
                exisItem.SalePrice = item.SalePrice;
            }
            ApplicationContext.SetSessionData(CART, cart);

        }
        public static void UpdateCartItem(int productID, int quantity, decimal salePrice)
        {
            var cart = GetShoppingCart();
            var item = cart.Find(m => m.ProductID == productID);
            if (item != null)
            {
                item.Quantity = quantity;
                item.SalePrice = salePrice;
                ApplicationContext.SetSessionData(CART, cart);
            }
        }
        /// <summary>
        /// xoa mat hang ra khoi gio hang
        /// </summary>
        /// <param name="productID"></param>
        public static void RemoveItemFromCart(int productID)
        {
            var cart = GetShoppingCart();
            int index = cart.FindIndex(m => m.ProductID == productID);
            if (index >= 0)
            {
                cart.RemoveAt(index);
                ApplicationContext.SetSessionData(CART, cart);
            }
        }
        /// <summary>
        /// xoa toan bo gio hang 
        /// </summary>
        public static void ClearCart()
        {
            var newCart = new List<OrderDetailViewInfo>();
            ApplicationContext.SetSessionData(CART, newCart);
        }
      
    }
}
