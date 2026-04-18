using System;
using System.Collections.Generic;

namespace PetShop.Models
{
    public class FinancialViewModel
    {
        public string SelectedPeriod { get; set; }
        public DateTime? CustomStartDate { get; set; }
        public DateTime? CustomEndDate { get; set; }

        // Основные показатели (4 карточки)
        public decimal TotalRevenue { get; set; }
        public decimal TotalExpenses { get; set; }
        public decimal TaxCost { get; set; }
        public decimal NetProfit { get; set; }
        public decimal NetProfitPercent { get; set; }

        // Детали для себестоимости и валовой прибыли
        public decimal TotalCostOfGoods { get; set; }
        public decimal GrossProfit { get; set; }
        public decimal GrossProfitPercent { get; set; }

        // Детальные расходы
        public DeliveryExpenses DeliveryExpenses { get; set; }
        public PackagingExpenses PackagingExpenses { get; set; }
        public decimal AcquiringCost { get; set; }
        public FixedExpenses FixedExpenses { get; set; }
        public OneTimeExpenses OneTimeExpenses { get; set; }

        // График и топы
        public List<DailyProfit> DailyProfits { get; set; }
        public List<TopProductByRevenue> TopProductsByRevenue { get; set; }
    }

    public class DeliveryExpenses
    {
        public int FreeDeliveriesCount { get; set; }
        public int PaidDeliveriesCount { get; set; }
        public decimal PaidDeliveriesTotal { get; set; }
        public decimal Total => PaidDeliveriesTotal;
    }

    public class PackagingExpenses
    {
        public int Count1 { get; set; }
        public int Count2_3 { get; set; }
        public int Count4_5 { get; set; }
        public int Count6_10 { get; set; }
        public int Count11Plus { get; set; }

        public decimal Total => (Count1 * 1.00m) + (Count2_3 * 1.50m) +
                                (Count4_5 * 2.00m) + (Count6_10 * 3.00m) +
                                (Count11Plus * 5.00m);
    }

    public class FixedExpenses
    {
        public decimal WarehouseRent { get; set; } = 500;
        public decimal AdminSalary { get; set; } = 1000;
        public decimal WarehouseSalary { get; set; } = 800;
        public decimal DeliveryBaseSalary { get; set; } = 400;
        public decimal HostingInternet { get; set; } = 70;
        public decimal Advertising { get; set; } = 200;
        public decimal Phone { get; set; } = 30;

        public decimal Total => WarehouseRent + AdminSalary + WarehouseSalary +
                                DeliveryBaseSalary + HostingInternet + Advertising + Phone;
    }

    public class OneTimeExpenses
    {
        public decimal Stationery { get; set; } = 50;
        public decimal Repair { get; set; } = 100;
        public decimal Other { get; set; } = 50;

        public decimal Total => Stationery + Repair + Other;
    }

    public class DailyProfit
    {
        public DateTime Date { get; set; }
        public decimal Revenue { get; set; }
        public decimal Profit { get; set; }
    }

    public class TopProductByRevenue
    {
        public string ProductName { get; set; }
        public int Quantity { get; set; }
        public decimal Revenue { get; set; }
    }
}