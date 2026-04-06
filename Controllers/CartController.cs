using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetShop.Data;
using PetShop.Models;
using System.Text.Json;

namespace PetShop.Controllers
{
    public class CartController : Controller
    {
        private readonly PetShopDbContext _context;

        public CartController(PetShopDbContext context)
        {
            _context = context;
        }

        // GET: Cart
        public IActionResult Index()
        {
            if (!IsAuthenticated())
                return RedirectToAction("Login", "Account");

            var cart = GetCart();
            return View(cart);
        }

        // POST: Cart/AddToCart/5
        [HttpPost]
        public async Task<IActionResult> AddToCart(int id, int quantity = 1)
        {
            if (!IsAuthenticated())
                return Json(new { success = false, message = "Требуется авторизация" });

            var product = await _context.Products.FindAsync(id);
            if (product == null)
                return Json(new { success = false, message = "Товар не найден" });

            if (product.StockQuantity < quantity)
                return Json(new { success = false, message = "Недостаточно товара на складе" });

            var cart = GetCart();
            var cartItem = cart.FirstOrDefault(item => item.ProductID == id);

            if (cartItem != null)
            {
                cartItem.Quantity += quantity;
            }
            else
            {
                cart.Add(new CartItem
                {
                    ProductID = product.ProductID,
                    ProductName = product.Name,
                    Price = product.Price,
                    Quantity = quantity,
                    ImageBase64 = product.PhotoBase64
                });
            }

            SaveCart(cart);

            return Json(new { success = true, message = "Товар добавлен в корзину", cartCount = cart.Sum(item => item.Quantity) });
        }

        // POST: Cart/UpdateQuantity/5
        [HttpPost]
        public IActionResult UpdateQuantity(int id, int quantity)
        {
            if (!IsAuthenticated())
                return RedirectToAction("Login", "Account");

            if (quantity <= 0)
                return RemoveFromCart(id);

            var cart = GetCart();
            var cartItem = cart.FirstOrDefault(item => item.ProductID == id);

            if (cartItem != null)
            {
                cartItem.Quantity = quantity;
                SaveCart(cart);
            }

            return RedirectToAction("Index");
        }

        // POST: Cart/RemoveFromCart/5
        [HttpPost]
        public IActionResult RemoveFromCart(int id)
        {
            if (!IsAuthenticated())
                return RedirectToAction("Login", "Account");

            var cart = GetCart();
            var cartItem = cart.FirstOrDefault(item => item.ProductID == id);

            if (cartItem != null)
            {
                cart.Remove(cartItem);
                SaveCart(cart);
            }

            return RedirectToAction("Index");
        }

        // GET: Cart/GetCartCount
        public IActionResult GetCartCount()
        {
            var cart = GetCart();
            var count = cart.Sum(item => item.Quantity);
            return Json(new { count });
        }

        private List<CartItem> GetCart()
        {
            var cartJson = HttpContext.Session.GetString("Cart");
            if (string.IsNullOrEmpty(cartJson))
                return new List<CartItem>();

            return JsonSerializer.Deserialize<List<CartItem>>(cartJson) ?? new List<CartItem>();
        }

        private void SaveCart(List<CartItem> cart)
        {
            var cartJson = JsonSerializer.Serialize(cart);
            HttpContext.Session.SetString("Cart", cartJson);
        }

        private bool IsAuthenticated()
        {
            return HttpContext.Session.GetInt32("UserID") != null;
        }
    }
}