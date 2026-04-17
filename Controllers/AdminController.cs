using Microsoft.AspNetCore.Mvc;
using PetShop.Services;
using System.Threading.Tasks;
namespace PetShop.Controllers
{
    public class AdminController : Controller
    {
        private readonly AdminService _adminService;

        public AdminController(AdminService adminService)
        {
            _adminService = adminService;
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

    }
    
}
