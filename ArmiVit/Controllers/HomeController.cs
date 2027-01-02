
using ArmiVit.Models;
using ArmiVit.Models.ViewsModel;
using ArmiVit.Services;
using Azure.Core;
using Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using Telegram.Bot.Requests.Abstractions;
using System.Text;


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



        [HttpPost]
        public async Task<IActionResult> OfferConsultation(
    [FromBody] OfferOrderRequest order)
        {
            if (order == null || order.Items == null ||
                order.Items.Count == 0 || order.Items.Count > 50)
            {
                return BadRequest("Кошик порожній або містить забагато позицій.");
            }

            string custName = order.CustName?.Trim() ?? "";
            string custPhone = order.CustPhone?.Trim() ?? "";

            int digits = custPhone.Count(char.IsDigit);

            if (custName.Length == 0 ||
                custName.Length > 60 ||
                custPhone.Length > 20 ||
                digits < 10)
            {
                return BadRequest("Перевірте ім'я та номер телефону.");
            }

            var requests = new List<ConsultationRequest>();
            var message = new StringBuilder();

            decimal total = 0;

            message.AppendLine("🛒 НОВЕ ЗАМОВЛЕННЯ ARmiVIT!");
            message.AppendLine();
            message.AppendLine($"👤 Ім'я: {custName}");
            message.AppendLine($"📞 Телефон: {custPhone}");
            message.AppendLine();
            message.AppendLine("📦 СПИСОК ЗАМОВЛЕННЯ:");
            message.AppendLine();

            int number = 1;

            foreach (var item in order.Items)
            {
                if (item.Id <= 0 ||
                    item.Quantity < 1 ||
                    item.Quantity > 99)
                {
                    return BadRequest("Некоректні дані товару.");
                }

                if (item.IsProduct)
                {
                    var product = await _context.Products
                        .FirstOrDefaultAsync(p =>
                            p.Id == item.Id && !p.IsDeleted);

                    if (product == null)
                        return NotFound("Товар не знайдено.");

                    decimal itemTotal = product.Price * item.Quantity;
                    total += itemTotal;

                    message.AppendLine(
                        $"{number}. 🛍 {product.Name}");

                    message.AppendLine(
                        $"   Кількість: {item.Quantity} шт.");

                    message.AppendLine(
                        $"   Ціна: {product.Price:N2} грн");

                    message.AppendLine(
                        $"   Сума: {itemTotal:N2} грн");

                    requests.Add(new ConsultationRequest
                    {
                        ProductId = product.Id,
                        ProductName = product.Name,
                        CustomerName = custName,
                        Phone = custPhone,
                        CreatedAt = DateTime.UtcNow
                    });
                }
                else
                {
                    var service = await _context.Services
                        .FirstOrDefaultAsync(s =>
                            s.Id == item.Id && !s.IsDeleted);

                    if (service == null)
                        return NotFound("Послугу не знайдено.");

                    message.AppendLine(
                        $"{number}. 🔧 {service.Name}");

                    message.AppendLine(
                        $"   Кількість: {item.Quantity} шт.");

                    requests.Add(new ConsultationRequest
                    {
                        ServiceId = service.Id,
                        ServiceName = service.Name,
                        CustomerName = custName,
                        Phone = custPhone,
                        CreatedAt = DateTime.UtcNow
                    });
                }

                message.AppendLine();
                number++;
            }

            message.AppendLine("------------------------");
            message.AppendLine($"💰 ЗАГАЛЬНА СУМА: {total:N2} грн");
            message.AppendLine();
            message.AppendLine(
                $"📅 Дата: {DateTime.Now:dd.MM.yyyy HH:mm}");

            message.AppendLine();
            message.AppendLine("🌐 Сайт: ArmiVit");

            // Зберігаємо всі позиції замовлення
            await _context.ConsultationRequests.AddRangeAsync(requests);

            await _context.SaveChangesAsync();

            // ОДНЕ повідомлення в Telegram
            try
            {
                await _telegram.SendMessageAsync(message.ToString());

                _logger.LogInformation(
                    "Замовлення успішно надіслано в Telegram.");
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Помилка надсилання замовлення в Telegram.");
            }

            return Ok("Замовлення успішно оформлено!");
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
