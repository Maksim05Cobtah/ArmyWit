using ArmiVit.Models;
using ArmiVit.Models.ViewsModel;
using Microsoft.AspNetCore.Mvc;
using Data;
using System.Diagnostics;
using Microsoft.EntityFrameworkCore;

namespace ArmiVit.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _context;

        public HomeController(AppDbContext context)
        {
            _context = context;
        }

        public IActionResult Index(
     string? searchTerm,
     decimal? minPrice,
     decimal? maxPrice)
        {
            // Найдорожчий товар серед усіх НЕ видалених (не залежить від пошуку і фільтра)
            var maxProductPrice = _context.Products
                .Where(p => !p.IsDeleted)
                .Max(p => (decimal?)p.Price) ?? 0;

            // Беремо лише НЕ видалені товари
            var productsQuery = _context.Products
                .Where(p => !p.IsDeleted)
                .AsQueryable();

            // Пошук
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                productsQuery = productsQuery.Where(p =>
                    p.Name.Contains(searchTerm) ||
                    p.Description.Contains(searchTerm));
            }

            // Мінімальна ціна
            if (minPrice.HasValue)
            {
                productsQuery = productsQuery.Where(p =>
                    p.Price >= minPrice.Value);
            }

            // Максимальна ціна
            if (maxPrice.HasValue)
            {
                productsQuery = productsQuery.Where(p =>
                    p.Price <= maxPrice.Value);
            }

            var products = productsQuery.ToList();

            // Категорії теж тільки активні
            var categories = _context.Categories
                .Where(x => !x.IsDeleted)
                .ToList();

            var model = new ProductViewModel
            {
                Products = products,
                Categories = categories,
                SearchTerm = searchTerm,
                PriceRangeMax = maxProductPrice   // додано: кінець шкали
            };

            return View(model);
        }

        public IActionResult Category(int id)
        {
            var category = _context.Categories
                .FirstOrDefault(c => c.Id == id && !c.IsDeleted);

            if (category == null)
            {
                return NotFound();
            }

            // Тільки НЕ видалені товари
            var products = _context.Products
                .Where(p =>
                    p.CategoryId == id &&
                    !p.IsDeleted)
                .ToList();

            var model = new ProductViewModel
            {
                Categories = _context.Categories
                    .Where(x => !x.IsDeleted)
                    .ToList(),

                Products = products
            };

            ViewBag.CategoryName = category.Name;

            return View(model); 
        }

        public IActionResult AboutMe()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            var about = _context.AboutPages.Include(c => c.Images).FirstOrDefault();
            var privacy = _context.Services.Include(p => p.Results).Include(p => p.GetIns).ToList();
            var aboutme = new AboutPageViewModel()
            {
                About = about,
                Services = privacy,
                certificates =_context.Certificates.ToList()

            };

            return View(aboutme);
        }

        [ResponseCache(
            Duration = 0,
            Location = ResponseCacheLocation.None,
            NoStore = true)]

        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId =
                    Activity.Current?.Id ??
                    HttpContext.TraceIdentifier
            });
        }


        public IActionResult Pigeon(int id)
        {
            var product = _context.Products
                .Include(p => p.Category)
                .FirstOrDefault(p => p.Id == id && !p.IsDeleted);

            if (product == null) return NotFound();
            return View(product);
        }

        // Встав у HomeController. Це ЗАМІНА попереднього методу Consultation (де був TODO).
        // Угорі файлу потрібен  using Models;  (для ConsultationRequest).

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Consultation(int productId, string? customerName, string? phone)
        {
            var product = _context.Products
                .FirstOrDefault(p => p.Id == productId && !p.IsDeleted);

            if (product == null)
            {
                return NotFound();
            }

            customerName = customerName?.Trim() ?? "";
            phone = phone?.Trim() ?? "";

            var digits = phone.Count(char.IsDigit);

            // Перевірка на сервері (браузерну перевірку можна обійти)
            if (customerName.Length == 0 || customerName.Length > 60 ||
                phone.Length > 20 || digits < 10)
            {
                TempData["ConsultationError"] = "Перевірте дані: вкажіть ім’я та номер телефону (мінімум 10 цифр).";
                return RedirectToAction("Pigeon", "Home", new { id = productId }, "consultation");
            }

            _context.ConsultationRequests.Add(new ConsultationRequest
            {
                ProductId = product.Id,
                ProductName = product.Name,
                CustomerName = customerName,
                Phone = phone,
                CreatedAt = DateTime.UtcNow
            });
            _context.SaveChanges();

            TempData["ConsultationSent"] = true;
            return RedirectToAction("Pigeon", "Home", new { id = productId }, "consultation");
        }

    }
}