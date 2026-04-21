using Microsoft.EntityFrameworkCore;
using PetShop.Data;
using PetShop.Models;

namespace PetShop.Services
{
    public class FinancialService
    {
        private readonly PetShopDbContext _context;
        private readonly BusinessSettingsService _settingsService;
        private static readonly DateTime START_DATE = new DateTime(2025, 12, 1);

        public FinancialService(PetShopDbContext context, BusinessSettingsService settingsService)
        {
            _context = context;
            _settingsService = settingsService;
        }

        public async Task<FinancialViewModel> GetFinancialDataAsync(string period = "month", DateTime? customStart = null, DateTime? customEnd = null)
        {
            // Загружаем настройки из БД
            var settings = await _settingsService.LoadSettingsAsync();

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
            await CalculateExpensesAsync(viewModel, orders, startDate, endDate, settings);
            CalculateProfit(viewModel);
            await LoadDailyProfitsAsync(viewModel, orders, settings);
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

        private async Task CalculateExpensesAsync(FinancialViewModel viewModel, List<Order> orders, DateTime startDate, DateTime endDate, BusinessSettingsViewModel settings)
        {
            var daysInPeriod = (endDate - startDate).Days + 1;
            var monthsInPeriod = daysInPeriod / 30.0m;

            // Постоянные расходы в месяц (из настроек)
            var monthlyFixedCosts = settings.WarehouseRent + settings.AdminSalary +
                                     settings.WarehouseSalary + settings.DeliveryBaseSalary +
                                     settings.HostingInternet + settings.Advertising +
                                     settings.Phone + settings.Unexpected;

            // Доставка
            var deliveryExpenses = new DeliveryExpenses();
            foreach (var order in orders)
            {
                if (order.TotalAmount >= settings.FreeDeliveryThreshold)
                {
                    deliveryExpenses.FreeDeliveriesCount++;
                }
                else
                {
                    deliveryExpenses.PaidDeliveriesCount++;
                    deliveryExpenses.PaidDeliveriesTotal += settings.DeliveryCost;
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
            viewModel.AcquiringCost = viewModel.TotalRevenue * (settings.AcquiringPercent / 100);

            // Постоянные расходы (пропорционально периоду)
            var fixedExpenses = new FixedExpenses();
            fixedExpenses.WarehouseRent = settings.WarehouseRent * (decimal)monthsInPeriod;
            fixedExpenses.AdminSalary = settings.AdminSalary * (decimal)monthsInPeriod;
            fixedExpenses.WarehouseSalary = settings.WarehouseSalary * (decimal)monthsInPeriod;
            fixedExpenses.DeliveryBaseSalary = settings.DeliveryBaseSalary * (decimal)monthsInPeriod;
            fixedExpenses.HostingInternet = settings.HostingInternet * (decimal)monthsInPeriod;
            fixedExpenses.Advertising = settings.Advertising * (decimal)monthsInPeriod;
            fixedExpenses.Phone = settings.Phone * (decimal)monthsInPeriod;
            viewModel.FixedExpenses = fixedExpenses;

            // Разовые расходы
            var oneTimeExpenses = new OneTimeExpenses();
            oneTimeExpenses.Stationery = oneTimeExpenses.Stationery * (decimal)monthsInPeriod;
            oneTimeExpenses.Repair = oneTimeExpenses.Repair * (decimal)monthsInPeriod;
            oneTimeExpenses.Other = oneTimeExpenses.Other * (decimal)monthsInPeriod;
            viewModel.OneTimeExpenses = oneTimeExpenses;

            // Налог
            viewModel.TaxCost = viewModel.TotalRevenue * (settings.TaxPercent / 100);

            // Общая сумма расходов
            viewModel.TotalExpenses = viewModel.DeliveryExpenses.Total +
                                       (viewModel.PackagingExpenses.Count1 * settings.Packaging1 +
                                        viewModel.PackagingExpenses.Count2_3 * settings.Packaging2_3 +
                                        viewModel.PackagingExpenses.Count4_5 * settings.Packaging4_5 +
                                        viewModel.PackagingExpenses.Count6_10 * settings.Packaging6_10 +
                                        viewModel.PackagingExpenses.Count11Plus * settings.Packaging11Plus) +
                                       viewModel.AcquiringCost + viewModel.FixedExpenses.Total +
                                       viewModel.OneTimeExpenses.Total + viewModel.TaxCost;
        }

        private void CalculateProfit(FinancialViewModel viewModel)
        {
            viewModel.NetProfit = viewModel.GrossProfit - viewModel.TotalExpenses;
            viewModel.NetProfitPercent = viewModel.TotalRevenue > 0
                ? (viewModel.NetProfit / viewModel.TotalRevenue) * 100 : 0;
        }

        private async Task LoadDailyProfitsAsync(FinancialViewModel viewModel, List<Order> orders, BusinessSettingsViewModel settings)
        {
            var dailyData = orders
                .GroupBy(o => o.OrderDate.Date)
                .Select(g => new DailyProfit
                {
                    Date = g.Key,
                    Revenue = g.Sum(o => o.TotalAmount),
                    Profit = CalculateDailyProfit(g.ToList(), settings)
                })
                .OrderBy(d => d.Date)
                .ToList();

            viewModel.DailyProfits = dailyData;
        }

        private decimal CalculateDailyProfit(List<Order> dailyOrders, BusinessSettingsViewModel settings)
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
                if (order.TotalAmount < settings.FreeDeliveryThreshold)
                {
                    dailyDelivery += settings.DeliveryCost;
                }

                var itemsCount = order.OrderItems.Sum(oi => oi.Quantity);
                if (itemsCount == 1) dailyPackaging += settings.Packaging1;
                else if (itemsCount <= 3) dailyPackaging += settings.Packaging2_3;
                else if (itemsCount <= 5) dailyPackaging += settings.Packaging4_5;
                else if (itemsCount <= 10) dailyPackaging += settings.Packaging6_10;
                else dailyPackaging += settings.Packaging11Plus;
            }

            var dailyAcquiring = dailyRevenue * (settings.AcquiringPercent / 100);

            var monthlyFixedCosts = settings.WarehouseRent + settings.AdminSalary +
                                     settings.WarehouseSalary + settings.DeliveryBaseSalary +
                                     settings.HostingInternet + settings.Advertising +
                                     settings.Phone + settings.Unexpected;

            var daysInPeriod = 1;
            var monthsInPeriod = daysInPeriod / 30.0m;
            var fixedPerDay = monthlyFixedCosts * (decimal)monthsInPeriod / daysInPeriod;
            var taxPerDay = dailyRevenue * (settings.TaxPercent / 100);

            var dailyTotalExpenses = dailyCost + dailyDelivery + dailyPackaging + dailyAcquiring + fixedPerDay + taxPerDay;

            return dailyRevenue - dailyTotalExpenses;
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