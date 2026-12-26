
using ArmiVit.Models;
using ArmiVit.Models.ViewsModel;
using ArmiVit.Services;
using Azure.Core;
using Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using Telegram.Bot.Requests.Abstractions;

namespace ArmiVit.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _context;
        private readonly ILogger<HomeController> _logger;
        private readonly TelegramNotificationService _telegram;

        public HomeController(
            AppDbContext context,
            TelegramNotificationService telegram,
            ILogger<HomeController> logger)
        {
            _context = context;
            _telegram = telegram;
            _logger = logger;
        }
        public IActionResult Index(
            string? searchTerm,
            decimal? minPrice,
            decimal? maxPrice)
        {
            var maxProductPrice = _context.Products
                .Where(p => !p.IsDeleted)
                .Max(p => (decimal?)p.Price) ?? 0;

            var productsQuery = _context.Products
                .Where(p => !p.IsDeleted)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                productsQuery = productsQuery.Where(p =>
                    p.Name.Contains(searchTerm) ||
                    (p.Description != null &&
                     p.Description.Contains(searchTerm)));
            }

            if (minPrice.HasValue)
            {
                productsQuery = productsQuery.Where(p =>
                    p.Price >= minPrice.Value);
            }

            if (maxPrice.HasValue)
            {
                productsQuery = productsQuery.Where(p =>
                    p.Price <= maxPrice.Value);
            }

            var products = productsQuery.ToList();

            var categories = _context.Categories
                .Where(x => !x.IsDeleted)
                .ToList();

            var model = new ProductViewModel
            {
                Products = products,
                Categories = categories,
                SearchTerm = searchTerm,
                PriceRangeMax = maxProductPrice
            };

            return View(model);
        }

        public IActionResult Category(int id)
        {
            var category = _context.Categories
                .FirstOrDefault(c => c.Id == id && !c.IsDeleted);

            if (category == null)
                return NotFound();

            var products = _context.Products
                .Where(p => p.CategoryId == id && !p.IsDeleted)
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
            var about = _context.AboutPages
                .Include(c => c.Images)
                .FirstOrDefault();

            var privacy = _context.Services
                .Include(p => p.Results)
                .Include(p => p.GetIns)
                .ToList();

            var aboutme = new AboutPageViewModel()
            {
                About = about,
                Services = privacy,
                certificates = _context.Certificates.ToList()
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
                .FirstOrDefault(p =>
                    p.Id == id && !p.IsDeleted);

            if (product == null)
                return NotFound();

            return View(product);
        }

        [HttpPost]


        public async Task<IActionResult> OfferConsultation(
    int? productId,
    int? serviceId,
    string? custName,
    string? custPhone)
        {
            // Перевірка імені та телефону
            custName = custName?.Trim() ?? "";
            custPhone = custPhone?.Trim() ?? "";

            int digits = custPhone.Count(char.IsDigit);

            if (custName.Length == 0 ||
                custName.Length > 60 ||
                custPhone.Length > 20 ||
                digits < 10)
            {
                return BadRequest("Перевірте ім'я та номер телефону.");
            }

            if ((productId == null && serviceId == null) ||
                (productId != null && serviceId != null))
            {
                return BadRequest("Неправильно вказано товар або послугу.");
            }

            string itemName;
            string itemType;

            // Заявка на товар
            if (productId != null)
            {
                var product = await _context.Products
                    .FirstOrDefaultAsync(p =>
                        p.Id == productId && !p.IsDeleted);

                if (product == null)
                    return NotFound("Товар не знайдено.");

                itemName = product.Name;
                itemType = "🛒 Товар";

                var request = new ConsultationRequest
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    CustomerName = custName,
                    Phone = custPhone,
                    CreatedAt = DateTime.UtcNow
                };

                _context.ConsultationRequests.Add(request);
            }
            // Заявка на послугу
            else
            {
                var service = await _context.Services
                    .FirstOrDefaultAsync(s =>
                        s.Id == serviceId && !s.IsDeleted);

                if (service == null)
                    return NotFound("Послугу не знайдено.");

                itemName = service.Name;
                itemType = "🔧 Послуга";

                var request = new ConsultationRequest
                {
                    ServiceId = service.Id,
                    ServiceName = service.Name,
                    CustomerName = custName,
                    Phone = custPhone,
                    CreatedAt = DateTime.UtcNow
                };

                _context.ConsultationRequests.Add(request);
            }

            // Збереження заявки в базу даних
            await _context.SaveChangesAsync();

            // Формування Telegram повідомлення
            string message = $"""
    📩 НОВА ЗАЯВКА НА КОНСУЛЬТАЦІЮ!

    👤 Ім'я: {custName}
    📞 Телефон: {custPhone}

    {itemType}: {itemName}

    📅 Дата: {DateTime.Now:dd.MM.yyyy HH:mm}

    🌐 Сайт: ArmiVit
    """;

            // Надсилання повідомлення в Telegram
            try
            {
                await _telegram.SendMessageAsync(message);

                _logger.LogInformation(
                    "Telegram повідомлення успішно надіслано.");
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Помилка надсилання Telegram повідомлення.");
            }

            return Ok("Заявку успішно відправлено!");
        }




        // Надсилання заявки на консультацію
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Consultation(
            int productId,
            string? customerName,
            string? phone)
        {

            var product = await _context.Products
                .FirstOrDefaultAsync(p =>
                    p.Id == productId && !p.IsDeleted);

            if (product == null)
                return NotFound();

            customerName = customerName?.Trim() ?? "";
            phone = phone?.Trim() ?? "";

            var digits = phone.Count(char.IsDigit);

            if (customerName.Length == 0 ||
                customerName.Length > 60 ||
                phone.Length > 20 ||
                digits < 10)
            {
                TempData["ConsultationError"] =
                    "Перевірте ім'я та номер телефону.";

                return RedirectToAction(
                    "Pigeon",
                    "Home",
                    new { id = productId },
                    "consultation");
            }

            var request = new ConsultationRequest
            {
                ProductId = product.Id,
                ProductName = product.Name,
                CustomerName = customerName,
                Phone = phone,
                CreatedAt = DateTime.UtcNow
            };

            _context.ConsultationRequests.Add(request);

            await _context.SaveChangesAsync();

            string message = $"""
            🛒 НОВА ЗАЯВКА НА КОНСУЛЬТАЦІЮ!

            👤 Ім'я: {customerName}
            📞 Телефон: {phone}

            📦 Товар: {product.Name}
            💰 Ціна: {product.Price:N2} грн

            📅 Дата: {DateTime.Now:dd.MM.yyyy HH:mm}

            🌐 Сайт: ArmiVit
            """;
            try
            {
                await _telegram.SendMessageAsync(message);

                _logger.LogInformation("Telegram повідомлення успішно надіслано.");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Помилка надсилання Telegram повідомлення.");
            }
            try
            {
                await _telegram.SendMessageAsync(message);
            }
            catch (Exception ex)
            {
                Console.WriteLine(
                    $"Telegram error: {ex.Message}");
            }

            TempData["ConsultationSent"] = true;

            return RedirectToAction(
                "Pigeon",
                "Home",
                new { id = productId },
                "consultation");
        }
    }
}
