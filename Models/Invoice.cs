using System.ComponentModel.DataAnnotations;

namespace InvoDesk.Models
{
    public class Invoice
    {
        public int Id { get; set; }

        [Required]
        public string InvoiceNumber { get; set; } = string.Empty;

        public DateTime InvoiceDate { get; set; } = DateTime.Today;

        public DateTime? DueDate { get; set; }

        public int CustomerId { get; set; }

        public Customer? Customer { get; set; }
        public int CompanyId { get; set; }

        public Company? Company { get; set; }

        public decimal SubTotal { get; set; }

        public decimal Discount { get; set; }

        public decimal TaxableAmount { get; set; }

        public decimal CGST { get; set; }

        public decimal SGST { get; set; }

        public decimal IGST { get; set; }

        public decimal GrandTotal { get; set; }

        public string Status { get; set; } = "Draft";

        public string? Notes { get; set; }

        public List<InvoiceItem> InvoiceItems { get; set; } = new List<InvoiceItem>();
        public List<InvoicePayment> Payments { get; set; } = new List<InvoicePayment>();
    }
}
