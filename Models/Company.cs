using System.ComponentModel.DataAnnotations;

namespace InvoDesk.Models
{
    public class Company
    {
        public int Id { get; set; }

        [Required]
        public string CompanyName { get; set; } = string.Empty;

        public string? GSTIN { get; set; }

        [Required]
        public string Address { get; set; } = string.Empty;

        public string? City { get; set; }

        public string? State { get; set; }

        public string? Pincode { get; set; }

        public string? Phone { get; set; }

        public string? Email { get; set; }

        public string? LogoPath { get; set; }

        public string? BankName { get; set; }

        public string? AccountNumber { get; set; }

        public string? IFSC { get; set; }

        public string? UPI { get; set; }
        public string? TermsAndConditions { get; set; }

        public string? AuthorizedSignatoryName { get; set; }
    }
}
