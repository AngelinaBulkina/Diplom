namespace PetShop.Models.Catalog
{
    public class ProductCatalogItem
    {
        // Основная информация о товаре
        public int ProductId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;

        // Цены
        public decimal Price { get; set; }           
        public decimal PurchasePrice { get; set; }   

        // Склад
        public int StockQuantity { get; set; }       

        // Категория
        public string CategoryName { get; set; } = string.Empty;
        public int CategoryId { get; set; }

        // Характеристики
        public string AnimalType { get; set; } = string.Empty;
        public string Brand { get; set; } = string.Empty;

        // Фото
        public string? PhotoBase64 { get; set; }

        
        public decimal MarginPercent { get; set; }      // Маржинальность в процентах
        public string ProfitabilityLevel { get; set; } = string.Empty;  // Убыток, Ноль, Низкая, Хорошая, Отличная
        public int StockPercent { get; set; }           // Процент остатка (для полоски)
    }
}