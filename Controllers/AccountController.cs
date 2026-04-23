using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PetShop.Data;
using PetShop.Models;
using PetShop.Services;
using PetShop.Helpers;

namespace PetShop.Controllers
{
    public class AccountController : Controller
    {
        private readonly PetShopDbContext _context;
        private readonly LoginAttemptService _loginAttemptService;
        public AccountController(PetShopDbContext context, LoginAttemptService loginAttemptService)
        {
            _context = context;
            _loginAttemptService = loginAttemptService;
        }

        // GET: Account/Login
        public IActionResult Login()
        {
            return View();
        }

        // POST: Account/Login
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string email, string password)
        {
            //var user = await _context.Users
            //    .FirstOrDefaultAsync(u => u.Email == email && u.Password == password);

            //if (user != null)
            //{
            //    HttpContext.Session.SetInt32("UserID", user.UserID);
            //    HttpContext.Session.SetString("UserName", user.FullName);
            //    HttpContext.Session.SetString("IsAdmin", user.IsAdmin ? "true" : "false");

            //    return RedirectToAction("Index", "Home");
            //}

            //ModelState.AddModelError("", "Неверный email или пароль");
            //return View();

            if (await _loginAttemptService.IsLockedOut(email))
            {
                var remainingSeconds = await _loginAttemptService.GetRemainingLockoutSeconds(email);
                var remainingMinutes = (remainingSeconds / 60) + 1;
                ModelState.AddModelError("", $"Слишком много неудачных попыток. Попробуйте через {remainingMinutes} минут(ы).");
                return View();
            }
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user != null && PasswordHelper.VerifyPassword(password, user.Password))
            {
                await _loginAttemptService.ResetAttempts(email);

                HttpContext.Session.SetInt32("UserID", user.UserID);
                HttpContext.Session.SetString("UserName", user.FullName);
                HttpContext.Session.SetString("IsAdmin", user.IsAdmin ? "true" : "false");

                return RedirectToAction("Index", "Home");
            }

            var result = await _loginAttemptService.RecordFailedAttempt(email);
            
            if (result.IsLockedOut)
            {
                ModelState.AddModelError("", $"Превышено количество попыток. Аккаунт заблокирован на 5 минут(ы).");
            }
            else
            {
                ModelState.AddModelError("", $"Неверный email или пароль. Осталось попыток: {result.RemainingAttempts}");
            }
            return View();
        }

        // GET: Account/Register
        public IActionResult Register()
        {
            return View();
        }

        // POST: Account/Register
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(User user)
        {
            if (ModelState.IsValid)
            {
                // Проверяем, нет ли пользователя с таким email
                var existingUser = await _context.Users
                    .FirstOrDefaultAsync(u => u.Email == user.Email);

                if (existingUser != null)
                {
                    ModelState.AddModelError("Email", "Пользователь с таким email уже существует");
                    return View(user);
                }

                user.IsAdmin = false; // обычный пользователь
                user.Password = PasswordHelper.HashPassword(user.Password);
                _context.Users.Add(user);
                await _context.SaveChangesAsync();

                // Автоматический вход после регистрации
                HttpContext.Session.SetInt32("UserID", user.UserID);
                HttpContext.Session.SetString("UserName", user.FullName);
                HttpContext.Session.SetString("IsAdmin", "false");

                return RedirectToAction("Index", "Home");
            }

            return View(user);
        }

        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Index", "Home");
        }
    }
}