using System.ComponentModel.DataAnnotations;

namespace InvoDesk.Models
{
    public class Customer
    {
        public int Id { get; set; }

        [Required]
        public string CustomerName { get; set; } = string.Empty;

        public string? GSTIN { get; set; }

        public string? Phone { get; set; }

        public string? Email { get; set; }

        [Required]
        public string Address { get; set; } = string.Empty;

        public string? City { get; set; }

        public string? State { get; set; }

        public string? Pincode { get; set; }
    }
}
