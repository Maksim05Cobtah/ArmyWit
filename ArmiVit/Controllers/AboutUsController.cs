using ArmiVit.Models;
using ArmiVit.Models.ViewsModel;
using Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Runtime.InteropServices;

namespace ArmiVit.Controllers
{
    public class AboutUsController : Controller

    {

        private readonly AppDbContext _context;

        public AboutUsController(AppDbContext context)
        {
            _context = context;
        }

        private void DeleteImage(string? imagePath)
        {
            if (string.IsNullOrEmpty(imagePath))
                return;

            string fileName = Path.GetFileName(imagePath);

            string filePath = Path.Combine(
                 Directory.GetCurrentDirectory(),
                "uploads",
                "header",
                fileName
            );

            if (System.IO.File.Exists(filePath))
            {
                System.IO.File.Delete(filePath);
                
            }
        }


        private async Task<string?> SaveImageAsync(
            IFormFile? file,
            string? oldPath,
            string folder)
        {
            if (file == null || file.Length == 0)
                return oldPath;

            var uploadsFolder = Path.Combine(
                Directory.GetCurrentDirectory(),
                "wwwroot",
                "uploads",
                folder
            );

            Directory.CreateDirectory(uploadsFolder);

            var fileName = Guid.NewGuid().ToString()
                + Path.GetExtension(file.FileName);

            var filePath = Path.Combine(uploadsFolder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            return $"/uploads/{folder}/{fileName}";
        }

        public async Task<IActionResult> Index()
        {
            if (await _context.AboutPages.AnyAsync())
            {
                var aboutPage = await _context.AboutPages
                    .Include(a => a.Images)
                    .Include(a => a.Services)
                        .ThenInclude(r => r.Results)
                    .Include(a => a.Services)
                        .ThenInclude(r => r.GetIns)
                    .Include(a => a.Certificates)
                    .OrderByDescending(x => x.Id)
                    .FirstOrDefaultAsync();

                if (aboutPage != null)
                {
                    return View(new AboutMeViewModel
                    {
                        AboutMe = aboutPage.AboutMeText1,
                        Experience = aboutPage.ExperienceText1,
                        ImagePath = aboutPage.Images?.ImgPath,
                        Services = aboutPage.Services?.Where(x => x.IsDeleted != true).ToList() ?? new List<Service>(),
                        Certeficates = aboutPage.Certificates
                    });
                }
            }

            var conf = new AboutPage
            {
                AboutMeText1 = string.Empty,
                ExperienceText1 = string.Empty,
                Services = new List<Service>()
            };

            _context.AboutPages.Add(conf);
            await _context.SaveChangesAsync();

            return View(new AboutMeViewModel
            {
                AboutMe = conf.AboutMeText1,
                Experience = conf.ExperienceText1,
                ImagePath = null,
                Services = new List<Service>()
            });
        }

        [HttpPost]
        public async Task<int> GetLastSaveId()
        {
            var lastsave = await _context.AboutPages.OrderBy(x => x.Id).LastAsync();
            return lastsave.Id;
        }

        [HttpPost]

        public IActionResult DeleteService(int id)
        {
            var service = _context.Services.Where(x => x.Id == id).FirstOrDefault();
            service.IsDeleted = true;
            _context.SaveChanges();

            return Ok();
        }

        [HttpPost]

        public IActionResult DeleteCerteficate (int id)
        {
            var cert = _context.Certificates.Where(x => x.Id == id).FirstOrDefault();
            if (cert == null)
                return NotFound();
            DeleteImage(cert.ImageUrl);
            _context.Certificates.Remove(cert);
            _context.SaveChanges();
            return Ok();
        }

        [HttpPost]
        public async Task<IActionResult> SaveServices(List<Service> services)
        {
            int aboutPageId = await GetLastSaveId();

            foreach (var service in services)
            {
                if (service.Id == 0)
                {
                    service.AboutPageId = aboutPageId;
                    _context.Services.Add(service);
                }
                else
                {
                    var existingService = await _context.Services
                        .Include(s => s.Results)
                        .Include(s => s.GetIns)
                        .FirstOrDefaultAsync(s => s.Id == service.Id);

                    if (existingService == null)
                        continue;

                    existingService.Name = service.Name;
                    existingService.Price = service.Price;
                    existingService.Time = service.Time;

                    existingService.IsDeleted = service.IsDeleted;

                    existingService.IsPgkOffers = service.IsPgkOffers;
                    existingService.IsService = service.IsService;
                    existingService.IsAccompaniment = service.IsAccompaniment;
                    existingService.Results = service.Results
                        .Where(x => x.Texts != null &&
                                    x.Texts != String.Empty &&
                                    x.Texts != " " &&
                                    x.Texts != "null")
                        .ToList();

                    existingService.GetIns = service.GetIns
                        .Where(x => x.Texts != null &&
                                    x.Texts != String.Empty &&
                                    x.Texts != " " &&
                                    x.Texts != "null")
                        .ToList();
                }
            }

            await _context.SaveChangesAsync();

            return Ok();
        }

        [HttpPost]

        public async Task<IActionResult>  SaveSerteficate(List<IFormFile> Imgs)
        {

            int aboutPageId = await GetLastSaveId();

            foreach (var img in Imgs)
            {
                var cert = new Certificate { };
                cert.ImageUrl = await SaveImageAsync(img, "CerteficateImages", "CerteficateImages");
                cert.AboutPageId = aboutPageId;
                _context.Add(cert);
            }
            await _context.SaveChangesAsync();

            return Ok();
        }

        [HttpPost]
        public async Task<IActionResult> SaveInfo(AboutMeViewModel model)
        {
            var conf = await _context.AboutPages
                .Include(a => a.Images)
                .Include(a => a.Services)
                    .ThenInclude(s => s.GetIns)
                .Include(a => a.Services)
                    .ThenInclude(s => s.Results)
                .OrderByDescending(a => a.Id)
                .FirstOrDefaultAsync();

            if (conf == null)
            {
                conf = new AboutPage();
                _context.AboutPages.Add(conf);
                await _context.SaveChangesAsync();
            }

            conf.AboutMeText1 = model.AboutMe;
            conf.ExperienceText1 = model.Experience;

            if (model.MainImage != null && model.MainImage.Length > 0)
            {
                var img = await SaveImageAsync(
                    model.MainImage,
                    conf.Images?.ImgPath,
                    "ABTUS"
                );

                if (conf.Images == null)
                    conf.Images = new Images();

                conf.Images.ImgPath = img;
                conf.Images.AboutPageId = conf.Id;
            }

            // Видаляємо старі послуги

            await _context.SaveChangesAsync();

            // Додаємо нові послуги
/*            var services = model.Services ?? new List<Service>();

            foreach (var service in services)
            {
                service.Id = 0;
                service.AboutPageId = conf.Id;

                foreach (var getIn in service.GetIns ?? new List<GetIn>())
                    getIn.Id = 0;

                foreach (var result in service.Results ?? new List<Result>())
                    result.Id = 0;
            }*/

            await SaveServices(model.Services);

            await SaveSerteficate(model.Certeficate_Images);
/*
            _context.Services.AddRange(services);*/

            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }

    }
}
