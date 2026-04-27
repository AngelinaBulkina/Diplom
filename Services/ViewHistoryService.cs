using Microsoft.EntityFrameworkCore;
using PetShop.Data;
using PetShop.Models;

namespace PetShop.Services
{
    public class ViewHistoryService
    {
        private readonly PetShopDbContext _context;
        private const int MAX_HISTORY_ITEMS = 10; // Максимум 10 последних просмотренных товаров

        public ViewHistoryService(PetShopDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Добавить просмотр товара
        /// </summary>
        public async Task AddViewAsync(int userId, int productId)
        {
            // Удаляем старую запись, если она есть (чтобы обновить дату)
            var existingView = await _context.ProductViewHistories
                .FirstOrDefaultAsync(h => h.UserId == userId && h.ProductId == productId);

            if (existingView != null)
            {
                // Обновляем дату просмотра
                existingView.ViewedAt = DateTime.Now;
            }
            else
            {
                // Добавляем новый просмотр
                _context.ProductViewHistories.Add(new ProductViewHistory
                {
                    UserId = userId,
                    ProductId = productId,
                    ViewedAt = DateTime.Now
                });
            }

            await _context.SaveChangesAsync();

            // Оставляем только последние MAX_HISTORY_ITEMS записей
            await TrimHistoryAsync(userId);
        }

        /// <summary>
        /// Получить историю просмотров пользователя (товары + дата просмотра)
        /// </summary>
        public async Task<List<ProductViewHistory>> GetUserHistoryAsync(int userId)
        {
            return await _context.ProductViewHistories
                .Include(h => h.Product)
                .Where(h => h.UserId == userId)
                .OrderByDescending(h => h.ViewedAt)
                .Take(MAX_HISTORY_ITEMS)
                .ToListAsync();
        }

        /// <summary>
        /// Очистить старые записи (оставить только MAX_HISTORY_ITEMS)
        /// </summary>
        private async Task TrimHistoryAsync(int userId)
        {
            var history = await _context.ProductViewHistories
                .Where(h => h.UserId == userId)
                .OrderByDescending(h => h.ViewedAt)
                .ToListAsync();

            if (history.Count > MAX_HISTORY_ITEMS)
            {
                var toRemove = history.Skip(MAX_HISTORY_ITEMS);
                _context.ProductViewHistories.RemoveRange(toRemove);
                await _context.SaveChangesAsync();
            }
        }

        /// <summary>
        /// Очистить всю историю просмотров пользователя
        /// </summary>
        public async Task ClearHistoryAsync(int userId)
        {
            var history = await _context.ProductViewHistories
                .Where(h => h.UserId == userId)
                .ToListAsync();

            _context.ProductViewHistories.RemoveRange(history);
            await _context.SaveChangesAsync();
        }
    }
}