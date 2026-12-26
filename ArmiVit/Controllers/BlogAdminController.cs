
using Data;
using Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace Controllers
{
    [Authorize(Roles = "Admin")]
    public class BlogAdminController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public BlogAdminController(
            AppDbContext context,
            IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        public async Task<IActionResult> Index()
        {
            var posts = await _context.BlogPosts
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync();

            return View(posts);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new BlogPost());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(BlogPost model)
        {
            if (!ModelState.IsValid)
                return View(model);

            if (model.ImageFile != null)
            {
                model.ImagePath = await SaveImage(model.ImageFile);

                if (model.ImagePath == null)
                {
                    ModelState.AddModelError("ImageFile", "Недопустимий файл зображення.");
                    return View(model);
                }
            }

            model.CreatedAt = DateTime.Now;
            model.Author = User.Identity?.Name;
            model.IsDeleted = false;

            if (model.IsPublished)
                model.PublishedAt = DateTime.Now;

            _context.BlogPosts.Add(model);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Статтю успішно створено!";

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var post = await _context.BlogPosts.FindAsync(id);

            if (post == null)
                return NotFound();

            return View(post);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(BlogPost model)
        {
            var post = await _context.BlogPosts.FindAsync(model.Id);

            if (post == null)
                return NotFound();

            if (!ModelState.IsValid)
                return View(post);

            post.Title = model.Title;
            post.ShortDescription = model.ShortDescription;
            post.Content = model.Content;
            post.Category = model.Category;

            if (model.ImageFile != null)
            {
                var newImage = await SaveImage(model.ImageFile);

                if (newImage == null)
                {
                    ModelState.AddModelError("ImageFile", "Недопустимий файл зображення.");
                    return View(post);
                }

                DeleteImage(post.ImagePath);
                post.ImagePath = newImage;
            }

            if (model.IsPublished && !post.IsPublished)
                post.PublishedAt = DateTime.Now;

            if (!model.IsPublished)
                post.PublishedAt = null;

            post.IsPublished = model.IsPublished;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Статтю оновлено!";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var post = await _context.BlogPosts.FindAsync(id);

            if (post == null)
                return NotFound();

            post.IsDeleted = true;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadImage(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { error = "Файл не вибрано." });

            var imagePath = await SaveImage(file);

            if (imagePath == null)
                return BadRequest(new { error = "Недопустиме зображення." });

            return Json(new
            {
                location = "/images/blog/" + imagePath
            });
        }

        private async Task<string?> SaveImage(IFormFile file)
        {
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

            if (!allowedExtensions.Contains(extension))
                return null;

            if (file.Length > 5 * 1024 * 1024)
                return null;

            var folder = Path.Combine(
                _environment.WebRootPath,
                "images",
                "blog"
            );

            Directory.CreateDirectory(folder);

            var fileName = Guid.NewGuid().ToString("N") + extension;

            var path = Path.Combine(folder, fileName);

            using (var stream = new FileStream(path, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            return fileName;
        }

        private void DeleteImage(string? fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                return;

            var path = Path.Combine(
                _environment.WebRootPath,
                "images",
                "blog",
                Path.GetFileName(fileName)
            );

            if (System.IO.File.Exists(path))
                System.IO.File.Delete(path);
        }
    }
}
