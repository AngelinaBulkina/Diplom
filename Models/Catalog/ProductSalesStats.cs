namespace PetShop.Models.Catalog
{
    /// <summary>
    /// Статистика продаж товара за период
    /// </summary>
    public class ProductSalesStats
    {
        /// <summary>
        /// ID товара
        /// </summary>
        public int ProductId { get; set; }

        /// <summary>
        /// Общее количество проданных единиц товара
        /// </summary>
        public int TotalQuantity { get; set; }

        /// <summary>
        /// Общая выручка от продажи товара
        /// </summary>
        public decimal TotalRevenue { get; set; }

        /// <summary>
        /// Количество заказов, в которых был этот товар
        /// </summary>
        public int OrderCount { get; set; }

        /// <summary>
        /// Доля товара в общей выручке (в процентах)
        /// </summary>
        public decimal RevenueShare { get; set; }

        /// <summary>
        /// Постоянные расходы, приходящиеся на одну единицу товара
        /// </summary>
        public decimal FixedCostPerUnit { get; set; }
    }
}