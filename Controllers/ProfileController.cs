using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetShop.Data;
using PetShop.Models;
using PetShop.Helpers;

namespace PetShop.Controllers
{
    public class ProfileController : Controller
    {
        private readonly PetShopDbContext _context;

        public ProfileController(PetShopDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Проверка авторизации пользователя
        /// </summary>
        private bool IsAuthenticated()
        {
            return HttpContext.Session.GetInt32("UserID") != null;
        }

        /// <summary>
        /// Проверка, что пользователь не администратор
        /// (личный кабинет только для обычных пользователей)
        /// </summary>
        private bool IsRegularUser()
        {
            var isAdmin = HttpContext.Session.GetString("IsAdmin");
            return IsAuthenticated() && isAdmin != "true";
        }

        /// <summary>
        /// Получить ID текущего пользователя из сессии
        /// </summary>
        private int GetCurrentUserId()
        {
            return HttpContext.Session.GetInt32("UserID") ?? 0;
        }

        // GET: Profile/Index
        public async Task<IActionResult> Index(string tab = "profile", string status = "", int page = 1, int pageSize = 10)
        {
            // Проверяем авторизацию
            if (!IsAuthenticated())
            {
                return RedirectToAction("Login", "Account");
            }

            // Администратор не должен иметь доступ к личному кабинету
            if (HttpContext.Session.GetString("IsAdmin") == "true")
            {
                return RedirectToAction("Dashboard", "Admin");
            }

            var userId = GetCurrentUserId();
            var user = await _context.Users.FindAsync(userId);

            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            // Статистика по заказам пользователя
            var ordersStats = await _context.Orders
                .Where(o => o.UserID == userId && o.Status != "Отменен")
                .GroupBy(o => o.UserID)
                .Select(g => new
                {
                    OrdersCount = g.Count(),
                    TotalSpent = g.Sum(o => o.TotalAmount)
                })
                .FirstOrDefaultAsync();

            var model = new ProfileViewModel
            {
                UserId = user.UserID,
                FullName = user.FullName,
                Email = user.Email,
                Phone = user.Phone,
                Address = user.Address,
                RegistrationDate = user.RegistrationDate,
                OrdersCount = ordersStats?.OrdersCount ?? 0,
                TotalSpent = ordersStats?.TotalSpent ?? 0
            };

            // Загружаем заказы для вкладки
            var ordersQuery = _context.Orders.Where(o => o.UserID == userId);

            if (!string.IsNullOrEmpty(status) && status != "Все")
            {
                ordersQuery = ordersQuery.Where(o => o.Status == status);
            }

            ordersQuery = ordersQuery.OrderByDescending(o => o.OrderDate);
            var totalCount = await ordersQuery.CountAsync();

            var orders = await ordersQuery
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(o => new UserOrderListItem
                {
                    OrderID = o.OrderID,
                    OrderDate = o.OrderDate,
                    TotalAmount = o.TotalAmount,
                    Status = o.Status,
                    ItemsCount = o.OrderItems.Sum(oi => oi.Quantity)
                })
                .ToListAsync();

            ViewBag.Orders = orders;
            ViewBag.CurrentStatus = status;
            ViewBag.CurrentPage = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalPages = (int)Math.Ceiling((double)totalCount / pageSize);
            ViewBag.ActiveTab = tab;
            ViewBag.ChangePasswordModel = new ChangePasswordViewModel();

            return View(model);
        }   
        // GET: Profile/Orders
        public async Task<IActionResult> Orders(string status = "", int page = 1, int pageSize = 10)
        {
            // Проверяем авторизацию
            if (!IsAuthenticated())
            {
                return RedirectToAction("Login", "Account");
            }

            // Администратор не должен иметь доступ
            if (HttpContext.Session.GetString("IsAdmin") == "true")
            {
                return RedirectToAction("Dashboard", "Admin");
            }

            var userId = GetCurrentUserId();

            // Базовый запрос — только заказы текущего пользователя
            var query = _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .Where(o => o.UserID == userId);

            // Фильтрация по статусу
            if (!string.IsNullOrEmpty(status) && status != "Все")
            {
                query = query.Where(o => o.Status == status);
            }

            // Сортировка по дате (сначала новые)
            query = query.OrderByDescending(o => o.OrderDate);

            // Подсчёт общего количества для пагинации
            var totalCount = await query.CountAsync();

            // Пагинация
            var orders = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(o => new
                {
                    o.OrderID,
                    o.OrderDate,
                    o.TotalAmount,
                    o.Status,
                    ItemsCount = o.OrderItems.Sum(oi => oi.Quantity)
                })
                .ToListAsync();

            // Список статусов для фильтра
            var statuses = new List<string> { "Все", "Принят", "Сформирован", "Готов к выдаче", "Выполнен", "Отменен" };
            ViewBag.Statuses = statuses;
            ViewBag.CurrentStatus = status;
            ViewBag.CurrentPage = page;
            ViewBag.PageSize = pageSize;
            ViewBag.TotalPages = (int)Math.Ceiling((double)totalCount / pageSize);
            ViewBag.TotalCount = totalCount;

            return View(orders);
        }

        // GET: Profile/OrderDetails/5
        public async Task<IActionResult> OrderDetails(int id)
        {
            // Проверяем авторизацию
            if (!IsAuthenticated())
            {
                return RedirectToAction("Login", "Account");
            }

            var userId = GetCurrentUserId();

            // Находим заказ и проверяем, что он принадлежит текущему пользователю
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.OrderID == id && o.UserID == userId);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }
        // POST: Profile/UpdateProfile
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(ProfileViewModel model)
        {
            // Проверяем авторизацию
            if (!IsAuthenticated())
            {
                return RedirectToAction("Login", "Account");
            }

            // Проверяем, что ID пользователя совпадает с ID в сессии
            if (model.UserId != GetCurrentUserId())
            {
                return Forbid();
            }

            if (ModelState.IsValid)
            {
                var user = await _context.Users.FindAsync(model.UserId);
                if (user == null)
                {
                    return NotFound();
                }

                // Обновляем только разрешённые поля
                user.FullName = model.FullName;
                user.Email = model.Email;
                user.Phone = model.Phone;
                user.Address = model.Address;

                await _context.SaveChangesAsync();

                // Обновляем данные в сессии
                HttpContext.Session.SetString("UserName", user.FullName);

                TempData["ProfileSuccess"] = "Данные успешно обновлены!";
                return RedirectToAction("Index");
            }

            // Если модель не валидна, возвращаемся с ошибками
            return RedirectToAction("Index");
        }

        // POST: Profile/ChangePassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            // Проверяем авторизацию
            if (!IsAuthenticated())
            {
                return RedirectToAction("Login", "Account");
            }

            // Если модель не валидна, показываем ошибки
            if (!ModelState.IsValid)
            {
                var errors = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage);
                TempData["PasswordError"] = string.Join("; ", errors);
                return RedirectToAction("Index", new { tab = "profile" });
            }

            var userId = GetCurrentUserId();
            var user = await _context.Users.FindAsync(userId);

            if (user == null)
            {
                return NotFound();
            }

            // Проверяем текущий пароль
            if (!PasswordHelper.VerifyPassword(model.CurrentPassword, user.Password))
            {
                TempData["PasswordError"] = "Неверный текущий пароль";
                return RedirectToAction("Index", new { tab = "profile" });
            }

            // Хешируем и сохраняем новый пароль
            user.Password = PasswordHelper.HashPassword(model.NewPassword);
            await _context.SaveChangesAsync();

            TempData["PasswordSuccess"] = "Пароль успешно изменён!";
            return RedirectToAction("Index", new { tab = "profile" });
        }
        // Вспомогательный метод для получения модели профиля
        private async Task<ProfileViewModel> GetProfileModel(int userId)
        {
            var user = await _context.Users.FindAsync(userId);
            var ordersStats = await _context.Orders
                .Where(o => o.UserID == userId && o.Status != "Отменен")
                .GroupBy(o => o.UserID)
                .Select(g => new
                {
                    OrdersCount = g.Count(),
                    TotalSpent = g.Sum(o => o.TotalAmount)
                })
                .FirstOrDefaultAsync();

            return new ProfileViewModel
            {
                UserId = user.UserID,
                FullName = user.FullName,
                Email = user.Email,
                Phone = user.Phone,
                Address = user.Address,
                RegistrationDate = user.RegistrationDate,
                OrdersCount = ordersStats?.OrdersCount ?? 0,
                TotalSpent = ordersStats?.TotalSpent ?? 0
            };
        }
        // GET: Profile/GetUserOrdersJson
        [HttpGet]
        public async Task<IActionResult> GetUserOrdersJson(string status = "", int page = 1, int pageSize = 10)
        {
            // Проверяем авторизацию
            if (!IsAuthenticated())
            {
                return Json(new { success = false, message = "Не авторизован" });
            }

            var userId = GetCurrentUserId();

            // Базовый запрос — только заказы текущего пользователя
            var query = _context.Orders
                .Include(o => o.OrderItems)
                .Where(o => o.UserID == userId);

            // Фильтрация по статусу
            if (!string.IsNullOrEmpty(status) && status != "Все")
            {
                query = query.Where(o => o.Status == status);
            }

            // Сортировка по дате (сначала новые)
            query = query.OrderByDescending(o => o.OrderDate);

            // Подсчёт общего количества для пагинации
            var totalCount = await query.CountAsync();

            // Пагинация
            var orders = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(o => new UserOrderListItem
                {
                    OrderID = o.OrderID,
                    OrderDate = o.OrderDate,
                    TotalAmount = o.TotalAmount,
                    Status = o.Status,
                    ItemsCount = o.OrderItems.Sum(oi => oi.Quantity)
                })
                .ToListAsync();

            var totalPages = (int)Math.Ceiling((double)totalCount / pageSize);

            return Json(new
            {
                success = true,
                orders = orders,
                totalCount = totalCount,
                totalPages = totalPages,
                currentPage = page
            });
        }
        // GET: Profile/GetViewHistory
        [HttpGet]
        public async Task<IActionResult> GetViewHistory()
        {
            // Проверяем авторизацию
            if (!IsAuthenticated())
            {
                return Json(new { success = false, message = "Не авторизован" });
            }

            var userId = GetCurrentUserId();

            var history = await _context.ProductViewHistories
                .Include(h => h.Product)
                .ThenInclude(p => p.Category)
                .Where(h => h.UserId == userId)
                .OrderByDescending(h => h.ViewedAt)
                .Take(10)
                .Select(h => new ViewHistoryViewModel
                {
                    ProductId = h.ProductId,
                    ProductName = h.Product != null ? h.Product.Name : "Товар удалён",
                    Price = h.Product != null ? h.Product.Price : 0,
                    PhotoBase64 = h.Product != null ? h.Product.PhotoBase64 : null,
                    ViewedAt = h.ViewedAt,
                    CategoryName = h.Product != null && h.Product.Category != null ? h.Product.Category.Name : "",
                    StockQuantity = h.Product != null ? h.Product.StockQuantity : 0
                })
                .ToListAsync();

            return Json(new { success = true, history = history });
        }
        // POST: Profile/ClearViewHistory
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ClearViewHistory()
        {
            // Проверяем авторизацию
            if (!IsAuthenticated())
            {
                return Json(new { success = false, message = "Не авторизован" });
            }

            var userId = GetCurrentUserId();

            // Удаляем все записи истории для этого пользователя
            var history = await _context.ProductViewHistories
                .Where(h => h.UserId == userId)
                .ToListAsync();

            _context.ProductViewHistories.RemoveRange(history);
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "История очищена" });
        }
    }
}
