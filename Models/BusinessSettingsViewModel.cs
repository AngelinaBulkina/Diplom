namespace PetShop.Models
{
    public class BusinessSettingsViewModel
    {
        // Постоянные расходы
        public decimal WarehouseRent { get; set; } = 500;
        public decimal AdminSalary { get; set; } = 1000;
        public decimal WarehouseSalary { get; set; } = 800;
        public decimal DeliveryBaseSalary { get; set; } = 400;
        public decimal HostingInternet { get; set; } = 70;
        public decimal Advertising { get; set; } = 200;
        public decimal Phone { get; set; } = 30;
        public decimal Unexpected { get; set; } = 50;

        // Налоги
        public decimal TaxPercent { get; set; } = 6;
        public decimal AcquiringPercent { get; set; } = 2;

        // Доставка
        public decimal DeliveryCost { get; set; } = 7;
        public decimal FreeDeliveryThreshold { get; set; } = 100;

        // Упаковка
        public decimal Packaging1 { get; set; } = 1.00m;
        public decimal Packaging2_3 { get; set; } = 1.50m;
        public decimal Packaging4_5 { get; set; } = 2.00m;
        public decimal Packaging6_10 { get; set; } = 3.00m;
        public decimal Packaging11Plus { get; set; } = 5.00m;

        // Прочее
        public int AvgItemsPerOrder { get; set; } = 2;
        public int DefaultMaxStock { get; set; } = 100;
    }
}