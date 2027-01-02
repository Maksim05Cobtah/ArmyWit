
using ArmiVit.Models;
using Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace ArmiVit.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ConsultationsController : Controller
    {
        private readonly AppDbContext _context;

        public ConsultationsController(AppDbContext context)
        {
            _context = context;
        }

        public IActionResult Index(string? status)
        {
            var active = _context.ConsultationRequests
                .Where(c => !c.IsDeleted);

            ViewBag.NewCount = active.Count(c => !c.IsProcessed);
            ViewBag.DoneCount = active.Count(c => c.IsProcessed);
            ViewBag.Status = status;

            var query = active
                .Include(c => c.Product)
                .AsQueryable();

            if (status == "new")
            {
                query = query.Where(c => !c.IsProcessed);
            }
            else if (status == "done")
            {
                query = query.Where(c => c.IsProcessed);
            }

            var items = query
                .OrderBy(c => c.IsProcessed)
                .ThenByDescending(c => c.CreatedAt)
                .ToList();

            return View(items);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ToggleProcessed(int id, string? status)
        {
            var item = _context.ConsultationRequests
                .FirstOrDefault(c =>
                    c.Id == id && !c.IsDeleted);

            if (item == null)
                return NotFound();

            item.IsProcessed = !item.IsProcessed;

            _context.SaveChanges();

            return RedirectToAction(
                nameof(Index), new { status });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id, string? status)
        {
            var item = _context.ConsultationRequests
                .FirstOrDefault(c =>
                    c.Id == id && !c.IsDeleted);

            if (item == null)
                return NotFound();

            item.IsDeleted = true;

            _context.SaveChanges();

            return RedirectToAction(
                nameof(Index), new { status });
        }
    }
}
