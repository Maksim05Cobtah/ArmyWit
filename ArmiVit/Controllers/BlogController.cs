
using Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Controllers
{
    public class BlogController : Controller
    {
        private readonly AppDbContext _context;

        public BlogController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string? category)
        {
            var query = _context.BlogPosts
                .Where(x => x.IsPublished && !x.IsDeleted);

            if (!string.IsNullOrWhiteSpace(category))
            {
                query = query.Where(x => x.Category == category);
            }

            var posts = await query
                .OrderByDescending(x => x.PublishedAt)
                .ToListAsync();

            return View(posts);
        }

        public async Task<IActionResult> Details(int id)
        {
            var post = await _context.BlogPosts
                .FirstOrDefaultAsync(x =>
                    x.Id == id &&
                    x.IsPublished &&
                    !x.IsDeleted);

            if (post == null)
                return NotFound();

            return View(post);
        }
    }
}
