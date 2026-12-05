using Models;
using System.ComponentModel.DataAnnotations;

namespace ArmiVit.Models
{
    public class ConsultationRequest
    {

        public int Id { get; set; }

        [Required, MaxLength(60)]
        public string CustomerName { get; set; } = string.Empty;

        [Required, MaxLength(20)]
        public string Phone { get; set; } = string.Empty;

        // Товар, зі сторінки якого прийшла заявка
        public int? ProductId { get; set; }
        public Product? Product { get; set; }

        // Назва товару на момент заявки: лишається, навіть якщо товар потім змінять або видалять
        public string? ProductName { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Менеджер уже передзвонив
        public bool IsProcessed { get; set; }

        // М'яке видалення, як у решти вашого сайту
        public bool IsDeleted { get; set; } = false;
    }
}
