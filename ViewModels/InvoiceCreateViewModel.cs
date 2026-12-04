using InvoDesk.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace InvoDesk.ViewModels
{
    public class InvoiceCreateViewModel
    {
        [Required]
        public int CustomerId { get; set; }

        public DateTime InvoiceDate { get; set; } = DateTime.Today;

        public DateTime? DueDate { get; set; }

        public decimal Discount { get; set; }

        public string? Notes { get; set; }

        public List<InvoiceLineViewModel> Items { get; set; } = new();

        public List<SelectListItem> Customers { get; set; } = new();

        public List<SelectListItem> Products { get; set; } = new();
        public List<Product> ProductDetails { get; set; } = new();
    }

    public class InvoiceLineViewModel
    {
        public int ProductId { get; set; }

        public decimal Quantity { get; set; }
    }
}
