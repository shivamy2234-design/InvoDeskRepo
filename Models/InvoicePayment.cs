using System.ComponentModel.DataAnnotations;

namespace InvoDesk.Models
{
    public class InvoicePayment
    {
        public int Id { get; set; }

        public int InvoiceId { get; set; }

        public Invoice? Invoice { get; set; }

        [Required]
        public decimal Amount { get; set; }

        public DateTime PaymentDate { get; set; } = DateTime.Today;

        [Required]
        public string PaymentMethod { get; set; } = string.Empty;

        public string? TransactionReference { get; set; }

        public string? Notes { get; set; }
        public List<InvoicePayment> Payments { get; set; } = new List<InvoicePayment>();
    }
}