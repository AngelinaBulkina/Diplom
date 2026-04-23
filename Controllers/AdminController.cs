using Microsoft.AspNetCore.Mvc;
using PetShop.Models;
using PetShop.Services;
using Microsoft.AspNetCore.Antiforgery;
using System.Threading.Tasks;

namespace PetShop.Controllers
{
    public class AdminController : Controller
    {
        private readonly AdminService _adminService;
        private readonly FinancialService _financialService;
        private readonly BusinessSettingsService _businessSettingsService;

        public AdminController(AdminService adminService, FinancialService financialService, BusinessSettingsService businessSettingsService)
        {
            _adminService = adminService;
            _financialService = financialService;
            _businessSettingsService = businessSettingsService;
        }

        public async Task<IActionResult> Dashboard()
        {
            if (HttpContext.Session.GetString("IsAdmin") != "true")
            {
                return RedirectToAction("Login", "Account");
            }

            var viewModel = await _adminService.GetDashboardDataAsync();
            return View(viewModel);
        }

        public async Task<IActionResult> Sales(string period = "month", DateTime? customStart = null, DateTime? customEnd = null)
        {
            if (HttpContext.Session.GetString("IsAdmin") != "true")
            {
                return RedirectToAction("Login", "Account");
            }
            var businessSettings = await _businessSettingsService.LoadSettingsAsync();
            ViewBag.DeliveryCost = businessSettings.DeliveryCost;

            var viewModel = await _financialService.GetFinancialDataAsync(period, customStart, customEnd);
            var (startDate, endDate) = _financialService.GetDateRangeForDisplay(period, customStart, customEnd);

            ViewBag.SelectedPeriod = period;
            ViewBag.StartDate = startDate.ToString("yyyy-MM-dd");
            ViewBag.EndDate = endDate.ToString("yyyy-MM-dd");

            return View(viewModel);
        }

        // GET: Admin/BusinessSettings (отдельная страница, не используется)
        public async Task<IActionResult> BusinessSettings()
        {
            if (HttpContext.Session.GetString("IsAdmin") != "true")
            {
                return RedirectToAction("Login", "Account");
            }

            var settings = await _businessSettingsService.LoadSettingsAsync();
            return View(settings);
        }

        // GET: Admin/GetBusinessSettings (для модального окна)
        [HttpGet]
        public async Task<IActionResult> GetBusinessSettings()
        {
            var settings = await _businessSettingsService.LoadSettingsAsync();
            return Json(settings);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveBusinessSettings(BusinessSettingsViewModel model)
        {
            // Отладка: смотрим, что пришло
            System.Diagnostics.Debug.WriteLine("=== ПОЛУЧЕНА МОДЕЛЬ ===");
            System.Diagnostics.Debug.WriteLine($"WarehouseRent: {model.WarehouseRent}");
            System.Diagnostics.Debug.WriteLine($"AdminSalary: {model.AdminSalary}");
            System.Diagnostics.Debug.WriteLine($"TaxPercent: {model.TaxPercent}");

            foreach (var error in ModelState.Values.SelectMany(v => v.Errors))
            {
                System.Diagnostics.Debug.WriteLine($"Ошибка: {error.ErrorMessage}");
            }

            await _businessSettingsService.SaveSettingsAsync(model);
            TempData["Success"] = "Настройки успешно сохранены!";
            return RedirectToAction("Sales");
        }
    }
}