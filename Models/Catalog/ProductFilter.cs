namespace PetShop.Models.Catalog
{
    /// <summary>
    /// Параметры фильтрации товаров
    /// </summary>
    public class ProductFilter
    {
        /// <summary>
        /// ID категории (null - все категории)
        /// </summary>
        public int? CategoryId { get; set; }

        /// <summary>
        /// Тип животного (null - все)
        /// </summary>
        public string? AnimalType { get; set; }

        /// <summary>
        /// Статус остатка: critical, low, medium, high, all
        /// </summary>
        public string? StockStatus { get; set; }

        /// <summary>
        /// Уровень прибыльности: loss, zero, low, good, excellent, all
        /// </summary>
        public string? Profitability { get; set; }

        /// <summary>
        /// Минимальная цена
        /// </summary>
        public decimal? MinPrice { get; set; }

        /// <summary>
        /// Максимальная цена
        /// </summary>
        public decimal? MaxPrice { get; set; }

        /// <summary>
        /// Поисковый запрос (по названию)
        /// </summary>
        public string? SearchTerm { get; set; }
    }
}