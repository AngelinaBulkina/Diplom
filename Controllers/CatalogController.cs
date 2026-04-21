using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetShop.Data;
using PetShop.Models.Catalog;
using PetShop.Services;

namespace PetShop.Controllers
{
    public class CatalogController : Controller
    {
        private readonly CatalogService _catalogService;
        private readonly PetShopDbContext _context;
        private readonly BusinessSettingsService _businessSettingsService;

        public CatalogController(CatalogService catalogService, PetShopDbContext context, BusinessSettingsService businessSettingsService)
        {
            _catalogService = catalogService;
            _context = context;
            _businessSettingsService = businessSettingsService;
        }

        // GET: Catalog/Index
        public async Task<IActionResult> Index()
        {
            // Проверяем права администратора
            if (HttpContext.Session.GetString("IsAdmin") != "true")
            {
                return RedirectToAction("Login", "Account");
            }

            // Получаем данные
            var categoryStats = await _catalogService.GetCategorySalesStatsAsync();
            var products = await _catalogService.GetProductsAsync();
            var categories = await _catalogService.GetCategoriesAsync();

            ViewBag.Products = products;
            ViewBag.Categories = categories;

            return View(categoryStats);
        }

        [HttpPost]
        public async Task<IActionResult> CalculatePrice([FromBody] PriceCalculatorRequest request)
        {
            if (request == null || request.ProductId <= 0)
            {
                return Json(new { error = "Неверный ID товара" });
            }

            var product = await _context.Products.FindAsync(request.ProductId);
            if (product == null)
            {
                return Json(new { error = "Товар не найден" });
            }

            // Загружаем настройки из БД
            var settings = await _businessSettingsService.LoadSettingsAsync();

            // 1. Постоянные расходы в месяц
            var monthlyFixedCosts = settings.WarehouseRent + settings.AdminSalary +
                                    settings.WarehouseSalary + settings.DeliveryBaseSalary +
                                    settings.HostingInternet + settings.Advertising +
                                    settings.Phone + settings.Unexpected;

            // 2. Общая выручка магазина за всё время (только выполненные заказы)
            var totalRevenue = await _context.Orders
                .Where(o => o.Status == "Выполнен")
                .SumAsync(o => o.TotalAmount);

            // 3. Выручка от этого товара
            var productRevenue = await _context.OrderItems
                .Where(oi => oi.ProductID == request.ProductId && oi.Order.Status == "Выполнен")
                .SumAsync(oi => oi.Quantity * oi.Price);

            // 4. Доля товара в выручке
            var revenueShare = totalRevenue > 0 ? productRevenue / totalRevenue : 0;

            // 5. Если продаж нет, берём среднее по категории
            decimal categoryRevenueShare = revenueShare;
            if (productRevenue == 0 && product.CategoryID > 0)
            {
                var categoryRevenue = await _context.OrderItems
                    .Where(oi => oi.Product.CategoryID == product.CategoryID && oi.Order.Status == "Выполнен")
                    .SumAsync(oi => oi.Quantity * oi.Price);
                categoryRevenueShare = totalRevenue > 0 ? categoryRevenue / totalRevenue : 0;
            }

            // 6. Количество проданных единиц товара
            var itemsSold = await _context.OrderItems
                .Where(oi => oi.ProductID == request.ProductId && oi.Order.Status == "Выполнен")
                .SumAsync(oi => oi.Quantity);

            // 7. Постоянные расходы на товар (доля от общих)
            var fixedCostForProduct = monthlyFixedCosts * (revenueShare > 0 ? revenueShare : categoryRevenueShare);

            // 8. Постоянные расходы на единицу (если есть продажи)
            var fixedCostPerUnit = itemsSold > 0 ? fixedCostForProduct / itemsSold : 0;

            // 9. Переменные расходы на единицу
            var avgItemsPerOrder = settings.AvgItemsPerOrder;
            var deliveryPerUnit = settings.DeliveryCost / avgItemsPerOrder;
            var packagingPerUnit = settings.Packaging1 / avgItemsPerOrder; // упрощённо
            var acquiringPercent = settings.AcquiringPercent;
            var taxPercent = settings.TaxPercent;

            // 10. Базовая себестоимость (без эквайринга и налога)
            var baseCost = product.PurchasePrice + deliveryPerUnit + packagingPerUnit + fixedCostPerUnit;

            // 11. Рассчитываем цены для разных процентов прибыли
            var profitPercents = new[] { 0, 10, 20, 30, 50, 100 };
            var prices = new List<PriceOption>();

            foreach (var percent in profitPercents)
            {
                var price = baseCost * (1 + percent / 100m);
                var acquiring = price * (acquiringPercent / 100) / avgItemsPerOrder;
                var tax = price * (taxPercent / 100) / avgItemsPerOrder;
                var totalCost = baseCost + acquiring + tax;
                var profit = price - totalCost;
                var margin = price > 0 ? (profit / price) * 100 : 0;

                prices.Add(new PriceOption
                {
                    Label = percent == 0 ? "0% (в ноль)" : $"{percent}% прибыли",
                    Percent = percent,
                    Price = Math.Round(price, 2),
                    Profit = Math.Round(profit, 2),
                    Margin = Math.Round(margin, 0),
                    IsRecommended = percent == 50
                });
            }

            // 12. Детальная информация для отображения
            var details = new
            {
                purchasePrice = product.PurchasePrice,
                deliveryPerUnit = Math.Round(deliveryPerUnit, 2),
                packagingPerUnit = Math.Round(packagingPerUnit, 2),
                fixedCostPerUnit = Math.Round(fixedCostPerUnit, 2),
                revenueShare = Math.Round((revenueShare > 0 ? revenueShare : categoryRevenueShare) * 100, 2),
                itemsSold = itemsSold,
                monthlyFixedCosts = monthlyFixedCosts
            };

            return Json(new
            {
                productName = product.Name,
                costPerUnit = Math.Round(baseCost, 2),
                details = details,
                prices = prices
            });
        }

        // POST: Catalog/UpdatePrice
        [HttpPost]
        public async Task<IActionResult> UpdatePrice([FromBody] UpdatePriceRequest request)
        {
            if (request == null || request.ProductId <= 0)
            {
                return Json(new { success = false, message = "Неверный ID товара" });
            }

            var product = await _context.Products.FindAsync(request.ProductId);
            if (product == null)
            {
                return Json(new { success = false, message = "Товар не найден" });
            }

            // Обновляем цену
            product.Price = request.NewPrice;
            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Цена успешно обновлена" });
        }
        // POST: Catalog/UpdateField
        [HttpPost]
        public async Task<IActionResult> UpdateField([FromBody] UpdateFieldRequest request)
        {
            if (request == null || request.ProductId <= 0)
            {
                return Json(new { success = false, message = "Неверный ID товара" });
            }

            var product = await _context.Products.FindAsync(request.ProductId);
            if (product == null)
            {
                return Json(new { success = false, message = "Товар не найден" });
            }

            // Обновляем нужное поле
            switch (request.FieldName)
            {
                case "name":
                    product.Name = request.NewValue?.ToString();
                    break;
                case "price":
                    product.Price = Convert.ToDecimal(request.NewValue);
                    break;
                case "purchasePrice":
                    product.PurchasePrice = Convert.ToDecimal(request.NewValue);
                    break;
                case "stock":
                    product.StockQuantity = Convert.ToInt32(request.NewValue);
                    break;
                case "category":
                    product.CategoryID = Convert.ToInt32(request.NewValue);
                    break;
                default:
                    return Json(new { success = false, message = "Неизвестное поле" });
            }

            await _context.SaveChangesAsync();

            return Json(new { success = true, message = "Обновлено успешно" });
        }
    }


}