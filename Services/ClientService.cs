using Microsoft.EntityFrameworkCore;
using PetShop.Data;
using PetShop.Models;

namespace PetShop.Services
{
    public class ClientService
    {
        private readonly PetShopDbContext _context;

        public ClientService(PetShopDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Получить список всех клиентов с фильтрацией и сортировкой
        /// </summary>
        public async Task<List<ClientViewModel>> GetClientsAsync(ClientFilter filter)
        {
            // Получаем всех пользователей
            var users = await _context.Users
                .Where(u => u.IsAdmin == false)  // ← только обычные пользователи
                .ToListAsync();


            // Получаем статистику по заказам
            var ordersStats = await _context.Orders
                .Where(o => o.Status != "Отменен")
                .GroupBy(o => o.UserID)
                .Select(g => new
                {
                    UserId = g.Key,
                    OrdersCount = g.Count(),
                    TotalSpent = g.Sum(o => o.TotalAmount),
                    LastOrderDate = g.Max(o => o.OrderDate)
                })
                .ToDictionaryAsync(s => s.UserId);

            var result = new List<ClientViewModel>();

            foreach (var user in users)
            {
                var stats = ordersStats.GetValueOrDefault(user.UserID);
                var lastOrderDate = stats?.LastOrderDate;
                var daysSinceLastOrder = lastOrderDate.HasValue
                    ? (DateTime.Now - lastOrderDate.Value).Days
                    : 999; // Никогда не покупал

                // Фильтр по неактивным клиентам
                if (filter.InactiveDays.HasValue && daysSinceLastOrder <= filter.InactiveDays.Value)
                    continue;

                var client = new ClientViewModel
                {
                    UserId = user.UserID,
                    FullName = user.FullName,
                    Email = user.Email,
                    Phone = user.Phone,
                    Address = user.Address,
                    RegistrationDate = DateTime.Now, // TODO: добавить поле в Users
                    OrdersCount = stats?.OrdersCount ?? 0,
                    TotalSpent = stats?.TotalSpent ?? 0,
                    LastOrderDate = lastOrderDate,
                    DaysSinceLastOrder = daysSinceLastOrder
                };

                // Фильтр по поиску
                if (!string.IsNullOrEmpty(filter.SearchTerm))
                {
                    var term = filter.SearchTerm.ToLower();
                    if (!client.FullName.ToLower().Contains(term) &&
                        !client.Email.ToLower().Contains(term) &&
                        !client.Phone.Contains(term))
                        continue;
                }

                result.Add(client);
            }

            // Сортировка
            result = filter.SortBy switch
            {
                "name" => filter.SortDescending
                    ? result.OrderByDescending(c => c.FullName).ToList()
                    : result.OrderBy(c => c.FullName).ToList(),
                "spent" => filter.SortDescending
                    ? result.OrderByDescending(c => c.TotalSpent).ToList()
                    : result.OrderBy(c => c.TotalSpent).ToList(),
                "orders" => filter.SortDescending
                    ? result.OrderByDescending(c => c.OrdersCount).ToList()
                    : result.OrderBy(c => c.OrdersCount).ToList(),
                "lastOrder" => filter.SortDescending
                    ? result.OrderByDescending(c => c.LastOrderDate).ToList()
                    : result.OrderBy(c => c.LastOrderDate).ToList(),
                _ => result.OrderByDescending(c => c.TotalSpent).ToList()
            };

            return result;
        }

        /// <summary>
        /// Получить историю заказов клиента
        /// </summary>
        public async Task<List<ClientOrderHistory>> GetClientOrderHistoryAsync(int userId)
        {
            var orders = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .Where(o => o.UserID == userId && o.Status == "Выполнен")
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            var result = new List<ClientOrderHistory>();

            foreach (var order in orders)
            {
                var history = new ClientOrderHistory
                {
                    OrderId = order.OrderID,
                    OrderDate = order.OrderDate,
                    TotalAmount = order.TotalAmount,
                    Status = order.Status,
                    ItemsCount = order.OrderItems.Sum(oi => oi.Quantity),
                    Items = order.OrderItems.Select(oi => new OrderItemInfo
                    {
                        ProductName = oi.Product?.Name ?? "Товар удалён",
                        Quantity = oi.Quantity,
                        Price = oi.Price
                    }).ToList()
                };
                result.Add(history);
            }

            return result;
        }

        /// <summary>
        /// Получить топ клиентов по сумме покупок
        /// </summary>
        public async Task<List<TopClient>> GetTopClientsAsync(int count = 10)
        {
            var topClients = await _context.Orders
                .Where(o => o.Status == "Выполнен")
                .GroupBy(o => o.UserID)
                .Select(g => new TopClient
                {
                    UserId = g.Key,
                    FullName = _context.Users.Where(u => u.UserID == g.Key).Select(u => u.FullName).FirstOrDefault() ?? "Неизвестный",
                    Email = _context.Users.Where(u => u.UserID == g.Key).Select(u => u.Email).FirstOrDefault() ?? "",
                    TotalSpent = g.Sum(o => o.TotalAmount),
                    OrdersCount = g.Count()
                })
                .OrderByDescending(c => c.TotalSpent)
                .Take(count)
                .ToListAsync();

            return topClients;
        }

        /// <summary>
        /// Получить клиентов, которые давно не покупали
        /// </summary>
        public async Task<List<ClientViewModel>> GetInactiveClientsAsync(int days = 90)
        {
            var filter = new ClientFilter
            {
                InactiveDays = days,
                SortBy = "lastOrder",
                SortDescending = false
            };
            return await GetClientsAsync(filter);
        }

        /// <summary>
        /// Экспорт email-ов клиентов в CSV
        /// </summary>
        public async Task<string> ExportEmailsToCsvAsync()
        {
            var emails = await _context.Users
                .Where(u => u.Email != null && u.Email != "")
                .Select(u => u.Email)
                .ToListAsync();

            return string.Join(Environment.NewLine, emails);
        }

        /// <summary>
        /// Получить информацию о клиенте
        /// </summary>
        public async Task<ClientViewModel?> GetClientDetailsAsync(int userId)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null) return null;

            var stats = await _context.Orders
                .Where(o => o.UserID == userId && o.Status == "Выполнен")
                .GroupBy(o => o.UserID)
                .Select(g => new
                {
                    OrdersCount = g.Count(),
                    TotalSpent = g.Sum(o => o.TotalAmount),
                    LastOrderDate = g.Max(o => o.OrderDate)
                })
                .FirstOrDefaultAsync();

            var lastOrderDate = stats?.LastOrderDate;
            var daysSinceLastOrder = lastOrderDate.HasValue
                ? (DateTime.Now - lastOrderDate.Value).Days
                : 999;

            return new ClientViewModel
            {
                UserId = user.UserID,
                FullName = user.FullName,
                Email = user.Email,
                Phone = user.Phone,
                Address = user.Address,
                RegistrationDate = DateTime.Now,
                OrdersCount = stats?.OrdersCount ?? 0,
                TotalSpent = stats?.TotalSpent ?? 0,
                LastOrderDate = lastOrderDate,
                DaysSinceLastOrder = daysSinceLastOrder
            };
        }
    }
}