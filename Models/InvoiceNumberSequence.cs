using System.ComponentModel.DataAnnotations;

namespace InvoDesk.Models
{
    public class InvoiceNumberSequence
    {
        [Key]
        public string FinancialYear { get; set; } = string.Empty;

        public int LastNumber { get; set; }
    }
}
