namespace PetShop.Models
{
    public class ClientViewModel
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public DateTime RegistrationDate { get; set; }
        public int OrdersCount { get; set; }
        public decimal TotalSpent { get; set; }
        public DateTime? LastOrderDate { get; set; }
        public int DaysSinceLastOrder { get; set; }
    }

    public class ClientOrderHistory
    {
        public int OrderId { get; set; }
        public DateTime OrderDate { get; set; }
        public decimal TotalAmount { get; set; }
        public string Status { get; set; } = string.Empty;
        public int ItemsCount { get; set; }
        public List<OrderItemInfo> Items { get; set; } = new();
    }

    public class OrderItemInfo
    {
        public string ProductName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal Price { get; set; }
        public decimal Total => Quantity * Price;
    }

    public class TopClient
    {
        public int UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public decimal TotalSpent { get; set; }
        public int OrdersCount { get; set; }
    }

    public class ClientFilter
    {
        public string? SearchTerm { get; set; }
        public string? SortBy { get; set; }  // name, spent, orders, lastOrder
        public bool SortDescending { get; set; } = true;
        public int? InactiveDays { get; set; }  // клиенты, которые не покупали более N дней
    }
}