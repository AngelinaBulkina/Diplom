using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using PetShop.Data;
using PetShop.Models;
using PetShop.Services;

namespace PetShop.Controllers
{
    public class ProductsController : Controller
    {
        private readonly PetShopDbContext _context;

        public ProductsController(PetShopDbContext context)
        {
            _context = context;
        }

        // GET: Products - разный вид для админа и пользователя
        // GET: Products - разный вид для админа и пользователя
        public async Task<IActionResult> Index(int? categoryId, string animalType = null, string searchTerm = null)
        {
            bool isAdmin = HttpContext.Session.GetString("IsAdmin") == "true";

            var products = _context.Products
                .Include(p => p.Category)
                .AsQueryable();

            // Фильтрация для пользователя
            if (!isAdmin)
            {
                if (categoryId.HasValue)
                {
                    products = products.Where(p => p.CategoryID == categoryId.Value);
                }

                if (!string.IsNullOrEmpty(animalType))
                {
                    products = products.Where(p => p.AnimalType == animalType);
                }

                if (!string.IsNullOrEmpty(searchTerm))
                {
                    products = products.Where(p => p.Name.Contains(searchTerm));
                }
            }

            var productsList = await products.ToListAsync();

            if (isAdmin)
            {
                // Админ видит таблицу
                return View("IndexAdmin", productsList);
            }
            else
            {
                // Пользователь видит каталог с фильтрами
                var categories = await _context.Categories.ToListAsync();
                var animalTypes = await _context.Products
                    .Select(p => p.AnimalType)
                    .Distinct()
                    .ToListAsync();

                ViewBag.Categories = categories;
                ViewBag.AnimalTypes = animalTypes;
                ViewBag.SelectedCategoryId = categoryId;
                ViewBag.SelectedAnimalType = animalType;
                ViewBag.SearchTerm = searchTerm;

                return View("IndexUser", productsList);
            }
        }

        // Остальные методы остаются без изменений
        // GET: Products/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var product = await _context.Products
                .Include(p => p.Category)
                .FirstOrDefaultAsync(m => m.ProductID == id);

            if (product == null)
                return NotFound();

            // Добавляем запись в историю просмотров
            var userId = HttpContext.Session.GetInt32("UserID");
            if (userId.HasValue)
            {
                var viewHistoryService = HttpContext.RequestServices.GetService<Services.ViewHistoryService>();
                if (viewHistoryService != null)
                {
                    await viewHistoryService.AddViewAsync(userId.Value, product.ProductID);
                }
            }

            return View(product);
        }

        public IActionResult Create()
        {
            if (!IsAdmin())
                return RedirectToAction("Index");

            ViewData["CategoryID"] = new SelectList(_context.Categories, "CategoryID", "Name");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Product product, IFormFile? photoFile)
        {
            if (!IsAdmin())
                return RedirectToAction("Index");

            if (ModelState.IsValid)
            {
                if (photoFile != null && photoFile.Length > 0)
                {
                    using var ms = new MemoryStream();
                    await photoFile.CopyToAsync(ms);
                    product.Photo = ms.ToArray();
                }

                _context.Add(product);
                await _context.SaveChangesAsync();
                return RedirectToAction("Index", "Catalog");
            }

            ViewData["CategoryID"] = new SelectList(_context.Categories, "CategoryID", "Name", product.CategoryID);
            return View(product);
        }

        public async Task<IActionResult> Edit(int? id)
        {
            if (!IsAdmin())
                return RedirectToAction("Index");

            if (id == null)
                return NotFound();

            var product = await _context.Products.FindAsync(id);
            if (product == null)
                return NotFound();

            ViewData["CategoryID"] = new SelectList(_context.Categories, "CategoryID", "Name", product.CategoryID);
            return View(product);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Product product, IFormFile? photoFile)
        {
            if (!IsAdmin())
                return RedirectToAction("Index");

            if (id != product.ProductID)
                return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    if (photoFile != null && photoFile.Length > 0)
                    {
                        using var ms = new MemoryStream();
                        await photoFile.CopyToAsync(ms);
                        product.Photo = ms.ToArray();
                    }
                    else
                    {
                        var existingProduct = await _context.Products.AsNoTracking()
                            .FirstOrDefaultAsync(p => p.ProductID == id);
                        product.Photo = existingProduct?.Photo;
                    }

                    _context.Update(product);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ProductExists(product.ProductID))
                        return NotFound();
                    else
                        throw;
                }
                return RedirectToAction("Index", "Catalog");
            }

            ViewData["CategoryID"] = new SelectList(_context.Categories, "CategoryID", "Name", product.CategoryID);
            return View(product);
        }

        public async Task<IActionResult> Delete(int? id)
        {
            if (!IsAdmin())
                return RedirectToAction("Index");

            if (id == null)
                return NotFound();

            var product = await _context.Products
                .Include(p => p.Category)
                .FirstOrDefaultAsync(m => m.ProductID == id);

            if (product == null)
                return NotFound();

            return View(product);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            if (!IsAdmin())
                return RedirectToAction("Index");

            var product = await _context.Products.FindAsync(id);
            if (product != null)
            {
                _context.Products.Remove(product);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Index", "Catalog");
        }

        private bool ProductExists(int id)
        {
            return _context.Products.Any(e => e.ProductID == id);
        }

        private bool IsAdmin()
        {
            return HttpContext.Session.GetString("IsAdmin") == "true";
        }

        [HttpGet]
        public async Task<IActionResult> Search(string term)
        {
            if (string.IsNullOrWhiteSpace(term) || term.Length < 2)
            {
                return Json(new List<object>());
            }

            var suggestions = await _context.Products
                .Where(p => p.Name.Contains(term))
                .Select(p => p.Name)
                .Distinct()
                .Take(10)
                .ToListAsync();

            var results = suggestions.Select(s => new
            {
                label = s,
                value = s
            }).ToList();
            return Json(results);
        }

        public async Task<IActionResult> SearchProduct(string searchTerm)
        {
            return RedirectToAction("Index", new { searchTerm = searchTerm });
        }


    }
}