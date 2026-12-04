using InvoDesk.Data;
using InvoDesk.Models;
using InvoDesk.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace InvoDesk.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var invoices = await _context.Invoices
                .Include(i => i.Payments)
                .ToListAsync();

            var issuedInvoices = invoices
                .Where(i => i.Status != "Draft")
                .ToList();

            int startYear = DateTime.Today.Month >= 4
                ? DateTime.Today.Year
                : DateTime.Today.Year - 1;

            var monthlySales = Enumerable.Range(0, 12)
                .Select(offset =>
                {
                    var monthDate = new DateTime(startYear, 4, 1)
                        .AddMonths(offset);

                    return new MonthlySalesViewModel
                    {
                        Month = monthDate.ToString("MMM"),

                        TotalSales = issuedInvoices
                            .Where(i => i.InvoiceDate.Year == monthDate.Year
                                && i.InvoiceDate.Month == monthDate.Month)
                            .Sum(i => i.GrandTotal)
                    };
                })
                .ToList();

            var model = new DashboardViewModel
            {
                TotalInvoices = invoices.Count,

                TotalSales = issuedInvoices
                    .Sum(i => i.GrandTotal),

                TotalReceived = invoices
                    .SelectMany(i => i.Payments)
                    .Sum(p => p.Amount),

                PendingAmount = issuedInvoices
                    .Sum(i => i.GrandTotal - i.Payments.Sum(p => p.Amount)),

                PaidInvoices = invoices.Count(i => i.Status == "Paid"),

                RecentInvoices = await _context.Invoices
                    .Include(i => i.Customer)
                    .OrderByDescending(i => i.Id)
                    .Take(5)
                    .ToListAsync(),

                MonthlySales = monthlySales
            };

            return View(model);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }
    }
}
