namespace PetShop.Models
{
    public class OrderListViewModel
    {
        public List<OrderListItem> Orders { get; set; } = new();
        public int TotalCount { get; set; }
        public int PageSize { get; set; } = 20;
        public int CurrentPage { get; set; } = 1;
        public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
    }

    public class OrderListItem
    {
        public int OrderId { get; set; }
        public int UserId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerEmail { get; set; } = string.Empty;
        public DateTime OrderDate { get; set; }
        public decimal TotalAmount { get; set; }
        public string Status { get; set; } = string.Empty;
        public int ItemsCount { get; set; }
    }

    public class OrderFilter
    {
        public string? Status { get; set; }
        public string? DateRange { get; set; } // today, week, month, year, all
        public DateTime? CustomStartDate { get; set; }
        public DateTime? CustomEndDate { get; set; }
        public int? UserId { get; set; }
        public string? CustomerSearch { get; set; }
        public decimal? MinAmount { get; set; }
        public decimal? MaxAmount { get; set; }
        public string? SearchTerm { get; set; } // поиск по номеру заказа
        public string? SortBy { get; set; } // id, date, amount, status
        public bool SortDesc { get; set; } = true;
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
    }

    public class OrderStats
    {
        public int TodayOrdersCount { get; set; }
        public decimal AverageOrderValue { get; set; }
    }
}