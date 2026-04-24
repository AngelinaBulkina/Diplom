using DinkToPdf;
using DinkToPdf.Contracts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using PetShop.Data;
using PetShop.Models;
using PetShop.Services;


namespace PetShop.Controllers
{
    public class ReportsController : Controller
    {
        private readonly PetShopDbContext _context;
        private readonly BusinessSettingsService _settingsService;

        public ReportsController(PetShopDbContext context, BusinessSettingsService settingsService)
        {
            _context = context;
            _settingsService = settingsService;
        }

        /// <summary>
        /// Проверка прав администратора
        /// </summary>
        private bool IsAdmin()
        {
            return HttpContext.Session.GetString("IsAdmin") == "true";
        }

        /// <summary>
        /// Главная страница отчётов
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Index(string period = "month", DateTime? customStart = null, DateTime? customEnd = null)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Login", "Account");
            }

            // Получаем даты для выбранного периода
            var (startDate, endDate) = GetDateRange(period, customStart, customEnd);

            ViewBag.SelectedPeriod = period;
            ViewBag.StartDate = startDate.ToString("yyyy-MM-dd");
            ViewBag.EndDate = endDate.ToString("yyyy-MM-dd");

            return View();
        }

        private (DateTime startDate, DateTime endDate) GetDateRange(string period, DateTime? customStart, DateTime? customEnd)
        {
            var endDate = DateTime.Now.Date.AddDays(1);
            DateTime startDate;

            switch (period)
            {
                case "today":
                    startDate = endDate.AddDays(-1);
                    break;
                case "week":
                    startDate = endDate.AddDays(-7);
                    break;
                case "month":
                    startDate = endDate.AddDays(-30);
                    break;
                case "quarter":
                    startDate = endDate.AddDays(-90);
                    break;
                case "year":
                    startDate = endDate.AddDays(-365);
                    break;
                case "all":
                    startDate = new DateTime(2025, 12, 1);
                    break;
                case "custom":
                    startDate = customStart ?? endDate.AddDays(-30);
                    endDate = customEnd ?? endDate;
                    break;
                default:
                    startDate = endDate.AddDays(-30);
                    break;
            }

            return (startDate, endDate);
        }

        [HttpGet]
        public async Task<IActionResult> GenerateProfitAndLoss(string period = "month", DateTime? customStart = null, DateTime? customEnd = null)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Login", "Account");
            }

            var (startDate, endDate) = GetDateRange(period, customStart, customEnd);
            var settings = await _settingsService.LoadSettingsAsync();

            // Получаем заказы за период
            var orders = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .Where(o => o.OrderDate >= startDate && o.OrderDate <= endDate && o.Status != "Отменен")
                .ToListAsync();

            // Расчёты
            var totalRevenue = orders.Sum(o => o.TotalAmount);

            decimal totalCost = 0;
            foreach (var order in orders)
            {
                foreach (var item in order.OrderItems)
                {
                    var purchasePrice = item.Product?.PurchasePrice ?? 0;
                    totalCost += purchasePrice * item.Quantity;
                }
            }

            var grossProfit = totalRevenue - totalCost;
            var grossProfitPercent = totalRevenue > 0 ? (grossProfit / totalRevenue) * 100 : 0;
            var totalDelivery = orders.Sum(o => o.DeliveryCost);
            var totalPackaging = orders.Sum(o => o.PackagingCost);
            var acquiringCost = totalRevenue * (settings.AcquiringPercent / 100);
            var taxCost = totalRevenue * (settings.TaxPercent / 100);

            var daysInPeriod = (endDate - startDate).Days + 1;
            var monthsInPeriod = daysInPeriod / 30.0m;
            var monthlyFixedCosts = settings.WarehouseRent + settings.AdminSalary +
                                     settings.WarehouseSalary + settings.DeliveryBaseSalary +
                                     settings.HostingInternet + settings.Advertising +
                                     settings.Phone + settings.Unexpected;
            var fixedCosts = monthlyFixedCosts * (decimal)monthsInPeriod;

            var totalExpenses = totalCost + totalDelivery + totalPackaging + acquiringCost + fixedCosts + taxCost;
            var netProfit = totalRevenue - totalExpenses;
            var netProfitPercent = totalRevenue > 0 ? (netProfit / totalRevenue) * 100 : 0;

            // Формируем HTML
            var html = $@"
    <!DOCTYPE html>
    <html>
    <head>
        <meta charset='UTF-8'>
        <title>Отчёт о прибылях и убытках</title>
        <style>
            body {{ 
                font-family: 'Times New Roman', Times, serif; 
                margin: 50px;
                font-size: 12pt;
                line-height: 1.4;
            }}
            @media print {{
                body {{ margin: 20px; }}
                .no-print {{ display: none; }}
            }}
            .header {{ text-align: center; margin-bottom: 30px; }}
            .company {{ font-size: 18pt; font-weight: bold; margin-bottom: 5px; }}
            .title {{ font-size: 16pt; font-weight: bold; margin-top: 10px; text-decoration: underline; }}
            .period {{ color: #333; margin-top: 5px; font-size: 11pt; }}
            .section {{ margin-bottom: 20px; }}
            .section-title {{ font-size: 14pt; font-weight: bold; border-bottom: 1px solid #000; padding-bottom: 5px; margin-bottom: 12px; }}
            .row {{ display: flex; justify-content: space-between; padding: 6px 0; border-bottom: 0.5px solid #ddd; }}
            .total-row {{ font-weight: bold; border-top: 1px solid #000; margin-top: 8px; padding-top: 8px; }}
            .profit-row {{ font-weight: bold; border-top: 1px solid #000; margin-top: 12px; padding-top: 10px; border-bottom: 1px solid #000; padding-bottom: 10px; }}
            .footer {{ margin-top: 40px; text-align: center; color: #666; font-size: 10pt; }}
            .signature {{ margin-top: 40px; display: flex; justify-content: space-between; font-size: 11pt; }}
            .print-btn {{ 
                background: #4CAF50; 
                color: white; 
                border: none; 
                padding: 10px 20px; 
                border-radius: 8px; 
                cursor: pointer; 
                font-size: 14px;
                margin-bottom: 20px;
            }}
            .print-btn:hover {{ background: #45a049; }}
        </style>
    </head>
    <body>
        <button class='print-btn no-print' onclick='window.print();'>🖨️ Сохранить как PDF</button>
        
        <div class='header'>
            <div class='company'>ZooStore</div>
            <div class='title'>ОТЧЁТ О ПРИБЫЛЯХ И УБЫТКАХ</div>
            <div class='period'>За период с {startDate:dd.MM.yyyy} по {endDate:dd.MM.yyyy}</div>
        </div>
        
        <div class='section'>
            <div class='section-title'>ДОХОДЫ</div>
            <div class='row'>
                <span>Выручка от реализации товаров</span>
                <span>{totalRevenue:N2} BYN</span>
            </div>
        </div>
        
        <div class='section'>
            <div class='section-title'>РАСХОДЫ</div>
            <div class='row'>
                <span>Себестоимость товаров</span>
                <span>{totalCost:N2} BYN</span>
            </div>
            <div class='row'>
                <span>Транспортные расходы (доставка)</span>
                <span>{totalDelivery:N2} BYN</span>
            </div>
            <div class='row'>
                <span>Расходы на упаковку</span>
                <span>{totalPackaging:N2} BYN</span>
            </div>
            <div class='row'>
                <span>Комиссия эквайринга ({settings.AcquiringPercent}%)</span>
                <span>{acquiringCost:N2} BYN</span>
            </div>
            <div class='row'>
                <span>Постоянные расходы</span>
                <span>{fixedCosts:N2} BYN</span>
            </div>
            <div class='row'>
                <span>Налог (УСН {settings.TaxPercent}%)</span>
                <span>{taxCost:N2} BYN</span>
            </div>
            <div class='total-row'>
                <span>ИТОГО РАСХОДОВ</span>
                <span>{totalExpenses:N2} BYN</span>
            </div>
        </div>
        
        <div class='section'>
            <div class='section-title'>ФИНАНСОВЫЙ РЕЗУЛЬТАТ</div>
            <div class='row'>
                <span>Валовая прибыль</span>
                <span>{grossProfit:N2} BYN</span>
            </div>
            <div class='row'>
                <span>Маржинальность</span>
                <span>{grossProfitPercent:F1}%</span>
            </div>
            <div class='profit-row'>
                <span>ЧИСТАЯ ПРИБЫЛЬ</span>
                <span>{netProfit:N2} BYN</span>
            </div>
            <div class='row'>
                <span>Рентабельность продаж</span>
                <span>{netProfitPercent:F1}%</span>
            </div>
        </div>
        
        <div class='signature'>
            <div>Руководитель организации __________________</div>
            <div>Главный бухгалтер __________________</div>
        </div>
        <div class='footer'>
            Дата составления: {DateTime.Now:dd.MM.yyyy}
        </div>
    </body>
    </html>
    ";

            return Content(html, "text/html");
        }

        /// <summary>
        /// Отчёт по продажам (HTML, сохраняется как PDF через печать)
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GenerateSales(string period = "month", DateTime? customStart = null, DateTime? customEnd = null)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Login", "Account");
            }

            var (startDate, endDate) = GetDateRange(period, customStart, customEnd);

            // Получаем заказы за период
            var orders = await _context.Orders
                .Include(o => o.User)
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .Where(o => o.OrderDate >= startDate && o.OrderDate <= endDate && o.Status != "Отменен")
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            // Общая статистика
            var totalRevenue = orders.Sum(o => o.TotalAmount);
            var totalOrders = orders.Count;
            var averageOrderValue = totalOrders > 0 ? totalRevenue / totalOrders : 0;

            // Топ-5 товаров по выручке
            var topProducts = await _context.OrderItems
                .Include(oi => oi.Product)
                .Where(oi => oi.Order.OrderDate >= startDate && oi.Order.OrderDate <= endDate && oi.Order.Status != "Отменен")
                .GroupBy(oi => oi.Product.Name)
                .Select(g => new
                {
                    ProductName = g.Key,
                    TotalRevenue = g.Sum(oi => oi.Quantity * oi.Price)
                })
                .OrderByDescending(p => p.TotalRevenue)
                .Take(5)
                .ToListAsync();

            // Формируем HTML
            var html = $@"
    <!DOCTYPE html>
    <html>
    <head>
        <meta charset='UTF-8'>
        <title>Отчёт по продажам</title>
        <style>
            body {{ 
                font-family: 'Times New Roman', Times, serif; 
                margin: 50px;
                font-size: 12pt;
                line-height: 1.4;
            }}
            @media print {{
                body {{ margin: 20px; }}
                .no-print {{ display: none; }}
            }}
            .header {{ text-align: center; margin-bottom: 30px; }}
            .company {{ font-size: 18pt; font-weight: bold; margin-bottom: 5px; }}
            .title {{ font-size: 16pt; font-weight: bold; margin-top: 10px; text-decoration: underline; }}
            .period {{ color: #333; margin-top: 5px; font-size: 11pt; }}
            .section {{ margin-bottom: 25px; }}
            .section-title {{ font-size: 14pt; font-weight: bold; border-bottom: 1px solid #000; padding-bottom: 5px; margin-bottom: 12px; }}
            .stats-grid {{ display: flex; justify-content: space-around; margin-bottom: 20px; }}
            .stat-card {{ text-align: center; padding: 10px; }}
            .stat-value {{ font-size: 18pt; font-weight: bold; }}
            .stat-label {{ color: #333; margin-top: 5px; }}
            .top-table {{ width: 100%; border-collapse: collapse; margin-top: 10px; }}
            .top-table th, .top-table td {{ padding: 8px; text-align: left; border-bottom: 1px solid #ddd; }}
            .top-table th {{ background: #f5f5f5; font-weight: bold; }}
            .orders-table {{ width: 100%; border-collapse: collapse; margin-top: 10px; font-size: 10pt; }}
            .orders-table th, .orders-table td {{ padding: 6px; text-align: left; border-bottom: 1px solid #ddd; }}
            .orders-table th {{ background: #f5f5f5; font-weight: bold; }}
            .footer {{ margin-top: 40px; text-align: center; color: #666; font-size: 10pt; }}
            .signature {{ margin-top: 40px; display: flex; justify-content: space-between; font-size: 11pt; }}
            .print-btn {{ 
                background: #4CAF50; 
                color: white; 
                border: none; 
                padding: 10px 20px; 
                border-radius: 8px; 
                cursor: pointer; 
                font-size: 14px;
                margin-bottom: 20px;
            }}
            .print-btn:hover {{ background: #45a049; }}
        </style>
    </head>
    <body>
        <button class='print-btn no-print' onclick='window.print();'>Сохранить как PDF</button>
        
        <div class='header'>
            <div class='company'>ZooStore</div>
            <div class='title'>ОТЧЁТ ПО ПРОДАЖАМ</div>
            <div class='period'>За период с {startDate:dd.MM.yyyy} по {endDate:dd.MM.yyyy}</div>
        </div>
        
        <div class='section'>
            <div class='section-title'>ОБЩАЯ СТАТИСТИКА</div>
            <div class='stats-grid'>
                <div class='stat-card'>
                    <div class='stat-value'>{totalOrders}</div>
                    <div class='stat-label'>Всего заказов</div>
                </div>
                <div class='stat-card'>
                    <div class='stat-value'>{totalRevenue:N2} BYN</div>
                    <div class='stat-label'>Общая выручка</div>
                </div>
                <div class='stat-card'>
                    <div class='stat-value'>{averageOrderValue:N2} BYN</div>
                    <div class='stat-label'>Средний чек</div>
                </div>
            </div>
        </div>
        
        <div class='section'>
            <div class='section-title'>ТОП-5 ТОВАРОВ ПО ВЫРУЧКЕ</div>
            <table class='top-table'>
                <thead>
                    <tr><th>№</th><th>Товар</th><th>Выручка</th></tr>
                </thead>
                <tbody>";

            for (int i = 0; i < topProducts.Count; i++)
            {
                html += $@"<tr><td>{i + 1}</td><td>{topProducts[i].ProductName}</td><td>{topProducts[i].TotalRevenue:N2} BYN</td></tr>";
            }

            html += @"
                </tbody>
            </table>
        </div>
        
        <div class='section'>
            <div class='section-title'>ДЕТАЛИЗАЦИЯ ЗАКАЗОВ</div>
            <table class='orders-table'>
                <thead>
                    <tr><th>№ заказа</th><th>Дата</th><th>Клиент</th><th>Сумма</th><th>Статус</th></tr>
                </thead>
                <tbody>";

            foreach (var order in orders.Take(50)) // Ограничим 50 заказами для читаемости
            {
                html += $@"<tr>
                    <td>#{order.OrderID}</td>
                    <td>{order.OrderDate:dd.MM.yyyy HH:mm}</td>
                    <td>{order.User?.FullName ?? "Неизвестный"}</td>
                    <td>{order.TotalAmount:N2} BYN</td>
                    <td>{order.Status}</td>
                </tr>";
            }

            if (orders.Count > 50)
            {
                html += $@"<tr><td colspan='5' style='text-align: center;'>... и ещё {orders.Count - 50} заказов</td></tr>";
            }

            html += @"
                </tbody>
            </table>
        </div>
        
        <div class='signature'>
            <div>Руководитель организации __________________</div>
            <div>Главный бухгалтер __________________</div>
        </div>
        <div class='footer'>
            Дата составления: " + DateTime.Now.ToString("dd.MM.yyyy") + @"
        </div>
    </body>
    </html>";

            return Content(html, "text/html");
        }

        /// <summary>
        /// Отчёт об остатках на складе (HTML, сохраняется как PDF через печать)
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GenerateStock()
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Login", "Account");
            }

            // Получаем все товары
            var products = await _context.Products
                .Include(p => p.Category)
                .OrderBy(p => p.Category.Name)
                .ThenBy(p => p.Name)
                .ToListAsync();

            var totalStockValue = products.Sum(p => p.StockQuantity * p.PurchasePrice);
            var totalProducts = products.Count;
            var lowStockProducts = products.Where(p => p.StockQuantity < 5).Count();

            // Формируем HTML
            var html = $@"
    <!DOCTYPE html>
    <html>
    <head>
        <meta charset='UTF-8'>
        <title>Остатки на складе</title>
        <style>
            body {{ 
                font-family: 'Times New Roman', Times, serif; 
                margin: 50px;
                font-size: 12pt;
                line-height: 1.4;
            }}
            @media print {{
                body {{ margin: 20px; }}
                .no-print {{ display: none; }}
            }}
            .header {{ text-align: center; margin-bottom: 30px; }}
            .company {{ font-size: 18pt; font-weight: bold; margin-bottom: 5px; }}
            .title {{ font-size: 16pt; font-weight: bold; margin-top: 10px; text-decoration: underline; }}
            .date {{ color: #333; margin-top: 5px; font-size: 11pt; }}
            .section {{ margin-bottom: 25px; }}
            .section-title {{ font-size: 14pt; font-weight: bold; border-bottom: 1px solid #000; padding-bottom: 5px; margin-bottom: 12px; }}
            .stats-grid {{ display: flex; justify-content: space-around; margin-bottom: 20px; }}
            .stat-card {{ text-align: center; padding: 10px; }}
            .stat-value {{ font-size: 18pt; font-weight: bold; }}
            .stat-label {{ color: #333; margin-top: 5px; }}
            .stock-table {{ width: 100%; border-collapse: collapse; margin-top: 10px; font-size: 10pt; }}
            .stock-table th, .stock-table td {{ padding: 8px; text-align: left; border-bottom: 1px solid #ddd; }}
            .stock-table th {{ background: #f5f5f5; font-weight: bold; }}
            .low-stock {{ color: #d9534f; font-weight: bold; }}
            .footer {{ margin-top: 40px; text-align: center; color: #666; font-size: 10pt; }}
            .signature {{ margin-top: 40px; display: flex; justify-content: space-between; font-size: 11pt; }}
            .print-btn {{ 
                background: #4CAF50; 
                color: white; 
                border: none; 
                padding: 10px 20px; 
                border-radius: 8px; 
                cursor: pointer; 
                font-size: 14px;
                margin-bottom: 20px;
            }}
            .print-btn:hover {{ background: #45a049; }}
        </style>
    </head>
    <body>
        <button class='print-btn no-print' onclick='window.print();'>Сохранить как PDF</button>
        
        <div class='header'>
            <div class='company'>ZooStore</div>
            <div class='title'>ОСТАТКИ НА СКЛАДЕ</div>
            <div class='date'>Дата составления: {DateTime.Now:dd.MM.yyyy}</div>
        </div>
        
        <div class='section'>
            <div class='section-title'>ОБЩАЯ СТАТИСТИКА</div>
            <div class='stats-grid'>
                <div class='stat-card'>
                    <div class='stat-value'>{totalProducts}</div>
                    <div class='stat-label'>Всего товаров</div>
                </div>
                <div class='stat-card'>
                    <div class='stat-value'>{lowStockProducts}</div>
                    <div class='stat-label'>Товаров с остатком {'<'}5 шт</div>
                </div>
                <div class='stat-card'>
                    <div class='stat-value'>{totalStockValue:N2} BYN</div>
                    <div class='stat-label'>Общая стоимость запасов</div>
                </div>
            </div>
        </div>
        
        <div class='section'>
            <div class='section-title'>ДЕТАЛИЗАЦИЯ ОСТАТКОВ</div>
            <table class='stock-table'>
                <thead>
                    <tr>
                        <th>Категория</th>
                        <th>Товар</th>
                        <th>Бренд</th>
                        <th>Остаток (шт)</th>
                        <th>Закупочная цена</th>
                        <th>Стоимость на складе</th>
                    </tr>
                </thead>
                <tbody>";

            foreach (var product in products)
            {
                var stockClass = product.StockQuantity < 5 ? "low-stock" : "";
                var stockValue = product.StockQuantity * product.PurchasePrice;

                html += $@"
                    <tr>
                        <td>{product.Category?.Name ?? "Без категории"}</td>
                        <td>{product.Name}</td>
                        <td>{product.Brand}</td>
                        <td class='{stockClass}'>{product.StockQuantity}</td>
                        <td>{product.PurchasePrice:N2} BYN</td>
                        <td>{stockValue:N2} BYN</td>
                    </tr>";
            }

            html += @"
                </tbody>
                <tfoot>
                    <tr style='background: #f5f5f5; font-weight: bold;'>
                        <td colspan='5' style='text-align: right;'>ИТОГО:</td>
                        <td>" + totalStockValue.ToString("N2") + @" BYN</td>
                    </tr>
                </tfoot>
             </table>
        </div>
        
        <div class='signature'>
            <div>Руководитель организации __________________</div>
            <div>Заведующий складом __________________</div>
        </div>
        <div class='footer'>
            * Товары с остатком менее 5 штук выделены красным цветом
        </div>
    </body>
    </html>";

            return Content(html, "text/html");
        }
        /// <summary>
        /// Отчёт - Список клиентов (HTML, сохраняется как PDF через печать)
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GenerateClients()
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Login", "Account");
            }

            // Получаем всех клиентов (не администраторов)
            var users = await _context.Users
                .Where(u => u.IsAdmin == false)
                .OrderBy(u => u.FullName)
                .ToListAsync();

            // Получаем статистику по заказам для каждого клиента
            var orderStats = await _context.Orders
                .Where(o => o.Status == "Выполнен")
                .GroupBy(o => o.UserID)
                .Select(g => new
                {
                    UserId = g.Key,
                    OrdersCount = g.Count(),
                    TotalSpent = g.Sum(o => o.TotalAmount)
                })
                .ToDictionaryAsync(s => s.UserId);

            var totalClients = users.Count;
            var totalRevenue = orderStats.Sum(s => s.Value.TotalSpent);
            var clientsWithOrders = users.Count(u => orderStats.ContainsKey(u.UserID));

            // Формируем HTML
            var html = $@"
    <!DOCTYPE html>
    <html>
    <head>
        <meta charset='UTF-8'>
        <title>Список клиентов</title>
        <style>
            body {{ 
                font-family: 'Times New Roman', Times, serif; 
                margin: 50px;
                font-size: 12pt;
                line-height: 1.4;
            }}
            @media print {{
                body {{ margin: 20px; }}
                .no-print {{ display: none; }}
            }}
            .header {{ text-align: center; margin-bottom: 30px; }}
            .company {{ font-size: 18pt; font-weight: bold; margin-bottom: 5px; }}
            .title {{ font-size: 16pt; font-weight: bold; margin-top: 10px; }}
            .date {{ color: #333; margin-top: 5px; font-size: 11pt; }}
            .section {{ margin-bottom: 25px; }}
            .section-title {{ font-size: 14pt; font-weight: bold; border-bottom: 1px solid #000; padding-bottom: 5px; margin-bottom: 12px; }}
            .stats-grid {{ display: flex; justify-content: space-around; margin-bottom: 20px; }}
            .stat-card {{ text-align: center; padding: 10px; }}
            .stat-value {{ font-size: 18pt; font-weight: bold; }}
            .stat-label {{ color: #333; margin-top: 5px; }}
            .clients-table {{ width: 100%; border-collapse: collapse; margin-top: 10px; font-size: 10pt; }}
            .clients-table th, .clients-table td {{ padding: 8px; text-align: left; border-bottom: 1px solid #ddd; }}
            .clients-table th {{ background: #f5f5f5; font-weight: bold; }}
            .footer {{ margin-top: 40px; text-align: center; color: #666; font-size: 10pt; }}
            .signature {{ margin-top: 40px; display: flex; justify-content: space-between; font-size: 11pt; }}
            .print-btn {{ 
                background: #4CAF50; 
                color: white; 
                border: none; 
                padding: 10px 20px; 
                border-radius: 8px; 
                cursor: pointer; 
                font-size: 14px;
                margin-bottom: 20px;
            }}
            .print-btn:hover {{ background: #45a049; }}
        </style>
    </head>
    <body>
        <button class='print-btn no-print' onclick='window.print();'>Сохранить как PDF</button>
        
        <div class='header'>
            <div class='company'>ZooStore</div>
            <div class='title'>СПИСОК КЛИЕНТОВ</div>
            <div class='date'>Дата составления: " + DateTime.Now.ToString("dd.MM.yyyy") + @"</div>
        </div>
        
        <div class='section'>
            <div class='section-title'>ОБЩАЯ СТАТИСТИКА</div>
            <div class='stats-grid'>
                <div class='stat-card'>
                    <div class='stat-value'>" + totalClients + @"</div>
                    <div class='stat-label'>Всего клиентов</div>
                </div>
                <div class='stat-card'>
                    <div class='stat-value'>" + clientsWithOrders + @"</div>
                    <div class='stat-label'>Клиентов с заказами</div>
                </div>
                <div class='stat-card'>
                    <div class='stat-value'>" + totalRevenue.ToString("N2") + @" BYN</div>
                    <div class='stat-label'>Общая выручка</div>
                </div>
            </div>
        </div>
        
        <div class='section'>
            <div class='section-title'>ДЕТАЛИЗАЦИЯ КЛИЕНТОВ</div>
            <table class='clients-table'>
                <thead>
                    <tr>
                        <th>ID</th>
                        <th>ФИО</th>
                        <th>Email</th>
                        <th>Телефон</th>
                        <th>Адрес</th>
                        <th>Заказов</th>
                        <th>Сумма покупок</th>
                    </tr>
                </thead>
                <tbody>";

            foreach (var user in users)
            {
                var stats = orderStats.ContainsKey(user.UserID) ? orderStats[user.UserID] : null;
                var ordersCount = stats?.OrdersCount ?? 0;
                var totalSpent = stats?.TotalSpent ?? 0;

                html += $@"
                    <tr>
                        <td>{user.UserID}</td>
                        <td>{user.FullName}</td>
                        <td>{user.Email}</td>
                        <td>{user.Phone}</td>
                        <td>{(string.IsNullOrEmpty(user.Address) ? "—" : user.Address)}</td>
                        <td>{ordersCount}</td>
                        <td>{totalSpent:N2} BYN</td>
                    </td>";
            }

            html += @"
                </tbody>
                <tfoot>
                    <tr style='background: #f5f5f5; font-weight: bold;'>
                        <td colspan='6' style='text-align: right;'>ИТОГО:</td>
                        <td>" + totalRevenue.ToString("N2") + @" BYN</td>
                    </tr>
                </tfoot>
            </table>
        </div>
        
        <div class='signature'>
            <div>Руководитель организации __________________</div>
            <div>Менеджер по работе с клиентами __________________</div>
        </div>
        <div class='footer'>
            Дата составления: " + DateTime.Now.ToString("dd.MM.yyyy") + @"
        </div>
    </body>
    </html>";

            return Content(html, "text/html");
        }
        /// <summary>
        /// Отчёт - Налоговая декларация (УСН)
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GenerateTaxDeclaration(string period = "quarter", DateTime? customStart = null, DateTime? customEnd = null)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Login", "Account");
            }

            // Для налоговой декларации квартал по умолчанию
            if (period == "month" || period == "week" || period == "today")
            {
                period = "quarter";
            }

            var (startDate, endDate) = GetDateRange(period, customStart, customEnd);
            var settings = await _settingsService.LoadSettingsAsync();

            // Получаем доходы по месяцам за период
            var monthlyRevenue = await _context.Orders
                .Where(o => o.OrderDate >= startDate && o.OrderDate <= endDate && o.Status != "Отменен")
                .GroupBy(o => new { o.OrderDate.Year, o.OrderDate.Month })
                .Select(g => new
                {
                    Year = g.Key.Year,
                    Month = g.Key.Month,
                    Revenue = g.Sum(o => o.TotalAmount)
                })
                .OrderBy(g => g.Year)
                .ThenBy(g => g.Month)
                .ToListAsync();

            var totalRevenue = monthlyRevenue.Sum(m => m.Revenue);
            var taxAmount = totalRevenue * (settings.TaxPercent / 100);

            // Формируем HTML
            var html = $@"
    <!DOCTYPE html>
    <html>
    <head>
        <meta charset='UTF-8'>
        <title>Налоговая декларация (УСН)</title>
        <style>
            body {{ 
                font-family: 'Times New Roman', Times, serif; 
                margin: 50px;
                font-size: 12pt;
                line-height: 1.4;
            }}
            @media print {{
                body {{ margin: 20px; }}
                .no-print {{ display: none; }}
            }}
            .header {{ text-align: center; margin-bottom: 30px; }}
            .company {{ font-size: 18pt; font-weight: bold; margin-bottom: 5px; }}
            .title {{ font-size: 16pt; font-weight: bold; margin-top: 10px; }}
            .period {{ color: #333; margin-top: 5px; font-size: 11pt; }}
            .section {{ margin-bottom: 25px; }}
            .section-title {{ font-size: 14pt; font-weight: bold; border-bottom: 1px solid #000; padding-bottom: 5px; margin-bottom: 12px; }}
            .tax-details {{ margin-top: 20px; }}
            .tax-row {{ display: flex; justify-content: space-between; padding: 8px 0; border-bottom: 1px solid #ddd; }}
            .tax-total {{ font-weight: bold; border-top: 1px solid #000; margin-top: 8px; padding-top: 8px; }}
            .tax-table {{ width: 100%; border-collapse: collapse; margin-top: 15px; }}
            .tax-table th, .tax-table td {{ padding: 8px; text-align: left; border-bottom: 1px solid #ddd; }}
            .tax-table th {{ background: #f5f5f5; font-weight: bold; }}
            .amount {{ text-align: right; }}
            .footer {{ margin-top: 40px; text-align: center; color: #666; font-size: 10pt; }}
            .signature {{ margin-top: 40px; display: flex; justify-content: space-between; font-size: 11pt; }}
            .print-btn {{ 
                background: #4CAF50; 
                color: white; 
                border: none; 
                padding: 10px 20px; 
                border-radius: 8px; 
                cursor: pointer; 
                font-size: 14px;
                margin-bottom: 20px;
            }}
            .print-btn:hover {{ background: #45a049; }}
        </style>
    </head>
    <body>
        <button class='print-btn no-print' onclick='window.print();'>Сохранить как PDF</button>
        
        <div class='header'>
            <div class='company'>ZooStore</div>
            <div class='title'>НАЛОГОВАЯ ДЕКЛАРАЦИЯ</div>
            <div class='subtitle'>Упрощённая система налогообложения (УСН)</div>
            <div class='period'>Отчётный период: {startDate:dd.MM.yyyy} - {endDate:dd.MM.yyyy}</div>
        </div>
        
        <div class='section'>
            <div class='section-title'>1. ДОХОДЫ ПО МЕСЯЦАМ</div>
            <table class='tax-table'>
                <thead>
                    <tr>
                        <th>Период</th>
                        <th class='amount'>Доход, BYN</th>
                        <th class='amount'>Налог ({settings.TaxPercent}%), BYN</th>
                    </tr>
                </thead>
                <tbody>";

            foreach (var month in monthlyRevenue)
            {
                var monthTax = month.Revenue * (settings.TaxPercent / 100);
                html += $@"
                    <tr>
                        <td>{month.Year} - {month.Month:D2}</td>
                        <td class='amount'>{month.Revenue:N2}</td>
                        <td class='amount'>{monthTax:N2}</td>
                    </tr>";
            }

            html += $@"
                </tbody>
                <tfoot>
                    <tr style='font-weight: bold; border-top: 1px solid #000;'>
                        <td>ИТОГО:</td>
                        <td class='amount'>{totalRevenue:N2} BYN</td>
                        <td class='amount'>{taxAmount:N2} BYN</td>
                    </tr>
                </tfoot>
            </table>
        </div>
        
        <div class='section'>
            <div class='section-title'>2. РАСЧЁТ НАЛОГА</div>
            <div class='tax-details'>
                <div class='tax-row'>
                    <span>Налоговая база (доходы)</span>
                    <span>{totalRevenue:N2} BYN</span>
                </div>
                <div class='tax-row'>
                    <span>Ставка налога</span>
                    <span>{settings.TaxPercent}%</span>
                </div>
                <div class='tax-total'>
                    <span>СУММА НАЛОГА К УПЛАТЕ</span>
                    <span>{taxAmount:N2} BYN</span>
                </div>
            </div>
        </div>
        
        <div class='section'>
            <div class='section-title'>3. РЕКВИЗИТЫ ПЛАТЕЛЬЩИКА</div>
            <div class='tax-details'>
                <div class='tax-row'>
                    <span>Учётный номер плательщика (УНП)</span>
                    <span>__________________</span>
                </div>
                <div class='tax-row'>
                    <span>Код ОКПО</span>
                    <span>__________________</span>
                </div>
                <div class='tax-row'>
                    <span>Расчётный счёт (IBAN)</span>
                    <span>__________________</span>
                </div>
            </div>
        </div>
        
        <div class='signature'>
            <div>Руководитель организации __________________</div>
            <div>Главный бухгалтер __________________</div>
        </div>
        <div class='footer'>
            Дата составления: " + DateTime.Now.ToString("dd.MM.yyyy") + @"
        </div>
    </body>
    </html>";

            return Content(html, "text/html");
        }
    }
}