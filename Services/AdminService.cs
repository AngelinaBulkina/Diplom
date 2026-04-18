using Microsoft.EntityFrameworkCore;
using PetShop.Data;
using PetShop.Models;
using static PetShop.Models.AdminDashboardViewModel;

namespace PetShop.Services
{
    public class AdminService
    {
        private readonly PetShopDbContext _context;

        public AdminService(PetShopDbContext context)
        {
            _context = context;
        }

        public async Task<AdminDashboardViewModel> GetDashboardDataAsync()
        {
            var viewModel = new AdminDashboardViewModel();

            await LoadKpiDataAsync(viewModel);
            await LoadLowStockProductsAsync(viewModel);
            await LoadNewOrdersTodayAsync(viewModel);
            await LoadStaleOrdersAsync(viewModel);

           
            var financialService = new FinancialService(_context);
            var financialData = await financialService.GetFinancialDataAsync("all"); 
            viewModel.NetProfitPercent = financialData.NetProfitPercent;

            return viewModel;
        }

        private async Task LoadKpiDataAsync(AdminDashboardViewModel viewModel)
        {
            viewModel.TotalRevenue = await _context.Orders
                .Where(o => o.Status != "Отменен")
                .SumAsync(o => o.TotalAmount);

            viewModel.TotalOrders = await _context.Orders
                .Where(o => o.Status != "Отменен")
                .CountAsync();

            viewModel.TotalUsers = await _context.Users.CountAsync();

            if (viewModel.TotalOrders > 0)
            {
                viewModel.AverageOrderValue = viewModel.TotalRevenue / viewModel.TotalOrders;
            }
            else
            {
                viewModel.AverageOrderValue = 0;
            }
        }

        private decimal CalculateNetProfitPercent(AdminDashboardViewModel viewModel)
        {
            if (viewModel.TotalRevenue == 0) return 0;

            // Примерные расходы для дашборда (упрощённо)
            var estimatedExpenses = viewModel.TotalRevenue * 0.42m; // 42% расходов
            var netProfit = viewModel.TotalRevenue - estimatedExpenses;

            return (netProfit / viewModel.TotalRevenue) * 100;
        }
        private async Task LoadDynamicsAsync(AdminDashboardViewModel viewModel)
        {
            
            var today = DateTime.Now.Date;
            var currentPeriodStart = today.AddDays(-30);      // начало 30 дней назад
            var previousPeriodStart = today.AddDays(-60);     // начало предыдущего 60 дней назад
            var previousPeriodEnd = currentPeriodStart.AddDays(-1);  // конец предыдущего: день перед началом текущего

            // Выручка за последние 30 дней
            var currentRevenue = await _context.Orders
                .Where(o => o.OrderDate >= currentPeriodStart && o.Status != "Отменен")
                .SumAsync(o => o.TotalAmount);

            // Выручка за предыдущие 30 дней
            var previousRevenue = await _context.Orders
                .Where(o => o.OrderDate >= previousPeriodStart && o.OrderDate <= previousPeriodEnd && o.Status != "Отменен")
                .SumAsync(o => o.TotalAmount);

            viewModel.RevenueChange = CalculatePercentageChange(previousRevenue, currentRevenue);

            // количество заказов
            var currentOrders = await _context.Orders
                .Where(o => o.OrderDate >= currentPeriodStart && o.Status != "Отменен")
                .CountAsync();

            var previousOrders = await _context.Orders
                .Where(o => o.OrderDate >= previousPeriodStart && o.OrderDate <= previousPeriodEnd && o.Status != "Отменен")
                .CountAsync();

            viewModel.OrdersChange = CalculatePercentageChange(previousOrders, currentOrders);

            // средний чек
            decimal currentAvgOrder = currentOrders > 0 ? currentRevenue / currentOrders : 0;
            decimal previousAvgOrder = previousOrders > 0 ? previousRevenue / previousOrders : 0;
            viewModel.AverageOrderChange = CalculatePercentageChange(previousAvgOrder, currentAvgOrder);
        }

       
        private decimal CalculatePercentageChange(decimal previousValue, decimal currentValue)
        {
            if (previousValue == 0)
                return currentValue > 0 ? 100 : 0;

            return Math.Round(((currentValue - previousValue) / previousValue) * 100, 1);
        }

        private int CalculatePercentageChange(int previousValue, int currentValue)
        {
            if (previousValue == 0)
                return currentValue > 0 ? 100 : 0;

            return (int)Math.Round(((currentValue - previousValue) / (double)previousValue) * 100);
        }


        private async Task LoadDailyRevenueAsync(AdminDashboardViewModel viewModel)
        {
            var startDate = DateTime.Now.Date.AddDays(-30);
            var endDate = DateTime.Now.Date;

            var dailyData = await _context.Orders
                .Where(o => o.OrderDate >= startDate && o.OrderDate <= endDate && o.Status != "Отменен")
                .GroupBy(o => o.OrderDate.Date) 
                .Select(g => new DailyRevenue
                {
                    Date = g.Key,
                    Revenue = g.Sum(o => o.TotalAmount)
                })
                .OrderBy(d => d.Date)
                .ToListAsync();

            var allDays = new List<DailyRevenue>();

            for (var date = startDate; date <= endDate; date = date.AddDays(1))
            {
                var existing = dailyData.FirstOrDefault(d => d.Date == date);

                allDays.Add(new DailyRevenue
                {
                    Date = date,
                    Revenue = existing?.Revenue ?? 0  
                });
            }

            viewModel.DailyRevenues = allDays;
        }

        private async Task LoadLowStockProductAsync(AdminDashboardViewModel viewModel)
        {
            var lowStock = await _context.Products
                .Where(p => p.StockQuantity < 5 && p.StockQuantity > 0)
                .Select(p => new LowStockProduct
                {
                    ProductId = p.ProductID,
                    ProductName = p.Name,
                    StockQuantity = p.StockQuantity,
                    Criticality = p.StockQuantity <= 2 ? "critical" : "low"
                })
                .OrderBy(p => p.StockQuantity)
                .ToListAsync();
            viewModel.LowStockProducts = lowStock;
        }

        private async Task LoadOrderStatusStatsAsync(AdminDashboardViewModel viewModel)
        {
            try
            {
                var statusStats = new List<OrderStatusStat>();

                var orders = await _context.Orders.ToListAsync();

                if (orders.Any())
                {
                    var grouped = orders.GroupBy(o => o.Status);

                    foreach (var group in grouped)
                    {
                        statusStats.Add(new OrderStatusStat
                        {
                            Status = group.Key ?? "Не указан",
                            Count = group.Count(),
                            Color = GetStatusColor(group.Key)
                        });
                    }
                }

                viewModel.OrderStatusStats = statusStats;
            }
            catch (Exception ex)
            {
                viewModel.OrderStatusStats = new List<OrderStatusStat>();
                System.Diagnostics.Debug.WriteLine($"Ошибка: {ex.Message}");
            }
        }
        private string GetStatusColor(string status)
        {
            return status switch
            {
                "Принят" => "#FFC107",      // жёлтый
                "Сформирован" => "#17A2B8",  // голубой
                "Готов к выдаче" => "#28A745", // зелёный
                "Выполнен" => "#007BFF",     // синий
                "Отменен" => "#DC3545",      // красный
                "Не указан" => "#6C757D",    // серый
                _ => "#6C757D"               // серый для всех остальных
            };
        }
        private async Task LoadTopProductsAsync(AdminDashboardViewModel viewModel)
        {
            var topProducts = await _context.OrderItems
                .Include(oi => oi.Product)  
                .GroupBy(oi => oi.Product.Name)  
                .Select(g => new TopProduct
                {
                    ProductName = g.Key,
                    TotalQuantity = g.Sum(oi => oi.Quantity),  
                    TotalRevenue = g.Sum(oi => oi.Quantity * oi.Price)  
                })
                .OrderByDescending(tp => tp.TotalQuantity)
                .Take(5) 
                .ToListAsync();

            viewModel.TopProducts = topProducts;
        }

        private async Task LoadNewOrdersTodayAsync(AdminDashboardViewModel viewModel)
        {
            var today = DateTime.Now.Date;
            var tomorrow = today.AddDays(1);

            var newOrders = await _context.Orders
                .Where(o => o.OrderDate >= today && o.OrderDate < tomorrow)
                .OrderByDescending(o => o.OrderDate)
                .Select(o => new NewOrder
                {
                    OrderId = o.OrderID,
                    CustomerName = o.User != null ? o.User.FullName : "Неизвестный",
                    TotalAmount = o.TotalAmount,
                    OrderDate = o.OrderDate
                })
                .Take(5)
                .ToListAsync();

            viewModel.NewOrdersToday = newOrders;
        }

        private async Task LoadStaleOrdersAsync(AdminDashboardViewModel viewModel)
        {
            var staleStatuses = new[] { "Принят", "Сформирован", "Готов к выдаче" };
            var thresholdDate = DateTime.Now.AddDays(-3);

            var staleOrders = await _context.Orders
                .Where(o => staleStatuses.Contains(o.Status) && o.OrderDate <= thresholdDate)
                .OrderBy(o => o.OrderDate)
                .Select(o => new StaleOrder
                {
                    OrderId = o.OrderID,
                    CustomerName = o.User != null ? o.User.FullName : "Неизвестный",
                    Status = o.Status,
                    OrderDate = o.OrderDate,
                    DaysInStatus = (DateTime.Now - o.OrderDate).Days
                })
                .ToListAsync();

            viewModel.StaleOrders = staleOrders;
        }
    }
}
