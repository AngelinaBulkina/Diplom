namespace PetShop.Models.Catalog
{
    /// <summary>
    /// Запрос для расчёта цены (отправляется с клиента на сервер)
    /// </summary>
    public class PriceCalculatorRequest
    {
        /// <summary>
        /// ID товара, для которого рассчитываем цену
        /// </summary>
        public int ProductId { get; set; }
    }

    /// <summary>
    /// Вариант цены для определённого процента прибыли
    /// </summary>
    public class PriceOption
    {
        /// <summary>
        /// Текст для отображения (например, "20% прибыли")
        /// </summary>
        public string Label { get; set; } = string.Empty;

        /// <summary>
        /// Процент прибыли (0, 10, 20, 30, 50, 100)
        /// </summary>
        public int Percent { get; set; }

        /// <summary>
        /// Рекомендуемая цена
        /// </summary>
        public decimal Price { get; set; }

        /// <summary>
        /// Прибыль с единицы товара при этой цене
        /// </summary>
        public decimal Profit { get; set; }

        /// <summary>
        /// Маржинальность в процентах
        /// </summary>
        public decimal Margin { get; set; }

        /// <summary>
        /// Является ли этот вариант рекомендуемым
        /// </summary>
        public bool IsRecommended { get; set; }
    }

    /// <summary>
    /// Ответ калькулятора цены (отправляется с сервера на клиент)
    /// </summary>
    public class PriceCalculatorResponse
    {
        /// <summary>
        /// Название товара
        /// </summary>
        public string ProductName { get; set; } = string.Empty;

        /// <summary>
        /// Закупочная цена
        /// </summary>
        public decimal PurchasePrice { get; set; }

        /// <summary>
        /// Полная себестоимость единицы товара
        /// </summary>
        public decimal CostPerUnit { get; set; }

        /// <summary>
        /// Список вариантов цен для разных процентов прибыли
        /// </summary>
        public List<PriceOption> Prices { get; set; } = new();
    }
    /// <summary>
    /// Запрос для обновления цены товара
    /// </summary>
    public class UpdatePriceRequest
    {
        public int ProductId { get; set; }
        public decimal NewPrice { get; set; }
    }

    /// <summary>
    /// Запрос для обновления поля товара
    /// </summary>
    public class UpdateFieldRequest
    {
        public int ProductId { get; set; }
        public string FieldName { get; set; } = string.Empty;
        public object? NewValue { get; set; }
    }
}