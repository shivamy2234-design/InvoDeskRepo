using InvoDesk.Models;

namespace InvoDesk.ViewModels
{
    public class DashboardViewModel
    {
        public int TotalInvoices { get; set; }

        public decimal TotalSales { get; set; }

        public decimal TotalReceived { get; set; }

        public decimal PendingAmount { get; set; }

        public int PaidInvoices { get; set; }

        public List<Invoice> RecentInvoices { get; set; } = new();

        public List<MonthlySalesViewModel> MonthlySales { get; set; } = new();
    }

    public class MonthlySalesViewModel
    {
        public string Month { get; set; } = string.Empty;

        public decimal TotalSales { get; set; }
    }
}
