using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetShop.Data;
using PetShop.Models;
using System.Text.Json;
using Microsoft.AspNetCore.Antiforgery;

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
        public async Task<IActionResult> Index(
            string status = "",
            string dateRange = "",
            DateTime? customStart = null,
            DateTime? customEnd = null,
            string customerSearch = "",
            decimal? minAmount = null,
            decimal? maxAmount = null,
            string searchTerm = "",
            string sortBy = "date",
            bool sortDesc = true,
            int page = 1,
            int pageSize = 10)
                {
                    int? userId = HttpContext.Session.GetInt32("UserID");
                    bool isAdmin = HttpContext.Session.GetString("IsAdmin") == "true";

                    if (userId == null)
                        return RedirectToAction("Login", "Account");

                    var filter = new OrderFilter
                    {
                        Status = status,
                        DateRange = dateRange,
                        CustomStartDate = customStart,
                        CustomEndDate = customEnd,
                        CustomerSearch = customerSearch,
                        MinAmount = minAmount,
                        MaxAmount = maxAmount,
                        SearchTerm = searchTerm,
                        SortBy = sortBy,
                        SortDesc = sortDesc,
                        Page = page,
                        PageSize = pageSize
                    };

                    // Если не админ, показываем только свои заказы
                    if (!isAdmin)
                    {
                        filter.UserId = userId;
                    }

                    var viewModel = await GetFilteredOrdersAsync(filter);
                    var stats = await GetOrderStatsAsync();

                    // Список клиентов для фильтра (только для админа)
                    if (isAdmin)
                    {
                        ViewBag.Clients = await _context.Users
                            .Where(u => u.IsAdmin == false)
                            .Select(u => new { u.UserID, u.FullName })
                            .ToListAsync();
                    }

                    ViewBag.Stats = stats;
                    ViewBag.CurrentStatus = status;
                    ViewBag.CurrentDateRange = dateRange;
                    ViewBag.CurrentSortBy = sortBy;
                    ViewBag.CurrentSortDesc = sortDesc;
                    ViewBag.CurrentPageSize = pageSize;

                    return View(viewModel);
                }
        /// <summary>
        /// Получить статистику по заказам
        /// </summary>
        private async Task<OrderStats> GetOrderStatsAsync()
        {
            var today = DateTime.Now.Date;
            var tomorrow = today.AddDays(1);

            // Заказы сегодня
            var todayOrdersCount = await _context.Orders
                .Where(o => o.OrderDate >= today && o.OrderDate < tomorrow && o.Status != "Отменен")
                .CountAsync();

            // Средний чек за всё время (только выполненные заказы)
            var averageOrderValue = await _context.Orders
                .Where(o => o.Status == "Выполнен")
                .AverageAsync(o => o.TotalAmount);

            return new OrderStats
            {
                TodayOrdersCount = todayOrdersCount,
                AverageOrderValue = Math.Round(averageOrderValue, 2)
            };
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
                    var itemsTotal = cart.Sum(item => item.TotalPrice);
                    var itemsCount = cart.Sum(item => item.Quantity);

                    // Расчёт доставки
                    var deliveryCost = itemsTotal >= 100 ? 0 : 7m;

                    // Расчёт упаковки
                    decimal packagingCost = 0;
                    if (itemsCount == 1) packagingCost = 1.00m;
                    else if (itemsCount <= 3) packagingCost = 1.50m;
                    else if (itemsCount <= 5) packagingCost = 2.00m;
                    else if (itemsCount <= 10) packagingCost = 3.00m;
                    else packagingCost = 5.00m;

                    order.UserID = HttpContext.Session.GetInt32("UserID") ?? 0;
                    order.OrderDate = DateTime.Now;
                    order.DeliveryCost = deliveryCost;
                    order.PackagingCost = packagingCost;
                    order.TotalAmount = itemsTotal + deliveryCost + packagingCost;
                    order.Status = "Принят";

                    _context.Orders.Add(order);
                    await _context.SaveChangesAsync();

                    // Добавляем товары из корзины в заказ
                    foreach (var cartItem in cart)
                    {
                        var product = await _context.Products.FindAsync(cartItem.ProductID);
                        if (product != null)
                        {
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
        //[HttpPost]
        //[IgnoreAntiforgeryToken]
        //public async Task<IActionResult> UpdateStatus(int id, string status)
        //{
        //    try
        //    {
        //        System.Diagnostics.Debug.WriteLine($"=== UpdateStatus вызван: id={id}, status={status}");

        //        var order = await _context.Orders.FindAsync(id);
        //        if (order == null)
        //        {
        //            System.Diagnostics.Debug.WriteLine("Заказ не найден");
        //            return Json(new { success = false, message = "Заказ не найден" });
        //        }

        //        System.Diagnostics.Debug.WriteLine($"Текущий статус: {order.Status}, новый: {status}");
        //        order.Status = status;

        //        await _context.SaveChangesAsync();
        //        System.Diagnostics.Debug.WriteLine("Статус успешно обновлён");

        //        return Json(new { success = true });
        //    }
        //    catch (Exception ex)
        //    {
        //        System.Diagnostics.Debug.WriteLine($"ОШИБКА: {ex.Message}");
        //        System.Diagnostics.Debug.WriteLine($"СТЕК: {ex.StackTrace}");
        //        return Json(new { success = false, message = ex.Message });
        //    }
        //}
        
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
        /// <summary>
        /// Получить отфильтрованные заказы с пагинацией
        /// </summary>
        private async Task<OrderListViewModel> GetFilteredOrdersAsync(OrderFilter filter)
        {
            var query = _context.Orders
                .Include(o => o.User)
                .AsQueryable();

            // Фильтр по статусу
            if (!string.IsNullOrEmpty(filter.Status) && filter.Status != "Все")
            {
                query = query.Where(o => o.Status == filter.Status);
            }

            // Фильтр по дате
            if (filter.DateRange != "custom" && !string.IsNullOrEmpty(filter.DateRange))
            {
                var today = DateTime.Now.Date;
                switch (filter.DateRange)
                {
                    case "today":
                        query = query.Where(o => o.OrderDate >= today);
                        break;
                    case "week":
                        query = query.Where(o => o.OrderDate >= today.AddDays(-7));
                        break;
                    case "month":
                        query = query.Where(o => o.OrderDate >= today.AddDays(-30));
                        break;
                    case "year":
                        query = query.Where(o => o.OrderDate >= today.AddDays(-365));
                        break;
                }
            }

            // Своя дата
            if (filter.DateRange == "custom" && filter.CustomStartDate.HasValue)
            {
                var endDate = filter.CustomEndDate ?? DateTime.Now;
                query = query.Where(o => o.OrderDate >= filter.CustomStartDate.Value && o.OrderDate <= endDate);
            }

            // Фильтр по клиенту
            if (filter.UserId.HasValue)
            {
                query = query.Where(o => o.UserID == filter.UserId.Value);
            }
            else if (!string.IsNullOrEmpty(filter.CustomerSearch))
            {
                query = query.Where(o => o.User != null &&
                    (o.User.FullName.Contains(filter.CustomerSearch) ||
                     o.User.Email.Contains(filter.CustomerSearch)));
            }

            // Фильтр по сумме
            if (filter.MinAmount.HasValue)
            {
                query = query.Where(o => o.TotalAmount >= filter.MinAmount.Value);
            }
            if (filter.MaxAmount.HasValue)
            {
                query = query.Where(o => o.TotalAmount <= filter.MaxAmount.Value);
            }

            // Поиск по номеру заказа
            if (!string.IsNullOrEmpty(filter.SearchTerm) && int.TryParse(filter.SearchTerm, out var orderId))
            {
                query = query.Where(o => o.OrderID == orderId);
            }

            // Сортировка
            query = filter.SortBy switch
            {
                "id" => filter.SortDesc ? query.OrderByDescending(o => o.OrderID) : query.OrderBy(o => o.OrderID),
                "amount" => filter.SortDesc ? query.OrderByDescending(o => o.TotalAmount) : query.OrderBy(o => o.TotalAmount),
                "date" => filter.SortDesc ? query.OrderByDescending(o => o.OrderDate) : query.OrderBy(o => o.OrderDate),
                "status" => filter.SortDesc ? query.OrderByDescending(o => o.Status) : query.OrderBy(o => o.Status),
                _ => query.OrderByDescending(o => o.OrderDate)
            };

            // Подсчёт общего количества
            var totalCount = await query.CountAsync();

            // Пагинация
            var orders = await query
                .Skip((filter.Page - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .Select(o => new OrderListItem
                {
                    OrderId = o.OrderID,
                    UserId = o.UserID,
                    CustomerName = o.User != null ? o.User.FullName : "Неизвестный",
                    CustomerEmail = o.User != null ? o.User.Email : "",
                    OrderDate = o.OrderDate,
                    TotalAmount = o.TotalAmount,
                    Status = o.Status,
                    ItemsCount = o.OrderItems.Sum(oi => oi.Quantity)
                })
                .ToListAsync();

            return new OrderListViewModel
            {
                Orders = orders,
                TotalCount = totalCount,
                PageSize = filter.PageSize,
                CurrentPage = filter.Page
            };
        }

        [HttpPost]
[IgnoreAntiforgeryToken]
public async Task<IActionResult> UpdateStatus(int id, string status)
{
    try
    {
        System.Diagnostics.Debug.WriteLine($"=== UpdateStatus вызван: id={id}, status={status}");
        
        var order = await _context.Orders.FindAsync(id);
        if (order == null)
        {
            return Json(new { success = false, message = "Заказ не найден" });
        }
        
        order.Status = status;
        await _context.SaveChangesAsync();
        
        return Json(new { success = true });
    }
    catch (Exception ex)
    {
        return Json(new { success = false, message = ex.Message });
    }
}

        // Модель для запроса (добавь в контроллер или отдельный файл)
        public class UpdateStatusRequest
        {
            public int Id { get; set; }
            public string Status { get; set; } = string.Empty;
        }
        /// <summary>
        /// Экспорт заказов в CSV
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> ExportOrders(
            string status = "",
            string dateRange = "",
            string searchTerm = "")
        {
            var filter = new OrderFilter
            {
                Status = status,
                DateRange = dateRange,
                SearchTerm = searchTerm,
                Page = 1,
                PageSize = 10000 // Без ограничений для экспорта
            };

            var viewModel = await GetFilteredOrdersAsync(filter);

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("ID;Дата;Клиент;Сумма;Статус");

            foreach (var order in viewModel.Orders)
            {
                sb.AppendLine($"{order.OrderId};{order.OrderDate:dd.MM.yyyy HH:mm};{order.CustomerName};{order.TotalAmount};{order.Status}");
            }

            var bytes = System.Text.Encoding.UTF8.GetBytes(sb.ToString());
            var bom = System.Text.Encoding.UTF8.GetPreamble();
            var result = bom.Concat(bytes).ToArray();

            return File(result, "text/csv", $"Заказы_{DateTime.Now:yyyy-MM-dd_HH-mm}.csv");
        }


        [HttpGet]
        public async Task<IActionResult> GetOrdersJson(
            string status = "",
            string dateRange = "",
            string customerSearch = "",
            decimal? minAmount = null,
            decimal? maxAmount = null,
            string searchTerm = "",
            string sortBy = "date",
            bool sortDesc = true,
            int page = 1,
            int pageSize = 10)
        {
            int? userId = HttpContext.Session.GetInt32("UserID");
            bool isAdmin = HttpContext.Session.GetString("IsAdmin") == "true";

            var filter = new OrderFilter
            {
                Status = status,
                DateRange = dateRange,
                CustomerSearch = customerSearch,
                MinAmount = minAmount,
                MaxAmount = maxAmount,
                SearchTerm = searchTerm,
                SortBy = sortBy,
                SortDesc = sortDesc,
                Page = page,
                PageSize = pageSize
            };

            if (!isAdmin && userId.HasValue)
            {
                filter.UserId = userId;
            }

            var viewModel = await GetFilteredOrdersAsync(filter);
            var stats = await GetOrderStatsAsync();

            return Json(new
            {
                success = true,
                orders = viewModel.Orders,
                totalCount = viewModel.TotalCount,
                totalPages = viewModel.TotalPages,
                currentPage = viewModel.CurrentPage,
                stats = new
                {
                    todayOrdersCount = stats.TodayOrdersCount,
                    averageOrderValue = stats.AverageOrderValue
                }
            });
        }
        [HttpGet]
        public async Task<IActionResult> GetHourlyActivity()
        {
            var orderDates = await _context.Orders
                .Where(o => o.Status != "Отменен")
                .Select(o => o.OrderDate)
                .ToListAsync();

            // Создаем пустую структуру на 168 часов (7 дней * 24 часа)
            var activitySum = new int[7, 24];

            // Если данных нет, totalWeeks = 1 (чтобы не делить на 0 и показать пустую сетку)
            double totalWeeks = 1;

            if (orderDates.Any())
            {
                var minDate = orderDates.Min();
                var maxDate = orderDates.Max();
                totalWeeks = Math.Max(1.0, Math.Ceiling((maxDate - minDate).TotalDays / 7.0));

                foreach (var date in orderDates)
                {
                    int dayIndex = ((int)date.DayOfWeek + 6) % 7;
                    activitySum[dayIndex, date.Hour]++;
                }
            }

            var allData = new List<double>();
            var labels = new List<string>();
            var dayLabels = new List<object>();
            var dayNames = new[] { "Пн", "Вт", "Ср", "Чт", "Пт", "Сб", "Вс" };

            for (int d = 0; d < 7; d++)
            {
                dayLabels.Add(new { index = d * 24, name = dayNames[d] });
                for (int h = 0; h < 24; h++)
                {
                    // Используем double для плавности, если заказов мало (например, 0.5 заказа в неделю)
                    double avgValue = Math.Round((double)activitySum[d, h] / totalWeeks, 1);
                    allData.Add(avgValue);

                    // Метки только для кратных 6 часам
                    labels.Add(h % 6 == 0 ? $"{h}:00" : "");
                }
            }

            return Json(new
            {
                data = allData,
                labels = labels,
                dayLabels = dayLabels,
                maxValue = allData.Max(),
                isEmpty = false // Всегда разрешаем отрисовку сетки
            });
        }
        private string GetDayOfWeekRu(DateTime date)
        {
            return date.DayOfWeek switch
            {
                DayOfWeek.Monday => "Понедельник",
                DayOfWeek.Tuesday => "Вторник",
                DayOfWeek.Wednesday => "Среда",
                DayOfWeek.Thursday => "Четверг",
                DayOfWeek.Friday => "Пятница",
                DayOfWeek.Saturday => "Суббота",
                DayOfWeek.Sunday => "Воскресенье",
                _ => ""
            };
        }
    }
}