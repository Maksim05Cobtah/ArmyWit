
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Http;

namespace Models
{
    public class BlogPost
    {
        public int Id { get; set; }

        [Required]
        [StringLength(200)]
        public string Title { get; set; } = "";

        [StringLength(500)]
        public string? ShortDescription { get; set; }

        [Required]
        public string Content { get; set; } = "";

        public string? ImagePath { get; set; }

        [Required]
        public string Category { get; set; } = "Здоров'я";

        public string? Author { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime? PublishedAt { get; set; }

        public bool IsPublished { get; set; } = false;

        public bool IsDeleted { get; set; } = false;

        [NotMapped]
        public IFormFile? ImageFile { get; set; }
    }
}
