using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetShop.Data;
using PetShop.Models;
using System.Text.Json;
using Microsoft.AspNetCore.Antiforgery;
using PetShop.Services;

namespace PetShop.Controllers
{
    public class OrdersController : Controller
    {
        private readonly PetShopDbContext _context;
        private readonly BusinessSettingsService _businessSettingsService;
        private readonly CookieCartService _cartService;

        public OrdersController(PetShopDbContext context, BusinessSettingsService businessSettingsService, CookieCartService cartService)
        {
            _context = context;
            _businessSettingsService = businessSettingsService;
            _cartService = cartService;
        }

        // =================== СПИСОК ЗАКАЗОВ ===================
        // GET: Orders/Index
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
            {
                return RedirectToAction("Login", "Account");
            }

            if (!isAdmin)
            {
                return RedirectToAction("Index", "Profile");
            }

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

            var viewModel = await GetFilteredOrdersAsync(filter);
            var stats = await GetOrderStatsAsync();

            ViewBag.Clients = await _context.Users
                .Where(u => u.IsAdmin == false)
                .Select(u => new { u.UserID, u.FullName })
                .ToListAsync();

            ViewBag.Stats = stats;
            ViewBag.CurrentStatus = status;
            ViewBag.CurrentDateRange = dateRange;
            ViewBag.CurrentSortBy = sortBy;
            ViewBag.CurrentSortDesc = sortDesc;
            ViewBag.CurrentPageSize = pageSize;

            return View(viewModel);
        }

        private async Task<OrderStats> GetOrderStatsAsync()
        {
            var today = DateTime.Now.Date;
            var tomorrow = today.AddDays(1);

            var todayOrdersCount = await _context.Orders
                .Where(o => o.OrderDate >= today && o.OrderDate < tomorrow && o.Status != "Отменен")
                .CountAsync();

            // Проверяем, есть ли выполненные заказы
            var completedOrders = await _context.Orders
                .Where(o => o.Status == "Выполнен")
                .ToListAsync();

            decimal averageOrderValue = 0;
            if (completedOrders.Any())
            {
                averageOrderValue = completedOrders.Average(o => o.TotalAmount);
            }

            return new OrderStats
            {
                TodayOrdersCount = todayOrdersCount,
                AverageOrderValue = Math.Round(averageOrderValue, 2)
            };
        }

        // =================== ОФОРМЛЕНИЕ ЗАКАЗА ===================
        public async Task<IActionResult> Create()
        {
            var user = _context.Users.Find(HttpContext.Session.GetInt32("UserID"));
            var order = new Order
            {
                ShippingAddress = user?.Address ?? ""
            };
            // ===== ОТЛАДКА =====
            System.Diagnostics.Debug.WriteLine("=== CREATE POST START ===");
            System.Diagnostics.Debug.WriteLine($"ModelState.IsValid: {ModelState.IsValid}");
            System.Diagnostics.Debug.WriteLine($"ShippingAddress: {order.ShippingAddress}");

            if (!ModelState.IsValid)
            {
                foreach (var error in ModelState.Values.SelectMany(v => v.Errors))
                {
                    System.Diagnostics.Debug.WriteLine($"Model Error: {error.ErrorMessage}");
                }
            }
            // ===== КОНЕЦ ОТЛАДКИ =====
            if (!IsAuthenticated())
                return RedirectToAction("Login", "Account");

            var cart = _cartService.GetCart();
            if (!cart.Any())
                return RedirectToAction("Index", "Cart");

            var settings = await _businessSettingsService.LoadSettingsAsync();

            ViewBag.DeliveryCost = settings.DeliveryCost;
            ViewBag.FreeDeliveryThreshold = settings.FreeDeliveryThreshold;
            ViewBag.Packaging1 = settings.Packaging1;
            ViewBag.Packaging2_3 = settings.Packaging2_3;
            ViewBag.Packaging4_5 = settings.Packaging4_5;
            ViewBag.Packaging6_10 = settings.Packaging6_10;
            ViewBag.Packaging11Plus = settings.Packaging11Plus;

            var appliedDiscountPercent = HttpContext.Session.GetString("AppliedPromoCodeDiscount");
            if (!string.IsNullOrEmpty(appliedDiscountPercent))
            {
                var itemsTotal = cart.Sum(item => item.Price * item.Quantity);
                var discountPercent = decimal.Parse(appliedDiscountPercent);
                var discount = itemsTotal * (discountPercent / 100);

                ViewBag.Discount = discount;
                ViewBag.AppliedPromoCodeDiscount = discountPercent;
            }

            //var user = _context.Users.Find(HttpContext.Session.GetInt32("UserID"));
            //var order = new Order
            //{
            //    ShippingAddress = user?.Address ?? ""
            //};

            ViewBag.CartItems = cart;
            ViewBag.TotalAmount = cart.Sum(item => item.TotalPrice);

            // ===== ОТЛАДКА =====
            System.Diagnostics.Debug.WriteLine("=== CREATE POST END WITH ERRORS ===");
            // ===== КОНЕЦ ОТЛАДКИ =====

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

            var cart = _cartService.GetCart();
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

                    var settings = await _businessSettingsService.LoadSettingsAsync();

                    var deliveryCost = itemsTotal >= settings.FreeDeliveryThreshold ? 0 : settings.DeliveryCost;

                    decimal packagingCost = 0;
                    if (itemsCount == 1) packagingCost = settings.Packaging1;
                    else if (itemsCount <= 3) packagingCost = settings.Packaging2_3;
                    else if (itemsCount <= 5) packagingCost = settings.Packaging4_5;
                    else if (itemsCount <= 10) packagingCost = settings.Packaging6_10;
                    else packagingCost = settings.Packaging11Plus;

                    order.UserID = HttpContext.Session.GetInt32("UserID") ?? 0;
                    order.OrderDate = DateTime.Now;
                    order.DeliveryCost = deliveryCost;
                    order.PackagingCost = packagingCost;
                    order.TotalAmount = itemsTotal + deliveryCost + packagingCost;
                    order.Status = "Принят";

                    var appliedPromoCode = HttpContext.Session.GetString("AppliedPromoCode");
                    var appliedPromoCodeId = HttpContext.Session.GetInt32("AppliedPromoCodeId");
                    var appliedDiscountPercent = HttpContext.Session.GetString("AppliedPromoCodeDiscount");

                    if (!string.IsNullOrEmpty(appliedPromoCode) && appliedPromoCodeId.HasValue)
                    {
                        var discountPercent = decimal.Parse(appliedDiscountPercent);
                        order.PromoCodeId = appliedPromoCodeId;

                        var discount = itemsTotal * (discountPercent / 100);
                        order.DiscountAmount = discount;
                        order.TotalAmount -= discount;

                        HttpContext.Session.Remove("AppliedPromoCode");
                        HttpContext.Session.Remove("AppliedPromoCodeId");
                        HttpContext.Session.Remove("AppliedPromoCodeDiscount");
                    }

                    _context.Orders.Add(order);
                    await _context.SaveChangesAsync();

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

                    // ===== ОТЛАДКА =====
                    System.Diagnostics.Debug.WriteLine("Before clearing cart");
                    // ===== КОНЕЦ ОТЛАДКИ =====

                    _cartService.ClearCart();

                    // ===== ОТЛАДКА =====
                    System.Diagnostics.Debug.WriteLine("After clearing cart, before redirect");
                    // ===== КОНЕЦ ОТЛАДКИ =====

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

            var userId = HttpContext.Session.GetInt32("UserID");
            bool isAdmin = HttpContext.Session.GetString("IsAdmin") == "true";

            if (!isAdmin && order.UserID != userId)
                return Forbid();

            return View(order);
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

            if (!string.IsNullOrEmpty(filter.Status) && filter.Status != "Все")
            {
                query = query.Where(o => o.Status == filter.Status);
            }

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

            if (filter.DateRange == "custom" && filter.CustomStartDate.HasValue)
            {
                var endDate = filter.CustomEndDate ?? DateTime.Now;
                query = query.Where(o => o.OrderDate >= filter.CustomStartDate.Value && o.OrderDate <= endDate);
            }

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

            if (filter.MinAmount.HasValue)
            {
                query = query.Where(o => o.TotalAmount >= filter.MinAmount.Value);
            }
            if (filter.MaxAmount.HasValue)
            {
                query = query.Where(o => o.TotalAmount <= filter.MaxAmount.Value);
            }

            if (!string.IsNullOrEmpty(filter.SearchTerm) && int.TryParse(filter.SearchTerm, out var orderId))
            {
                query = query.Where(o => o.OrderID == orderId);
            }

            query = filter.SortBy switch
            {
                "id" => filter.SortDesc ? query.OrderByDescending(o => o.OrderID) : query.OrderBy(o => o.OrderID),
                "amount" => filter.SortDesc ? query.OrderByDescending(o => o.TotalAmount) : query.OrderBy(o => o.TotalAmount),
                "date" => filter.SortDesc ? query.OrderByDescending(o => o.OrderDate) : query.OrderBy(o => o.OrderDate),
                "status" => filter.SortDesc ? query.OrderByDescending(o => o.Status) : query.OrderBy(o => o.Status),
                _ => query.OrderByDescending(o => o.OrderDate)
            };

            var totalCount = await query.CountAsync();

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
                PageSize = 10000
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

            var activitySum = new int[7, 24];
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
                    double avgValue = Math.Round((double)activitySum[d, h] / totalWeeks, 1);
                    allData.Add(avgValue);
                    labels.Add(h % 6 == 0 ? $"{h}:00" : "");
                }
            }

            return Json(new
            {
                data = allData,
                labels = labels,
                dayLabels = dayLabels,
                maxValue = allData.Max(),
                isEmpty = false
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