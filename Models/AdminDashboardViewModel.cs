namespace PetShop.Models
{
    public class AdminDashboardViewModel
    {
        public decimal TotalRevenue {  get; set; } //общая выручка
        public int TotalProducts { get; set; }
        public int TotalOrders { get; set; } //общее кол-во заказов
        public int TotalUsers { get; set; } //общее кол-во зарег пользователей
        public decimal AverageOrderValue { get; set; } //средний чек
        public decimal RevenueChange { get; set; } // Изменение выручки за последние 30 дней
        public decimal OrdersChange { get; set; } // Изменение количества заказов за последние 30 дней
        public decimal UsersChange { get; set; } // Изменение количества пользователей за последние 30 дней
        public decimal AverageOrderChange { get; set; } // Изменение среднего чека за последние 30 дней
        public List<DailyRevenue> DailyRevenues { get; set; } // Список ежедневной выручки для построения графика
        public List<LowStockProduct> LowStockProducts { get; set; } // Список товаров с остатком меньше 5 штук
        public List<OrderStatusStat> OrderStatusStats { get; set; } // Список статусов заказов с количеством
        public List<TopProduct> TopProducts { get; set; } // Список топ-5 товаров по количеству продаж
        public List<NewOrder> NewOrdersToday { get; set; }
        public List<StaleOrder> StaleOrders { get; set; }
        public decimal NetProfitPercent { get; set; }

        public class DailyRevenue
        {
            public DateTime Date { get; set; }      
            public decimal Revenue { get; set; }    
        }

        public class LowStockProduct
        {
            public int ProductId { get; set; }
            public string ProductName { get; set; }
            public int StockQuantity { get; set; }
            public string Criticality { get; set; } 
        }

        public class OrderStatusStat
        {
            public string Status { get; set; }      
            public int Count { get; set; }          
            public string Color { get; set; }      
        }

        public class TopProduct
        {
            public string ProductName { get; set; }
            public int TotalQuantity { get; set; }
            public decimal TotalRevenue { get; set; }
        }

        public class NewOrder
        {
            public int OrderId { get; set; }
            public string CustomerName { get; set; }
            public decimal TotalAmount { get; set; }
            public DateTime OrderDate { get; set; }
        }

        public class StaleOrder
        {
            public int OrderId { get; set; }
            public string CustomerName { get; set; }
            public string Status { get; set; }
            public DateTime OrderDate { get; set; }
            public int DaysInStatus { get; set; }
        }
    }
}
