namespace ArmiVit.Models.ViewsModel
{
    public class AboutMeViewModel
    {
        public IFormFile MainImage { get; set; }
        public string ImagePath { get; set; }
        public int ImageId { get; set; }

        public string AboutMe { get; set; }
        public string Experience { get; set; }
        public List<IFormFile> Certeficate_Images { get; set; } = new List<IFormFile>();
        public List<Service> Services { get; set; } = new List<Service>();
        public List<Certificate> Certeficates { get; set; } = new List<Certificate>();
    }
}