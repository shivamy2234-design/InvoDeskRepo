using System.ComponentModel.DataAnnotations;

namespace InvoDesk.Models
{
    public class Product
    {
        public int Id { get; set; }

        [Required]
        public string ProductName { get; set; } = string.Empty;

        public string? Description { get; set; }

        public string? HSNCode { get; set; }

        [Required]
        public decimal Price { get; set; }

        [Required]
        public decimal GSTRate { get; set; }

        public string? Unit { get; set; }
    }
}
