using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetShop.Data;
using PetShop.Models;
using System.Text.Json;
using PetShop.Services;


namespace PetShop.Controllers
{
    public class CartController : Controller
    {
        private readonly PetShopDbContext _context;
        private readonly PromoCodeService _promoCodeService;
        private readonly BusinessSettingsService _businessSettingsService;
        private readonly CookieCartService _cartService;
        public CartController(PetShopDbContext context, PromoCodeService promoCodeService, BusinessSettingsService businessSettingsService, CookieCartService cartService)
        {
            _context = context;
            _promoCodeService = promoCodeService;
            _businessSettingsService = businessSettingsService;
            _cartService = cartService;
        }

        // GET: Cart
        public async Task<IActionResult> Index()
        {
            if (!IsAuthenticated())
                return RedirectToAction("Login", "Account");

            var cart = _cartService.GetCart();

            // Загружаем настройки бизнеса
            var settings = await _businessSettingsService.LoadSettingsAsync();

            ViewBag.DeliveryCost = settings.DeliveryCost;
            ViewBag.FreeDeliveryThreshold = settings.FreeDeliveryThreshold;
            ViewBag.Packaging1 = settings.Packaging1;
            ViewBag.Packaging2_3 = settings.Packaging2_3;
            ViewBag.Packaging4_5 = settings.Packaging4_5;
            ViewBag.Packaging6_10 = settings.Packaging6_10;
            ViewBag.Packaging11Plus = settings.Packaging11Plus;

            System.Diagnostics.Debug.WriteLine($"DeliveryCost: {settings.DeliveryCost}");
            System.Diagnostics.Debug.WriteLine($"FreeDeliveryThreshold: {settings.FreeDeliveryThreshold}");
            System.Diagnostics.Debug.WriteLine($"Packaging1: {settings.Packaging1}");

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

            var cart = _cartService.GetCart();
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

            _cartService.SaveCart(cart);

            return Json(new { success = true, message = "Товар добавлен в корзину", cartCount = _cartService.GetCartCount() });
        }

        // POST: Cart/UpdateQuantity/5
        [HttpPost]
        public IActionResult UpdateQuantity(int id, int quantity)
        {
            if (!IsAuthenticated())
                return RedirectToAction("Login", "Account");

            if (quantity <= 0)
                return RemoveFromCart(id);

            var cart = _cartService.GetCart();
            var cartItem = cart.FirstOrDefault(item => item.ProductID == id);

            if (cartItem != null)
            {
                cartItem.Quantity = quantity;
                _cartService.SaveCart(cart);
            }

            return RedirectToAction("Index");
        }

        // POST: Cart/RemoveFromCart/5
        [HttpPost]
        public IActionResult RemoveFromCart(int id)
        {
            if (!IsAuthenticated())
                return RedirectToAction("Login", "Account");

            var cart = _cartService.GetCart();
            var cartItem = cart.FirstOrDefault(item => item.ProductID == id);

            if (cartItem != null)
            {
                cart.Remove(cartItem);
                _cartService.SaveCart(cart);
            }

            return RedirectToAction("Index");
        }

        public IActionResult GetCartCount()
        {
            var count = _cartService.GetCartCount();
            return Json(new { count });
        }
        //private List<CartItem> GetCart()
        //{
        //    var cartJson = HttpContext.Session.GetString("Cart");
        //    if (string.IsNullOrEmpty(cartJson))
        //        return new List<CartItem>();

        //    return JsonSerializer.Deserialize<List<CartItem>>(cartJson) ?? new List<CartItem>();
        //}

        //private void SaveCart(List<CartItem> cart)
        //{
        //    var cartJson = JsonSerializer.Serialize(cart);
        //    HttpContext.Session.SetString("Cart", cartJson);
        //}

        private bool IsAuthenticated()
        {
            return HttpContext.Session.GetInt32("UserID") != null;
        }
        [HttpPost]
        public async Task<IActionResult> ApplyPromoCode(string promoCode)
        {
            var cart = _cartService.GetCart();  // ← ИСПРАВЛЕНО: используем сервис

            if (!cart.Any())
            {
                TempData["PromoMessage"] = "Корзина пуста";
                TempData["PromoSuccess"] = "false";
                return RedirectToAction("Index");
            }

            if (string.IsNullOrEmpty(promoCode))
            {
                TempData["PromoMessage"] = "Введите промокод";
                TempData["PromoSuccess"] = "false";
                return RedirectToAction("Index");
            }

            var validation = await _promoCodeService.ValidatePromoCodeAsync(promoCode);
            if (!validation.IsValid)
            {
                TempData["PromoMessage"] = validation.Message;
                TempData["PromoSuccess"] = "false";
                return RedirectToAction("Index");
            }

            var settings = await _businessSettingsService.LoadSettingsAsync();
            var itemsTotal = cart.Sum(item => item.Price * item.Quantity);

            var discount = itemsTotal * (validation.DiscountPercent / 100);

            TempData["PromoMessage"] = validation.Message;
            TempData["PromoSuccess"] = "true";
            TempData["Discount"] = discount.ToString();
            TempData["AppliedPromoCode"] = promoCode;
            TempData["AppliedPromoCodeDiscount"] = validation.DiscountPercent.ToString();

            // Сохраняем в сессию для оформления заказа
            HttpContext.Session.SetString("AppliedPromoCode", promoCode);
            HttpContext.Session.SetInt32("AppliedPromoCodeId", validation.PromoCodeId ?? 0);
            HttpContext.Session.SetString("AppliedPromoCodeDiscount", validation.DiscountPercent.ToString());

            return RedirectToAction("Index");
        }
        public class ApplyPromoCodeRequest
        {
            public string PromoCode { get; set; } = string.Empty;
        }
        // POST: Cart/RepeatOrder
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RepeatOrder(int orderId)
        {
            // Проверяем авторизацию
            if (!IsAuthenticated())
            {
                return RedirectToAction("Login", "Account");
            }

            var userId = HttpContext.Session.GetInt32("UserID") ?? 0;

            // Находим заказ и проверяем, что он принадлежит текущему пользователю
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.OrderID == orderId && o.UserID == userId);

            if (order == null)
            {
                TempData["Error"] = "Заказ не найден";
                return RedirectToAction("Index", "Profile");
            }

            // Получаем текущую корзину
            var cart = _cartService.GetCart();
            int addedCount = 0;
            int notAvailableCount = 0;

            // Добавляем каждый товар из заказа в корзину
            foreach (var orderItem in order.OrderItems)
            {
                var product = orderItem.Product;
                if (product == null) continue;

                // Проверяем наличие на складе
                if (product.StockQuantity < orderItem.Quantity)
                {
                    notAvailableCount++;
                    continue;
                }

                var existingCartItem = cart.FirstOrDefault(item => item.ProductID == product.ProductID);

                if (existingCartItem != null)
                {
                    // Если товар уже есть в корзине, увеличиваем количество
                    existingCartItem.Quantity += orderItem.Quantity;
                }
                else
                {
                    // Добавляем новый товар в корзину
                    cart.Add(new CartItem
                    {
                        ProductID = product.ProductID,
                        ProductName = product.Name,
                        Price = product.Price,
                        Quantity = orderItem.Quantity,
                        ImageBase64 = product.PhotoBase64
                    });
                }
                addedCount++;
            }

            _cartService.SaveCart(cart);  // ← ИСПРАВЛЕНО

            // Формируем сообщение для пользователя
            if (notAvailableCount > 0)
            {
                TempData["Warning"] = $"Добавлено {addedCount} товаров. {notAvailableCount} товаров не добавлены (недостаточно на складе).";
            }
            else
            {
                TempData["Success"] = $"Заказ #{orderId} успешно повторён! {addedCount} товаров добавлено в корзину.";
            }

            return RedirectToAction("Index", "Cart");
        }   
    }
}