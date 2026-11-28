using System.Text.Json.Serialization;

namespace ArmiVit.Models
{
    public class Service
    {
        public string? Name { get; set; }
        public int Id { get; set; }

        public int AboutPageId { get; set; }

        public List<Result> Results { get; set; } = new();
        public List<GetIn> GetIns { get; set; } = new();

        public AboutPage AboutPage { get; set; }

        public string? Price { get; set; }
        public string? Time { get; set; }

        public bool IsDeleted { get; set; }

        public bool? IsAccompaniment { get; set; } = false;
        public bool? IsPgkOffers { get; set; } = false;
        public bool? IsService { get; set; } = false;
    }
}