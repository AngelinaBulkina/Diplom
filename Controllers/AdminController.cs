using Microsoft.AspNetCore.Mvc;
using PetShop.Services;
using System.Threading.Tasks;
namespace PetShop.Controllers
{
    public class AdminController : Controller
    {
        private readonly AdminService _adminService;
        private readonly FinancialService _financialService;

        public AdminController(AdminService adminService, FinancialService financialService)
        {
            _adminService = adminService;
            _financialService = financialService;
        }
        public async Task<IActionResult> Dashboard()
        {
            if (HttpContext.Session.GetString("IsAdmin") != "true")
            {
                return RedirectToAction("Login", "Account");
            }

            var viewModel = await _adminService.GetDashboardDataAsync();

            // Отладка
            var statusCount = viewModel.OrderStatusStats?.Count ?? 0;
            System.Diagnostics.Debug.WriteLine($"Статусов загружено: {statusCount}");

            return View(viewModel);
        }

        public async Task<IActionResult> Sales(string period = "month", DateTime? customStart = null, DateTime? customEnd = null)
        {
            if (HttpContext.Session.GetString("IsAdmin") != "true")
            {
                return RedirectToAction("Login", "Account");
            }

            var viewModel = await _financialService.GetFinancialDataAsync(period, customStart, customEnd);

            // Получаем даты для выбранного периода
            var (startDate, endDate) = _financialService.GetDateRangeForDisplay(period, customStart, customEnd);

            ViewBag.SelectedPeriod = period;
            ViewBag.StartDate = startDate.ToString("yyyy-MM-dd");
            ViewBag.EndDate = endDate.ToString("yyyy-MM-dd");

            return View(viewModel);
        }

    }
    
}
