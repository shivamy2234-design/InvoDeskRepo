using InvoDesk.Data;
using InvoDesk.Models;
using InvoDesk.Services;
using InvoDesk.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace InvoDesk.Controllers
{
    [Authorize]
    public class InvoiceController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly InvoicePdfService _pdfService;

        public InvoiceController(ApplicationDbContext context, InvoicePdfService pdfService)
        {
            _context = context;
            _pdfService = pdfService;
        }

        public async Task<IActionResult> Create()
        {
            var company = await _context.Companies.FirstOrDefaultAsync();

            if (company == null)
            {
                TempData["Error"] = "Please add your company details first.";
                return RedirectToAction("Index", "Company");
            }

            var model = new InvoiceCreateViewModel();

            await LoadDropdowns(model);

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(InvoiceCreateViewModel model)
        {
            var company = await _context.Companies.FirstOrDefaultAsync();

            if (company == null)
            {
                return RedirectToAction("Index", "Company");
            }

            var customer = await _context.Customers
                .FirstOrDefaultAsync(c => c.Id == model.CustomerId);

            if (customer == null)
            {
                ModelState.AddModelError("CustomerId", "Please select a valid customer.");
            }

            var items = model.Items
                .Where(i => i.ProductId > 0)
                .ToList();

            if (items.Count == 0)
            {
                ModelState.AddModelError("", "Please add at least one product.");
            }

            if (items.Any(i => i.Quantity <= 0 || i.Quantity % 1 != 0))
            {
                ModelState.AddModelError("", "Quantity must be a whole number greater than zero.");
            }

            var productIds = items.Select(i => i.ProductId).Distinct().ToList();

            var products = await _context.Products
                .Where(p => productIds.Contains(p.Id))
                .ToListAsync();

            if (products.Count != productIds.Count)
            {
                ModelState.AddModelError("", "One or more selected products are invalid.");
            }

            if (model.Discount < 0)
            {
                ModelState.AddModelError("Discount", "Discount cannot be negative.");
            }

            if (ModelState.IsValid)
            {
                var productDictionary = products.ToDictionary(p => p.Id);

                decimal subTotal = 0;

                foreach (var item in items)
                {
                    var product = productDictionary[item.ProductId];
                    subTotal += product.Price * item.Quantity;
                }

                if (model.Discount > subTotal)
                {
                    ModelState.AddModelError("Discount", "Discount cannot be greater than subtotal.");
                }
                else
                {
                    decimal taxableAmount = subTotal - model.Discount;
                    decimal totalCGST = 0;
                    decimal totalSGST = 0;
                    decimal totalIGST = 0;

                    bool isSameState = string.Equals(
                        company.State?.Trim(),
                        customer!.State?.Trim(),
                        StringComparison.OrdinalIgnoreCase);

                    await using var transaction = await _context.Database
    .BeginTransactionAsync(IsolationLevel.Serializable);

                    int startYear = model.InvoiceDate.Month >= 4
                        ? model.InvoiceDate.Year
                        : model.InvoiceDate.Year - 1;

                    string financialYear = $"{startYear}-{(startYear + 1) % 100:D2}";

                    var sequence = await _context.InvoiceNumberSequences
                        .FirstOrDefaultAsync(s => s.FinancialYear == financialYear);

                    if (sequence == null)
                    {
                        sequence = new InvoiceNumberSequence
                        {
                            FinancialYear = financialYear,
                            LastNumber = 1
                        };

                        _context.InvoiceNumberSequences.Add(sequence);
                    }
                    else
                    {
                        sequence.LastNumber++;
                    }

                    string invoiceNumber = $"INV/{financialYear}/{sequence.LastNumber:D3}";

                    var invoice = new Invoice
                    {
                        InvoiceNumber = invoiceNumber,
                        InvoiceDate = model.InvoiceDate,
                        DueDate = model.DueDate,
                        CustomerId = customer.Id,
                        CompanyId = company.Id,
                        SubTotal = subTotal,
                        Discount = model.Discount,
                        TaxableAmount = taxableAmount,
                        Status = "Draft",
                        Notes = model.Notes
                    };

                    foreach (var item in items)
                    {
                        var product = productDictionary[item.ProductId];

                        decimal lineAmount = product.Price * item.Quantity;
                        decimal lineDiscount = subTotal > 0
                            ? model.Discount * lineAmount / subTotal
                            : 0;

                        decimal lineTaxable = lineAmount - lineDiscount;
                        decimal taxAmount = lineTaxable * product.GSTRate / 100;

                        decimal cgst = 0;
                        decimal sgst = 0;
                        decimal igst = 0;

                        if (isSameState)
                        {
                            cgst = taxAmount / 2;
                            sgst = taxAmount / 2;
                        }
                        else
                        {
                            igst = taxAmount;
                        }

                        totalCGST += cgst;
                        totalSGST += sgst;
                        totalIGST += igst;

                        invoice.InvoiceItems.Add(new InvoiceItem
                        {
                            ProductId = product.Id,
                            ProductName = product.ProductName,
                            HSNCode = product.HSNCode,
                            Quantity = item.Quantity,
                            Price = product.Price,
                            Discount = lineDiscount,
                            GSTRate = product.GSTRate,
                            TaxableAmount = lineTaxable,
                            CGST = cgst,
                            SGST = sgst,
                            IGST = igst,
                            TotalAmount = lineTaxable + taxAmount
                        });
                    }

                    invoice.CGST = totalCGST;
                    invoice.SGST = totalSGST;
                    invoice.IGST = totalIGST;
                    invoice.GrandTotal = taxableAmount + totalCGST + totalSGST + totalIGST;

                    _context.Invoices.Add(invoice);

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    TempData["Success"] = "Invoice created successfully.";

                    return RedirectToAction("Index");
                }
            }

            await LoadDropdowns(model);

            return View(model);
        }
        public async Task<IActionResult> Index(
    string? search,
    string? status,
    DateTime? fromDate,
    DateTime? toDate)
        {
            var query = _context.Invoices
                .Include(i => i.Customer)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(i =>
                    i.InvoiceNumber.Contains(search) ||
                    (i.Customer != null && i.Customer.CustomerName.Contains(search)));
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(i => i.Status == status);
            }

            if (fromDate.HasValue)
            {
                query = query.Where(i => i.InvoiceDate >= fromDate.Value);
            }

            if (toDate.HasValue)
            {
                var endDate = toDate.Value.Date.AddDays(1);

                query = query.Where(i => i.InvoiceDate < endDate);
            }

            ViewBag.Search = search;
            ViewBag.Status = status;
            ViewBag.FromDate = fromDate?.ToString("yyyy-MM-dd");
            ViewBag.ToDate = toDate?.ToString("yyyy-MM-dd");

            var invoices = await query
                .OrderByDescending(i => i.Id)
                .ToListAsync();

            return View(invoices);
        }

        private async Task LoadDropdowns(InvoiceCreateViewModel model)
        {
            model.Customers = await _context.Customers
                .Select(c => new SelectListItem
                {
                    Value = c.Id.ToString(),
                    Text = c.CustomerName
                })
                .ToListAsync();

            model.Products = await _context.Products
                .Select(p => new SelectListItem
                {
                    Value = p.Id.ToString(),
                    Text = p.ProductName
                })
                .ToListAsync();

            model.ProductDetails = await _context.Products
            .ToListAsync();
        }
        public async Task<IActionResult> Edit(int id)
        {
            var invoice = await _context.Invoices
                .Include(i => i.InvoiceItems)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (invoice == null)
            {
                return NotFound();
            }
            if (invoice.Status != "Draft")
            {
                TempData["Error"] = "Only draft invoices can be edited.";
                return RedirectToAction("Details", new { id });
            }

            var model = new InvoiceCreateViewModel
            {
                CustomerId = invoice.CustomerId,
                InvoiceDate = invoice.InvoiceDate,
                DueDate = invoice.DueDate,
                Discount = invoice.Discount,
                Notes = invoice.Notes,

                Items = invoice.InvoiceItems.Select(i => new InvoiceLineViewModel
                {
                    ProductId = i.ProductId,
                    Quantity = i.Quantity
                }).ToList()
            };

            await LoadDropdowns(model);

            return View(model);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, InvoiceCreateViewModel model)
        {
            var invoice = await _context.Invoices
                .Include(i => i.InvoiceItems)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (invoice == null)
            {
                return NotFound();
            }
            if (invoice.Status != "Draft")
            {
                TempData["Error"] = "Only draft invoices can be edited.";
                return RedirectToAction("Details", new { id });
            }

            var company = await _context.Companies
                .FirstOrDefaultAsync(c => c.Id == invoice.CompanyId);

            var customer = await _context.Customers
                .FirstOrDefaultAsync(c => c.Id == model.CustomerId);

            if (customer == null)
            {
                ModelState.AddModelError("CustomerId", "Please select a valid customer.");
            }

            var items = model.Items
                .Where(i => i.ProductId > 0)
                .ToList();

            if (items.Count == 0)
            {
                ModelState.AddModelError("", "Please add at least one product.");
            }

            if (items.Any(i => i.Quantity <= 0 || i.Quantity % 1 != 0))
            {
                ModelState.AddModelError("", "Quantity must be a whole number greater than zero.");
            }

            var productIds = items.Select(i => i.ProductId).Distinct().ToList();

            var products = await _context.Products
                .Where(p => productIds.Contains(p.Id))
                .ToListAsync();

            if (products.Count != productIds.Count)
            {
                ModelState.AddModelError("", "One or more selected products are invalid.");
            }

            if (model.Discount < 0)
            {
                ModelState.AddModelError("Discount", "Discount cannot be negative.");
            }

            if (ModelState.IsValid && company != null)
            {
                var productDictionary = products.ToDictionary(p => p.Id);

                decimal subTotal = 0;

                foreach (var item in items)
                {
                    var product = productDictionary[item.ProductId];
                    subTotal += product.Price * item.Quantity;
                }

                if (model.Discount > subTotal)
                {
                    ModelState.AddModelError("Discount", "Discount cannot be greater than subtotal.");
                }
                else
                {
                    decimal taxableAmount = subTotal - model.Discount;
                    decimal totalCGST = 0;
                    decimal totalSGST = 0;
                    decimal totalIGST = 0;

                    bool isSameState = string.Equals(
                        company.State?.Trim(),
                        customer!.State?.Trim(),
                        StringComparison.OrdinalIgnoreCase);

                    invoice.CustomerId = customer.Id;
                    invoice.InvoiceDate = model.InvoiceDate;
                    invoice.DueDate = model.DueDate;
                    invoice.SubTotal = subTotal;
                    invoice.Discount = model.Discount;
                    invoice.TaxableAmount = taxableAmount;
                    invoice.Notes = model.Notes;

                    invoice.InvoiceItems.Clear();

                    foreach (var item in items)
                    {
                        var product = productDictionary[item.ProductId];

                        decimal lineAmount = product.Price * item.Quantity;
                        decimal lineDiscount = subTotal > 0
                            ? model.Discount * lineAmount / subTotal
                            : 0;

                        decimal lineTaxable = lineAmount - lineDiscount;
                        decimal taxAmount = lineTaxable * product.GSTRate / 100;

                        decimal cgst = 0;
                        decimal sgst = 0;
                        decimal igst = 0;

                        if (isSameState)
                        {
                            cgst = taxAmount / 2;
                            sgst = taxAmount / 2;
                        }
                        else
                        {
                            igst = taxAmount;
                        }

                        totalCGST += cgst;
                        totalSGST += sgst;
                        totalIGST += igst;

                        invoice.InvoiceItems.Add(new InvoiceItem
                        {
                            ProductId = product.Id,
                            ProductName = product.ProductName,
                            HSNCode = product.HSNCode,
                            Quantity = item.Quantity,
                            Price = product.Price,
                            Discount = lineDiscount,
                            GSTRate = product.GSTRate,
                            TaxableAmount = lineTaxable,
                            CGST = cgst,
                            SGST = sgst,
                            IGST = igst,
                            TotalAmount = lineTaxable + taxAmount
                        });
                    }

                    invoice.CGST = totalCGST;
                    invoice.SGST = totalSGST;
                    invoice.IGST = totalIGST;
                    invoice.GrandTotal = taxableAmount + totalCGST + totalSGST + totalIGST;

                    await _context.SaveChangesAsync();

                    TempData["Success"] = "Invoice updated successfully.";

                    return RedirectToAction("Index");
                }
            }

            await LoadDropdowns(model);

            return View(model);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var invoice = await _context.Invoices
                .Include(i => i.InvoiceItems)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (invoice == null)
            {
                return NotFound();
            }
            if (await _context.InvoicePayments.AnyAsync(p => p.InvoiceId == id))
            {
                TempData["Error"] = "Invoice cannot be deleted because payments have been recorded.";
                return RedirectToAction("Index");
            }

            _context.Invoices.Remove(invoice);

            await _context.SaveChangesAsync();

            TempData["Success"] = "Invoice deleted successfully.";

            return RedirectToAction("Index");
        }
        [HttpGet]
        public async Task<IActionResult> AddPayment(int id)
        {
            var invoice = await _context.Invoices
                .Include(i => i.Payments)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (invoice == null)
            {
                return NotFound();
            }

            if (invoice.Status == "Draft")
            {
                return RedirectToAction("Details", new { id });
            }

            decimal totalPaid = invoice.Payments.Sum(p => p.Amount);
            decimal remainingAmount = invoice.GrandTotal - totalPaid;

            if (remainingAmount <= 0)
            {
                return RedirectToAction("Details", new { id });
            }

            var model = new InvoicePaymentViewModel
            {
                InvoiceId = invoice.Id,
                PaymentDate = DateTime.Today,
                Amount = remainingAmount
            };

            return View(model);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddPayment(InvoicePaymentViewModel model)
        {
            var invoice = await _context.Invoices
                .Include(i => i.Payments)
                .FirstOrDefaultAsync(i => i.Id == model.InvoiceId);

            if (invoice == null)
            {
                return NotFound();
            }

            if (invoice.Status == "Draft" || invoice.Status == "Paid")
            {
                return RedirectToAction("Details", new { id = invoice.Id });
            }

            decimal paidAmount = invoice.Payments.Sum(p => p.Amount);
            decimal remainingAmount = invoice.GrandTotal - paidAmount;

            if (model.Amount <= 0)
            {
                ModelState.AddModelError("Amount", "Payment amount must be greater than zero.");
            }
            else if (model.Amount > remainingAmount)
            {
                ModelState.AddModelError("Amount", "Payment cannot exceed the remaining amount.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var payment = new InvoicePayment
            {
                InvoiceId = invoice.Id,
                Amount = model.Amount,
                PaymentDate = model.PaymentDate,
                PaymentMethod = model.PaymentMethod,
                TransactionReference = model.TransactionReference,
                Notes = model.Notes
            };

            _context.InvoicePayments.Add(payment);

            paidAmount += model.Amount;

            if (paidAmount >= invoice.GrandTotal)
            {
                invoice.Status = "Paid";
            }
            else
            {
                invoice.Status = "Partially Paid";
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Payment recorded successfully.";

            return RedirectToAction("Details", new { id = invoice.Id });
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var invoice = await _context.Invoices
                .Include(i => i.Company)
                .Include(i => i.Customer)
                .Include(i => i.InvoiceItems)
                .Include(i => i.Payments)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (invoice == null)
            {
                return NotFound();
            }

            return View(invoice);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAsIssued(int id)
        {
            var invoice = await _context.Invoices.FindAsync(id);

            if (invoice == null)
            {
                return NotFound();
            }

            if (invoice.Status != "Draft")
            {
                return RedirectToAction("Details", new { id });
            }

            invoice.Status = "Unpaid";

            await _context.SaveChangesAsync();

            TempData["Success"] = "Invoice issued successfully.";

            return RedirectToAction("Details", new { id });
        }
        [HttpGet]
        public async Task<IActionResult> DownloadPdf(int id)
        {
            var invoice = await _context.Invoices
                .Include(i => i.Company)
                .Include(i => i.Customer)
                .Include(i => i.InvoiceItems)
                .Include(i => i.Payments)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (invoice == null)
            {
                return NotFound();
            }

            byte[] pdf = _pdfService.GeneratePdf(invoice);

            return File(
                pdf,
                "application/pdf",
                $"{invoice.InvoiceNumber}.pdf");
        }
        [HttpGet]
        public async Task<IActionResult> PrintPdf(int id)
        {
            var invoice = await _context.Invoices
                .Include(i => i.Company)
                .Include(i => i.Customer)
                .Include(i => i.InvoiceItems)
                .Include(i => i.Payments)
                .FirstOrDefaultAsync(i => i.Id == id);

            if (invoice == null)
            {
                return NotFound();
            }

            byte[] pdf = _pdfService.GeneratePdf(invoice);

            return File(pdf, "application/pdf");
        }
    }
}