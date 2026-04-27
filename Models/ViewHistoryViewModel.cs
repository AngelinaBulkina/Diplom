namespace PetShop.Models
{
    public class ViewHistoryViewModel
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string? PhotoBase64 { get; set; }
        public DateTime ViewedAt { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public int StockQuantity { get; set; }
    }
}