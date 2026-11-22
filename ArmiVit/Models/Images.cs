using Models;

namespace ArmiVit.Models
{
    public class Images
    {
        public int id { get; set; }
        public string? ImgPath { get; set; }
        public int? AboutPageId { get; set; }

        public bool IsDeleted { get; set; } = false;
        public AboutPage Page = new AboutPage();
    }
}