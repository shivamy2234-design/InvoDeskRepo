using InvoDesk.Data;
using InvoDesk.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InvoDesk.Controllers
{
    [Authorize]
    public class CompanyController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CompanyController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var company = await _context.Companies.FirstOrDefaultAsync();

            return View(company);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(Company company)
        {
            if (!ModelState.IsValid)
            {
                return View("Index", company);
            }

            var existingCompany = await _context.Companies.FirstOrDefaultAsync();

            if (existingCompany == null)
            {
                _context.Companies.Add(company);
            }
            else
            {
                existingCompany.CompanyName = company.CompanyName;
                existingCompany.GSTIN = company.GSTIN;
                existingCompany.Address = company.Address;
                existingCompany.City = company.City;
                existingCompany.State = company.State;
                existingCompany.Pincode = company.Pincode;
                existingCompany.Phone = company.Phone;
                existingCompany.Email = company.Email;
                existingCompany.BankName = company.BankName;
                existingCompany.AccountNumber = company.AccountNumber;
                existingCompany.IFSC = company.IFSC;
                existingCompany.UPI = company.UPI;
                existingCompany.TermsAndConditions = company.TermsAndConditions;
                existingCompany.AuthorizedSignatoryName = company.AuthorizedSignatoryName;
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Company details saved successfully.";

            return RedirectToAction("Index", "Home");
        }
    }
}
