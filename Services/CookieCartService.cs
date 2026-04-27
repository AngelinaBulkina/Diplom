using System.Text.Json;
using PetShop.Models;

namespace PetShop.Services
{
    public class CookieCartService
    {
        private readonly IHttpContextAccessor _httpContextAccessor;
        private const string CART_COOKIE_NAME = "UserCart";
        private const int COOKIE_DAYS = 30; // Корзина хранится 30 дней

        public CookieCartService(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        private HttpContext? HttpContext => _httpContextAccessor.HttpContext;

        /// <summary>
        /// Получить корзину из Cookie
        /// </summary>
        public List<CartItem> GetCart()
        {
            if (HttpContext == null)
                return new List<CartItem>();

            var cookie = HttpContext.Request.Cookies[CART_COOKIE_NAME];
            if (string.IsNullOrEmpty(cookie))
                return new List<CartItem>();

            try
            {
                return JsonSerializer.Deserialize<List<CartItem>>(cookie) ?? new List<CartItem>();
            }
            catch
            {
                return new List<CartItem>();
            }
        }

        /// <summary>
        /// Сохранить корзину в Cookie
        /// </summary>
        public void SaveCart(List<CartItem> cart)
        {
            if (HttpContext == null)
                return;

            var json = JsonSerializer.Serialize(cart);

            var cookieOptions = new CookieOptions
            {
                HttpOnly = true,      // Защита от XSS
                Secure = true,        // Только по HTTPS
                SameSite = SameSiteMode.Lax,
                Expires = DateTimeOffset.UtcNow.AddDays(COOKIE_DAYS)
            };

            HttpContext.Response.Cookies.Append(CART_COOKIE_NAME, json, cookieOptions);
        }

        /// <summary>
        /// Очистить корзину
        /// </summary>
        public void ClearCart()
        {
            if (HttpContext == null)
                return;

            HttpContext.Response.Cookies.Delete(CART_COOKIE_NAME);
        }

        /// <summary>
        /// Получить количество товаров в корзине
        /// </summary>
        public int GetCartCount()
        {
            var cart = GetCart();
            return cart.Sum(item => item.Quantity);
        }
    }
}