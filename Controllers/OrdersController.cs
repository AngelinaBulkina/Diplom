using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetShop.Data;
using PetShop.Models;
using System.Text.Json;

namespace PetShop.Controllers
{
    public class OrdersController : Controller
    {
        private readonly PetShopDbContext _context;

        public OrdersController(PetShopDbContext context)
        {
            _context = context;
        }

        // =================== СПИСОК ЗАКАЗОВ ===================
        public async Task<IActionResult> Index()
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            bool isAdmin = HttpContext.Session.GetString("IsAdmin") == "true";

            if (userId == null)
                return RedirectToAction("Login", "Account");

            var query = _context.Orders
                .Include(o => o.User)
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Product)
                .OrderByDescending(o => o.OrderDate)
                .AsQueryable();

            if (!isAdmin)
                query = query.Where(o => o.UserID == userId);

            return View(await query.ToListAsync());
        }

        // =================== ОФОРМЛЕНИЕ ЗАКАЗА ===================
        public IActionResult Create()
        {
            if (!IsAuthenticated())
                return RedirectToAction("Login", "Account");

            var cart = GetCart();
            if (!cart.Any())
                return RedirectToAction("Index", "Cart");

            // Предзаполняем адрес доставки из профиля пользователя
            var user = _context.Users.Find(HttpContext.Session.GetInt32("UserID"));
            var order = new Order
            {
                ShippingAddress = user?.Address ?? ""
            };

            ViewBag.CartItems = cart;
            ViewBag.TotalAmount = cart.Sum(item => item.TotalPrice);

            return View(order);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Order order)
        {
            if (!IsAuthenticated())
                return RedirectToAction("Login", "Account");

            var cart = GetCart();
            if (!cart.Any())
            {
                ModelState.AddModelError("", "Корзина пуста");
                return RedirectToAction("Index", "Cart");
            }

            if (ModelState.IsValid)
            {
                try
                {
                    order.UserID = HttpContext.Session.GetInt32("UserID") ?? 0;
                    order.OrderDate = DateTime.Now;
                    order.TotalAmount = cart.Sum(item => item.TotalPrice);
                    order.Status = "Принят";

                    _context.Orders.Add(order);
                    await _context.SaveChangesAsync();

                    // Добавляем товары из корзины в заказ
                    foreach (var cartItem in cart)
                    {
                        var product = await _context.Products.FindAsync(cartItem.ProductID);
                        if (product != null)
                        {
                            // Обновляем количество на складе
                            product.StockQuantity -= cartItem.Quantity;

                            var orderItem = new OrderItem
                            {
                                OrderID = order.OrderID,
                                ProductID = cartItem.ProductID,
                                Quantity = cartItem.Quantity,
                                Price = cartItem.Price
                            };

                            _context.OrderItems.Add(orderItem);
                        }
                    }

                    await _context.SaveChangesAsync();

                    // Очищаем корзину
                    ClearCart();

                    return RedirectToAction("Confirm", new { id = order.OrderID });
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", $"Ошибка при создании заказа: {ex.Message}");
                }
            }

            ViewBag.CartItems = cart;
            ViewBag.TotalAmount = cart.Sum(item => item.TotalPrice);
            return View(order);
        }

        // =================== ПОДТВЕРЖДЕНИЕ ЗАКАЗА ===================
        public async Task<IActionResult> Confirm(int id)
        {
            var order = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.OrderID == id);

            if (order == null)
                return NotFound();

            // Проверяем, что пользователь просматривает свой заказ или является админом
            var userId = HttpContext.Session.GetInt32("UserID");
            bool isAdmin = HttpContext.Session.GetString("IsAdmin") == "true";

            if (!isAdmin && order.UserID != userId)
                return Forbid();

            return View(order);
        }

        // =================== ДЕТАЛИ ЗАКАЗА ===================
        public async Task<IActionResult> Details(int id)
        {
            var order = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.OrderID == id);

            if (order == null)
                return NotFound();

            // Проверяем права доступа
            var userId = HttpContext.Session.GetInt32("UserID");
            bool isAdmin = HttpContext.Session.GetString("IsAdmin") == "true";

            if (!isAdmin && order.UserID != userId)
                return Forbid();

            return View(order);
        }

        // =================== ИЗМЕНЕНИЕ СТАТУСА (для админа) ===================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string status)
        {
            if (!IsAdmin())
                return Forbid();

            var order = await _context.Orders.FindAsync(id);
            if (order == null)
                return NotFound();

            order.Status = status;
            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }

        private List<CartItem> GetCart()
        {
            var cartJson = HttpContext.Session.GetString("Cart");
            if (string.IsNullOrEmpty(cartJson))
                return new List<CartItem>();

            return JsonSerializer.Deserialize<List<CartItem>>(cartJson) ?? new List<CartItem>();
        }

        private void ClearCart()
        {
            HttpContext.Session.Remove("Cart");
        }

        private bool IsAuthenticated()
        {
            return HttpContext.Session.GetInt32("UserID") != null;
        }

        private bool IsAdmin()
        {
            return HttpContext.Session.GetString("IsAdmin") == "true";
        }
    }
}