using System.ComponentModel.DataAnnotations;

namespace InvoDesk.ViewModels
{
    public class InvoicePaymentViewModel
    {
        public int InvoiceId { get; set; }

        [Required]
        [Range(typeof(decimal), "1", "999999999",
            ErrorMessage = "Payment amount must be greater than zero.")]
        public decimal Amount { get; set; }

        public DateTime PaymentDate { get; set; } = DateTime.Today;

        [Required(ErrorMessage = "Please select a payment method.")]
        [RegularExpression("^(Cash|UPI|Bank Transfer|Card|Cheque)$",
            ErrorMessage = "Please select a valid payment method.")]
        public string PaymentMethod { get; set; } = string.Empty;

        public string? TransactionReference { get; set; }

        public string? Notes { get; set; }
    }
}
