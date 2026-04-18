using Microsoft.EntityFrameworkCore;
using PetShop.Data;
using PetShop.Models;

namespace PetShop.Services
{
    public class FinancialService
    {
        private readonly PetShopDbContext _context;

        private const decimal ACQUIRING_PERCENT = 2m;
        private const decimal TAX_PERCENT = 6m;
        private const decimal FREE_DELIVERY_THRESHOLD = 100m;
        private const decimal DELIVERY_COST = 7m;
        private const decimal FIXED_COSTS_PER_MONTH = 3000m;
        private static readonly DateTime START_DATE = new DateTime(2025, 12, 1);

        public FinancialService(PetShopDbContext context)
        {
            _context = context;
        }

        public async Task<FinancialViewModel> GetFinancialDataAsync(string period = "month", DateTime? customStart = null, DateTime? customEnd = null)
        {
            var (startDate, endDate) = GetDateRange(period, customStart, customEnd);
            var viewModel = new FinancialViewModel
            {
                SelectedPeriod = period,
                CustomStartDate = customStart,
                CustomEndDate = customEnd
            };

            var orders = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .Where(o => o.OrderDate >= startDate && o.OrderDate <= endDate && o.Status == "Выполнен")
                .ToListAsync();

            CalculateRevenueAndCosts(viewModel, orders);
            CalculateExpenses(viewModel, orders, startDate, endDate);
            CalculateProfit(viewModel);
            LoadDailyProfits(viewModel, orders);
            LoadTopProducts(viewModel, orders);

            return viewModel;
        }

        private (DateTime startDate, DateTime endDate) GetDateRange(string period, DateTime? customStart, DateTime? customEnd)
        {
            var endDate = DateTime.Now.Date;
            DateTime startDate;

            switch (period)
            {
                case "today":
                    startDate = endDate;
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
                    startDate = START_DATE;
                    break;
                case "custom":
                    startDate = customStart ?? endDate.AddDays(-30);
                    endDate = customEnd ?? endDate;
                    break;
                default:
                    startDate = endDate.AddDays(-30);
                    break;
            }

            // Если startDate получился раньше даты начала работы магазина — исправляем
            if (startDate < START_DATE)
            {
                startDate = START_DATE;
            }

            return (startDate, endDate);
        }

        public (DateTime startDate, DateTime endDate) GetDateRangeForDisplay(string period, DateTime? customStart = null, DateTime? customEnd = null)
        {
            return GetDateRange(period, customStart, customEnd);
        }
        private void CalculateRevenueAndCosts(FinancialViewModel viewModel, List<Order> orders)
        {
            viewModel.TotalRevenue = orders.Sum(o => o.TotalAmount);

            decimal totalCost = 0;
            foreach (var order in orders)
            {
                foreach (var item in order.OrderItems)
                {
                    var purchasePrice = item.Product?.PurchasePrice ?? 0;
                    totalCost += purchasePrice * item.Quantity;
                }
            }

            viewModel.TotalCostOfGoods = totalCost;
            viewModel.GrossProfit = viewModel.TotalRevenue - viewModel.TotalCostOfGoods;
            viewModel.GrossProfitPercent = viewModel.TotalRevenue > 0
                ? (viewModel.GrossProfit / viewModel.TotalRevenue) * 100 : 0;
        }

        private void CalculateExpenses(FinancialViewModel viewModel, List<Order> orders, DateTime startDate, DateTime endDate)
        {
            var daysInPeriod = (endDate - startDate).Days + 1;
            var monthsInPeriod = daysInPeriod / 30.0m;

            // Доставка
            var deliveryExpenses = new DeliveryExpenses();
            foreach (var order in orders)
            {
                if (order.TotalAmount >= FREE_DELIVERY_THRESHOLD)
                {
                    deliveryExpenses.FreeDeliveriesCount++;
                }
                else
                {
                    deliveryExpenses.PaidDeliveriesCount++;
                    deliveryExpenses.PaidDeliveriesTotal += DELIVERY_COST;
                }
            }
            viewModel.DeliveryExpenses = deliveryExpenses;

            // Упаковка
            var packagingExpenses = new PackagingExpenses();
            foreach (var order in orders)
            {
                var itemsCount = order.OrderItems.Sum(oi => oi.Quantity);
                if (itemsCount == 1) packagingExpenses.Count1++;
                else if (itemsCount <= 3) packagingExpenses.Count2_3++;
                else if (itemsCount <= 5) packagingExpenses.Count4_5++;
                else if (itemsCount <= 10) packagingExpenses.Count6_10++;
                else packagingExpenses.Count11Plus++;
            }
            viewModel.PackagingExpenses = packagingExpenses;

            // Эквайринг
            viewModel.AcquiringCost = viewModel.TotalRevenue * (ACQUIRING_PERCENT / 100);

            // Постоянные расходы
            var fixedExpenses = new FixedExpenses();
            fixedExpenses.WarehouseRent = fixedExpenses.WarehouseRent * (decimal)monthsInPeriod;
            fixedExpenses.AdminSalary = fixedExpenses.AdminSalary * (decimal)monthsInPeriod;
            fixedExpenses.WarehouseSalary = fixedExpenses.WarehouseSalary * (decimal)monthsInPeriod;
            fixedExpenses.DeliveryBaseSalary = fixedExpenses.DeliveryBaseSalary * (decimal)monthsInPeriod;
            fixedExpenses.HostingInternet = fixedExpenses.HostingInternet * (decimal)monthsInPeriod;
            fixedExpenses.Advertising = fixedExpenses.Advertising * (decimal)monthsInPeriod;
            fixedExpenses.Phone = fixedExpenses.Phone * (decimal)monthsInPeriod;
            viewModel.FixedExpenses = fixedExpenses;

            // Разовые расходы
            var oneTimeExpenses = new OneTimeExpenses();
            oneTimeExpenses.Stationery = oneTimeExpenses.Stationery * (decimal)monthsInPeriod;
            oneTimeExpenses.Repair = oneTimeExpenses.Repair * (decimal)monthsInPeriod;
            oneTimeExpenses.Other = oneTimeExpenses.Other * (decimal)monthsInPeriod;
            viewModel.OneTimeExpenses = oneTimeExpenses;

            // Налог
            viewModel.TaxCost = viewModel.TotalRevenue * (TAX_PERCENT / 100);

            // Общая сумма расходов
            viewModel.TotalExpenses = viewModel.DeliveryExpenses.Total + viewModel.PackagingExpenses.Total +
                                       viewModel.AcquiringCost + viewModel.FixedExpenses.Total +
                                       viewModel.OneTimeExpenses.Total + viewModel.TaxCost;
        }

        private void CalculateProfit(FinancialViewModel viewModel)
        {
            viewModel.NetProfit = viewModel.GrossProfit - viewModel.TotalExpenses;
            viewModel.NetProfitPercent = viewModel.TotalRevenue > 0
                ? (viewModel.NetProfit / viewModel.TotalRevenue) * 100 : 0;
        }

        private void LoadDailyProfits(FinancialViewModel viewModel, List<Order> orders)
        {
            var dailyData = orders
                .GroupBy(o => o.OrderDate.Date)
                .Select(g => new DailyProfit
                {
                    Date = g.Key,
                    Revenue = g.Sum(o => o.TotalAmount),
                    Profit = CalculateDailyProfit(g.ToList())
                })
                .OrderBy(d => d.Date)
                .ToList();

            viewModel.DailyProfits = dailyData;
        }

        private decimal CalculateDailyProfit(List<Order> dailyOrders)
        {
            var dailyRevenue = dailyOrders.Sum(o => o.TotalAmount);

            // Себестоимость за день
            decimal dailyCost = 0;
            foreach (var order in dailyOrders)
            {
                foreach (var item in order.OrderItems)
                {
                    var purchasePrice = item.Product?.PurchasePrice ?? 0;
                    dailyCost += purchasePrice * item.Quantity;
                }
            }

            // Расходы за день
            decimal dailyDelivery = 0;
            decimal dailyPackaging = 0;
            foreach (var order in dailyOrders)
            {
                if (order.TotalAmount < FREE_DELIVERY_THRESHOLD)
                {
                    dailyDelivery += DELIVERY_COST;
                }

                var itemsCount = order.OrderItems.Sum(oi => oi.Quantity);
                dailyPackaging += GetPackagingCost(itemsCount) / 100m;
            }

            var dailyAcquiring = dailyRevenue * (ACQUIRING_PERCENT / 100);
            var daysInPeriod = 1;
            var monthsInPeriod = daysInPeriod / 30.0m;

            var fixedPerDay = FIXED_COSTS_PER_MONTH * (decimal)monthsInPeriod / daysInPeriod;
            var taxPerDay = dailyRevenue * (TAX_PERCENT / 100);

            var dailyTotalExpenses = dailyCost + dailyDelivery + dailyPackaging + dailyAcquiring + fixedPerDay + taxPerDay;

            return dailyRevenue - dailyTotalExpenses;
        }

        private int GetPackagingCost(int itemsCount)
        {
            if (itemsCount == 1) return 100;
            if (itemsCount <= 3) return 150;
            if (itemsCount <= 5) return 200;
            if (itemsCount <= 10) return 300;
            return 500;
        }

        private void LoadTopProducts(FinancialViewModel viewModel, List<Order> orders)
        {
            var productSales = orders
                .SelectMany(o => o.OrderItems)
                .GroupBy(oi => oi.Product.Name)
                .Select(g => new TopProductByRevenue
                {
                    ProductName = g.Key,
                    Quantity = g.Sum(oi => oi.Quantity),
                    Revenue = g.Sum(oi => oi.Quantity * oi.Price)
                })
                .OrderByDescending(p => p.Revenue)
                .Take(5)
                .ToList();

            viewModel.TopProductsByRevenue = productSales;
        }
    }
}