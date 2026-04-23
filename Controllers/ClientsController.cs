using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetShop.Models;
using PetShop.Services;

namespace PetShop.Controllers
{
    public class ClientsController : Controller
    {
        private readonly ClientService _clientService;
        private readonly EmailService _emailService;


        public ClientsController(ClientService clientService, EmailService emailService)
        {
            _clientService = clientService;
            _emailService = emailService;
        }

        /// <summary>
        /// Проверка прав администратора
        /// </summary>
        private bool IsAdmin()
        {
            return HttpContext.Session.GetString("IsAdmin") == "true";
        }

        /// <summary>
        /// Главная страница - список клиентов
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Login", "Account");
            }

            var clients = await _clientService.GetClientsAsync(new ClientFilter());
            var topClients = await _clientService.GetTopClientsAsync(5);

            // Расчёт КЛИЕНТСКИХ метрик
            var totalClients = clients.Count;

            // Новые клиенты за 30 дней (если есть RegistrationDate)
            var newClientsCount = clients.Count(c => c.RegistrationDate >= DateTime.Now.AddDays(-30));

            // Активные клиенты (сделали заказ за последние 30 дней)
            var activeClientsCount = clients.Count(c => c.LastOrderDate >= DateTime.Now.AddDays(-30));

            // Спящие клиенты (без заказов более 90 дней)
            var sleepingClientsCount = clients.Count(c => c.DaysSinceLastOrder > 90);

            ViewBag.TopClients = topClients;
            ViewBag.TotalClients = totalClients;
            ViewBag.NewClientsCount = newClientsCount;
            ViewBag.ActiveClientsCount = activeClientsCount;
            ViewBag.SleepingClientsCount = sleepingClientsCount;

            return View(clients);
        }

        /// <summary>
        /// Детали клиента с историей заказов
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Login", "Account");
            }

            var client = await _clientService.GetClientDetailsAsync(id);
            if (client == null)
            {
                return NotFound();
            }

            var orders = await _clientService.GetClientOrderHistoryAsync(id);

            ViewBag.Client = client;
            return View(orders);
        }

        /// <summary>
        /// Экспорт email-ов для рассылки
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> ExportEmails()
        {
            if (!IsAdmin())
            {
                return RedirectToAction("Login", "Account");
            }

            var csv = await _clientService.ExportEmailsToCsvAsync();
            var bytes = System.Text.Encoding.UTF8.GetBytes(csv);
            var fileName = $"emails_{DateTime.Now:yyyy-MM-dd}.csv";

            return File(bytes, "text/csv", fileName);
        }

        /// <summary>
        /// Топ клиентов (JSON для виджета)
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetTopClients(int count = 5)
        {
            if (!IsAdmin())
            {
                return Json(new { error = "Доступ запрещён" });
            }

            var topClients = await _clientService.GetTopClientsAsync(count);
            return Json(topClients);
        }

        /// <summary>
        /// Неактивные клиенты (JSON для виджета)
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetInactiveClients(int days = 90)
        {
            if (!IsAdmin())
            {
                return Json(new { error = "Доступ запрещён" });
            }

            var clients = await _clientService.GetInactiveClientsAsync(days);
            return Json(clients);
        }

        /// <summary>
        /// Отправка рассылки выбранным клиентам
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> SendNewsletter([FromBody] EmailRequest request)
        {
            if (request?.Emails == null || request.Emails.Count == 0)
            {
                return Json(new { success = false, message = "Не выбраны получатели" });
            }

            int sentCount = 0;
            int errorCount = 0;

            foreach (var email in request.Emails)
            {
                try
                {
                    await _emailService.SendPromotionEmailAsync(email);
                    sentCount++;
                }
                catch (Exception ex)
                {
                    errorCount++;
                    Console.WriteLine($"Ошибка отправки на {email}: {ex.Message}");
                }
            }

            return Json(new { success = true, sentCount = sentCount, errorCount = errorCount });
        }
        /// <summary>
        /// Отправка рассылки одному клиенту
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> SendNewsletterToClient([FromBody] SingleEmailRequest request)
        {
            if (string.IsNullOrEmpty(request?.Email))
            {
                return Json(new { success = false, message = "Email не указан" });
            }

            try
            {
                await _emailService.SendPromotionEmailAsync(request.Email, request.Name);
                return Json(new { success = true, message = "Письмо отправлено" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
    }
}