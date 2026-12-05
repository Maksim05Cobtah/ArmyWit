namespace ArmiVit.Models
{
    public class Certificate
    {
        public int Id { get; set; }
        public string ImageUrl { get; set; } = string.Empty;

        public int AboutPageId { get; set; }
        public AboutPage AboutPage { get; set; }
    }
}