using Microsoft.EntityFrameworkCore;
using PetShop.Data;
using PetShop.Models;
using System.Globalization;

namespace PetShop.Services
{
    public class BusinessSettingsService
    {
        private readonly PetShopDbContext _context;

        public BusinessSettingsService(PetShopDbContext context)
        {
            _context = context;
        }

        public async Task<BusinessSettingsViewModel> LoadSettingsAsync()
        {
            var settings = await _context.BusinessSettings.ToDictionaryAsync(s => s.Key, s => s.Value);

            return new BusinessSettingsViewModel
            {
                WarehouseRent = GetDecimal(settings, "WarehouseRent", 500),
                AdminSalary = GetDecimal(settings, "AdminSalary", 1000),
                WarehouseSalary = GetDecimal(settings, "WarehouseSalary", 800),
                DeliveryBaseSalary = GetDecimal(settings, "DeliveryBaseSalary", 400),
                HostingInternet = GetDecimal(settings, "HostingInternet", 70),
                Advertising = GetDecimal(settings, "Advertising", 200),
                Phone = GetDecimal(settings, "Phone", 30),
                Unexpected = GetDecimal(settings, "Unexpected", 50),
                TaxPercent = GetDecimal(settings, "TaxPercent", 6),
                AcquiringPercent = GetDecimal(settings, "AcquiringPercent", 2),
                DeliveryCost = GetDecimal(settings, "DeliveryCost", 7),
                FreeDeliveryThreshold = GetDecimal(settings, "FreeDeliveryThreshold", 100),
                Packaging1 = GetDecimal(settings, "Packaging1", 1.00m),
                Packaging2_3 = GetDecimal(settings, "Packaging2_3", 1.50m),
                Packaging4_5 = GetDecimal(settings, "Packaging4_5", 2.00m),
                Packaging6_10 = GetDecimal(settings, "Packaging6_10", 3.00m),
                Packaging11Plus = GetDecimal(settings, "Packaging11Plus", 5.00m),
                AvgItemsPerOrder = GetInt(settings, "AvgItemsPerOrder", 2),
                DefaultMaxStock = GetInt(settings, "DefaultMaxStock", 100)
            };
        }

        public async Task SaveSettingsAsync(BusinessSettingsViewModel model)
        {
            var settings = new Dictionary<string, string>
            {
                ["WarehouseRent"] = model.WarehouseRent.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["AdminSalary"] = model.AdminSalary.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["WarehouseSalary"] = model.WarehouseSalary.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["DeliveryBaseSalary"] = model.DeliveryBaseSalary.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["HostingInternet"] = model.HostingInternet.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["Advertising"] = model.Advertising.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["Phone"] = model.Phone.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["Unexpected"] = model.Unexpected.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["TaxPercent"] = model.TaxPercent.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["AcquiringPercent"] = model.AcquiringPercent.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["DeliveryCost"] = model.DeliveryCost.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["FreeDeliveryThreshold"] = model.FreeDeliveryThreshold.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["Packaging1"] = model.Packaging1.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["Packaging2_3"] = model.Packaging2_3.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["Packaging4_5"] = model.Packaging4_5.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["Packaging6_10"] = model.Packaging6_10.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["Packaging11Plus"] = model.Packaging11Plus.ToString(System.Globalization.CultureInfo.InvariantCulture),
                ["AvgItemsPerOrder"] = model.AvgItemsPerOrder.ToString(),
                ["DefaultMaxStock"] = model.DefaultMaxStock.ToString()
            };

            foreach (var kvp in settings)
            {
                var existing = await _context.BusinessSettings.FirstOrDefaultAsync(s => s.Key == kvp.Key);
                if (existing != null)
                {
                    existing.Value = kvp.Value;
                }
                else
                {
                    // СОЗДАЁМ НОВУЮ ЗАПИСЬ, ЕСЛИ ЕЁ НЕТ
                    _context.BusinessSettings.Add(new BusinessSetting
                    {
                        Key = kvp.Key,
                        Value = kvp.Value,
                        ValueType = "decimal"
                    });
                }
            }

            await _context.SaveChangesAsync();
        }

        public async Task<decimal> GetTotalFixedCostsAsync()
        {
            var settings = await LoadSettingsAsync();
            return settings.WarehouseRent + settings.AdminSalary + settings.WarehouseSalary +
                   settings.DeliveryBaseSalary + settings.HostingInternet + settings.Advertising +
                   settings.Phone + settings.Unexpected;
        }

        private decimal GetDecimal(Dictionary<string, string> dict, string key, decimal defaultValue)
        {
            return dict.ContainsKey(key) && decimal.TryParse(dict[key], out var value) ? value : defaultValue;
        }

        private int GetInt(Dictionary<string, string> dict, string key, int defaultValue)
        {
            return dict.ContainsKey(key) && int.TryParse(dict[key], out var value) ? value : defaultValue;
        }
    }
}