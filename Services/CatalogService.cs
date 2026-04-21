using Microsoft.EntityFrameworkCore;
using PetShop.Data;
using PetShop.Models;
using PetShop.Models.Catalog;

namespace PetShop.Services
{
    public class CatalogService
    {
        private readonly PetShopDbContext _context;

        // Константы для расчётов
        private const int STATS_DAYS = 90;              // Период для статистики (дней)
        private const decimal DELIVERY_COST = 7m;       // Стоимость доставки
        private const decimal PACKAGING_BASE_COST = 1m; // Базовая стоимость упаковки
        private const decimal MONTHLY_FIXED_COSTS = 3000m; // Постоянные расходы в месяц
        private const int AVG_ITEMS_PER_ORDER = 2;      // Среднее количество товаров в заказе

        public CatalogService(PetShopDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Получить статистику продаж по категориям за всё время
        /// </summary>
        public async Task<List<CategorySalesStat>> GetCategorySalesStatsAsync()
        {
            var stats = await _context.OrderItems
                .Include(oi => oi.Product)
                .ThenInclude(p => p.Category)
                .Where(oi => oi.Order.Status == "Выполнен")
                .Where(oi => oi.Product.Category != null)
                .GroupBy(oi => oi.Product.Category.Name)
                .Select(g => new CategorySalesStat
                {
                    CategoryName = g.Key,
                    Revenue = g.Sum(oi => oi.Quantity * oi.Price)
                })
                .ToListAsync();

            var totalRevenue = stats.Sum(s => s.Revenue);

            var colors = new[] { "#FF6384", "#36A2EB", "#FFCE56", "#4BC0C0", "#9966FF", "#FF9F40", "#C9CBCF" };
            var colorIndex = 0;

            foreach (var stat in stats)
            {
                stat.Percentage = totalRevenue > 0 ? (stat.Revenue / totalRevenue) * 100 : 0;
                stat.Color = colors[colorIndex % colors.Length];
                colorIndex++;
            }

            return stats;
        }

        /// <summary>
        /// Получить список всех категорий
        /// </summary>
        public async Task<List<Category>> GetCategoriesAsync()
        {
            return await _context.Categories.ToListAsync();
        }

        /// <summary>
        /// Получить список товаров с расчётом прибыльности и остатка
        /// </summary>
        public async Task<List<ProductCatalogItem>> GetProductsAsync()
        {
            var products = await _context.Products
                .Include(p => p.Category)
                .Select(p => new ProductCatalogItem
                {
                    ProductId = p.ProductID,
                    Name = p.Name,
                    Description = p.Description,
                    Price = p.Price,
                    PurchasePrice = p.PurchasePrice,
                    StockQuantity = p.StockQuantity,
                    CategoryName = p.Category != null ? p.Category.Name : "Без категории",
                    CategoryId = p.CategoryID,
                    AnimalType = p.AnimalType,
                    Brand = p.Brand,
                    PhotoBase64 = p.PhotoBase64
                })
                .ToListAsync();

            foreach (var product in products)
            {
                // Маржинальность
                if (product.Price > 0)
                {
                    product.MarginPercent = ((product.Price - product.PurchasePrice) / product.Price) * 100;
                }
                else
                {
                    product.MarginPercent = 0;
                }

                // Уровень прибыльности
                if (product.MarginPercent < 0)
                    product.ProfitabilityLevel = "Убыток";
                else if (product.MarginPercent == 0)
                    product.ProfitabilityLevel = "Ноль";
                else if (product.MarginPercent < 20)
                    product.ProfitabilityLevel = "Низкая";
                else if (product.MarginPercent < 50)
                    product.ProfitabilityLevel = "Хорошая";
                else
                    product.ProfitabilityLevel = "Отличная";

                // Процент остатка (максимум 100)
                var maxStock = 100;
                product.StockPercent = product.StockQuantity > maxStock ? 100 : (product.StockQuantity * 100 / maxStock);
            }

            return products;
        }

        /// <summary>
        /// Получить статистику продаж товара за последние 90 дней
        /// </summary>
        public async Task<ProductSalesStats> GetProductSalesStatsAsync(int productId)
        {
            var startDate = DateTime.Now.AddDays(-STATS_DAYS);

            var stats = await _context.OrderItems
                .Where(oi => oi.ProductID == productId && oi.Order.OrderDate >= startDate && oi.Order.Status == "Выполнен")
                .GroupBy(oi => oi.ProductID)
                .Select(g => new ProductSalesStats
                {
                    ProductId = productId,
                    TotalQuantity = g.Sum(oi => oi.Quantity),
                    TotalRevenue = g.Sum(oi => oi.Quantity * oi.Price),
                    OrderCount = g.Select(oi => oi.OrderID).Distinct().Count()
                })
                .FirstOrDefaultAsync();

            return stats ?? new ProductSalesStats { ProductId = productId, TotalQuantity = 0, TotalRevenue = 0, OrderCount = 0 };
        }

        /// <summary>
        /// Получить общую выручку магазина за последние 90 дней
        /// </summary>
        public async Task<decimal> GetTotalRevenueLast90DaysAsync()
        {
            var startDate = DateTime.Now.AddDays(-STATS_DAYS);
            return await _context.Orders
                .Where(o => o.OrderDate >= startDate && o.Status == "Выполнен")
                .SumAsync(o => o.TotalAmount);
        }

        /// <summary>
        /// Рассчитать полную себестоимость единицы товара
        /// </summary>
        public async Task<decimal> CalculateCostPerUnitAsync(int productId)
        {
            var product = await _context.Products.FindAsync(productId);
            if (product == null) return 0;

            var stats = await GetProductSalesStatsAsync(productId);
            var totalRevenue = await GetTotalRevenueLast90DaysAsync();

            // Постоянные расходы за 90 дней
            var fixedCosts90Days = MONTHLY_FIXED_COSTS * 3;

            // Доля товара в общей выручке
            var revenueShare = totalRevenue > 0 ? stats.TotalRevenue / totalRevenue : 0;

            // Постоянные расходы на товар
            var fixedCostForProduct = fixedCosts90Days * revenueShare;

            // Постоянные расходы на единицу товара
            var fixedCostPerUnit = stats.TotalQuantity > 0 ? fixedCostForProduct / stats.TotalQuantity : 0;

            // Переменные расходы на единицу
            var deliveryPerUnit = DELIVERY_COST / AVG_ITEMS_PER_ORDER;
            var packagingPerUnit = PACKAGING_BASE_COST;

            // Полная себестоимость единицы
            return product.PurchasePrice + deliveryPerUnit + packagingPerUnit + fixedCostPerUnit;
        }
    }
}