
using InvoDesk.Models;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Globalization;

namespace InvoDesk.Services
{
    public class InvoicePdfService
    {
        public byte[] GeneratePdf(Invoice invoice)
        {
            QuestPDF.Settings.License = LicenseType.Community;

            var company = invoice.Company;
            var customer = invoice.Customer;

            decimal totalPaid = invoice.Payments.Sum(p => p.Amount);
            decimal balanceDue = invoice.GrandTotal - totalPaid;

            var culture = CultureInfo.GetCultureInfo("en-IN");

            var document = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(30);
                    page.DefaultTextStyle(x => x.FontSize(9).FontColor(Colors.Grey.Darken3));


                    page.Content().PaddingTop(12).Column(column =>
                    {
                        column.Spacing(8);
                        column.Item().AlignCenter()
                         .Text("TAX INVOICE")
                         .FontSize(22)
                             .Bold()
                         .FontColor(Colors.Blue.Darken3);

                        column.Item().LineHorizontal(2)
                            .LineColor(Colors.Blue.Darken3);

                        column.Item().Row(row =>
                        {
                            row.RelativeItem().Column(left =>
                            {
                                left.Item().Text(company?.CompanyName)
                                    .FontSize(15)
                                    .Bold()
                                    .FontColor(Colors.Blue.Darken3);

                                left.Item().Text(company?.Address);
                                left.Item().Text($"{company?.City}, {company?.State} - {company?.Pincode}");
                                left.Item().Text($"Phone: {company?.Phone}");
                                left.Item().Text($"Email: {company?.Email}");
                                left.Item().Text($"GSTIN: {company?.GSTIN}");
                                left.Item().Text($"State Code: {GetStateCode(company?.GSTIN)}");
                            });

                            row.RelativeItem().AlignRight().Column(right =>
                            {
                                right.Item().Text($"Invoice No: {invoice.InvoiceNumber}").Bold();
                                right.Item().Text($"Invoice Date: {invoice.InvoiceDate:dd MMM yyyy}");
                                right.Item().Text($"Due Date: {invoice.DueDate?.ToString("dd MMM yyyy") ?? "-"}");
                                right.Item().Text($"Status: {invoice.Status}").Bold();
                            });
                        });

                        column.Item().LineHorizontal(1)
                            .LineColor(Colors.Grey.Lighten1);

                        column.Item().Row(row =>
                        {
                            row.RelativeItem().Background(Colors.Grey.Lighten4).Padding(10).Column(left =>
                            {
                                left.Item().Text("BILL TO")
                                    .FontSize(11)
                                    .Bold()
                                    .FontColor(Colors.Blue.Darken3);

                                left.Item().Text(customer?.CustomerName).Bold();
                                left.Item().Text(customer?.Address);
                                left.Item().Text($"{customer?.City}, {customer?.State} - {customer?.Pincode}");
                                left.Item().Text($"Phone: {customer?.Phone}");
                                left.Item().Text($"GSTIN: {customer?.GSTIN}");
                                left.Item().Text($"State Code: {GetStateCode(customer?.GSTIN)}");
                            });

                            row.ConstantItem(10);

                            row.RelativeItem().Background(Colors.Grey.Lighten4).Padding(10).Column(right =>
                            {
                                right.Item().Text("PLACE OF SUPPLY")
                                    .FontSize(11)
                                    .Bold()
                                    .FontColor(Colors.Blue.Darken3);

                                right.Item().Text(customer?.State);
                                right.Item().Text($"State Code: {GetStateCode(customer?.GSTIN)}");
                            });
                        });

                        column.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.ConstantColumn(25);
                                columns.RelativeColumn(3);
                                columns.RelativeColumn(1.1f);
                                columns.RelativeColumn(0.8f);
                                columns.RelativeColumn(1.1f);
                                columns.RelativeColumn(0.8f);
                                columns.RelativeColumn(1.3f);
                            });

                            table.Header(header =>
                            {
                                header.Cell().Element(HeaderCell).Text("#").FontColor(Colors.White).Bold();
                                header.Cell().Element(HeaderCell).Text("Product").FontColor(Colors.White).Bold();
                                header.Cell().Element(HeaderCell).Text("HSN").FontColor(Colors.White).Bold();
                                header.Cell().Element(HeaderCell).AlignRight().Text("Qty").FontColor(Colors.White).Bold();
                                header.Cell().Element(HeaderCell).AlignRight().Text("Rate").FontColor(Colors.White).Bold();
                                header.Cell().Element(HeaderCell).AlignRight().Text("GST").FontColor(Colors.White).Bold();
                                header.Cell().Element(HeaderCell).AlignRight().Text("Amount").FontColor(Colors.White).Bold();
                            });

                            int count = 1;

                            foreach (var item in invoice.InvoiceItems)
                            {
                                table.Cell().Element(BodyCell).Text(count.ToString());
                                table.Cell().Element(BodyCell).Text(item.ProductName);
                                table.Cell().Element(BodyCell).Text(item.HSNCode ?? "-");
                                table.Cell().Element(BodyCell).AlignRight().Text(item.Quantity.ToString("0.##"));
                                table.Cell().Element(BodyCell).AlignRight().Text(item.Price.ToString("N2", culture));
                                table.Cell().Element(BodyCell).AlignRight().Text($"{item.GSTRate:0.##}%");
                                table.Cell().Element(BodyCell).AlignRight().Text(item.TotalAmount.ToString("N2", culture));

                                count++;
                            }
                        });

                        column.Item().Row(row =>
                        {
                            row.RelativeItem(1);

                            row.RelativeItem(1).Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.RelativeColumn(2);
                                    columns.RelativeColumn(1.5f);
                                });

                                AddTotalRow(table, "Subtotal", invoice.SubTotal, culture);
                                AddTotalRow(table, "Discount", invoice.Discount, culture);
                                AddTotalRow(table, "Taxable Amount", invoice.TaxableAmount, culture);

                                if (invoice.IGST > 0)
                                {
                                    AddTotalRow(table, "IGST", invoice.IGST, culture);
                                }
                                else
                                {
                                    AddTotalRow(table, "CGST", invoice.CGST, culture);
                                    AddTotalRow(table, "SGST", invoice.SGST, culture);
                                }

                                table.Cell().Element(GrandTotalCell).Text("Grand Total").Bold().FontColor(Colors.White);
                                table.Cell().Element(GrandTotalCell).AlignRight()
                                    .Text($"Rs. {invoice.GrandTotal.ToString("N2", culture)}")
                                    .Bold()
                                    .FontColor(Colors.White);
                            });
                        });

                        column.Item().Background(Colors.Grey.Lighten4)
                            .BorderLeft(3)
                            .BorderColor(Colors.Blue.Darken3)
                            .Padding(9)
                            .Text($"Amount Chargeable in Words: {AmountInWords(invoice.GrandTotal)}")
                            .Bold()
                            .FontColor(Colors.Blue.Darken3);

                        column.Item().Row(row =>
                        {
                            row.RelativeItem().Column(left =>
                            {
                                left.Item().Text("PAYMENT SUMMARY")
                                    .FontSize(11)
                                    .Bold()
                                    .FontColor(Colors.Blue.Darken3);

                                left.Item().Table(table =>
                                {
                                    table.ColumnsDefinition(columns =>
                                    {
                                        columns.RelativeColumn(2);
                                        columns.RelativeColumn(1.5f);
                                    });

                                    AddPaymentRow(table, "Invoice Amount", invoice.GrandTotal, culture);
                                    AddPaymentRow(table, "Total Paid", totalPaid, culture);
                                    AddPaymentRow(table, "Balance Due", balanceDue, culture);

                                    table.Cell().Element(TotalCell).Text("Payment Status").Bold();
                                    table.Cell().Element(TotalCell).AlignRight()
                                        .Text(invoice.Status).Bold();
                                });
                            });

                            row.ConstantItem(12);

                            row.RelativeItem().Column(right =>
                            {
                                right.Item().Text("BANK DETAILS")
                                    .FontSize(11)
                                    .Bold()
                                    .FontColor(Colors.Blue.Darken3);

                                right.Item().Background(Colors.Grey.Lighten4).Padding(10).Column(bank =>
                                {
                                    bank.Item().Text($"Bank Name: {company?.BankName}");
                                    bank.Item().Text($"Account Number: {company?.AccountNumber}");
                                    bank.Item().Text($"IFSC: {company?.IFSC}");
                                    bank.Item().Text($"UPI ID: {company?.UPI}");
                                });
                            });
                        });

                        column.Item().PaddingTop(5).ShowEntire().Row(row =>
                        {
                            row.RelativeItem().Column(left =>
                            {
                                if (!string.IsNullOrWhiteSpace(company?.TermsAndConditions))
                                {
                                    left.Item().Text("TERMS & CONDITIONS")
                                        .FontSize(10)
                                        .Bold()
                                        .FontColor(Colors.Blue.Darken3);

                                    left.Item().Text(company.TermsAndConditions);
                                }
                            });

                            row.RelativeItem().AlignRight().Column(right =>
                            {
                                right.Item().Text("For " + (company?.CompanyName ?? ""))
                                    .Bold();

                                right.Item().PaddingTop(25)
                                    .Text("________________________");

                                right.Item().Text(company?.AuthorizedSignatoryName)
                                    .Bold();

                                right.Item().Text("Authorized Signatory");
                            });
                        });
                    });

                    page.Footer().AlignCenter().Text(text =>
                    {
                        text.Span("Page ");
                        text.CurrentPageNumber();
                        text.Span(" of ");
                        text.TotalPages();
                    });
                });
            });

            return document.GeneratePdf();
        }

        private static IContainer HeaderCell(IContainer container)
        {
            return container
                .Background(Colors.Blue.Darken3)
                .Border(1)
                .BorderColor(Colors.Blue.Darken3)
                .Padding(5);
        }

        private static IContainer BodyCell(IContainer container)
        {
            return container
                .Border(1)
                .BorderColor(Colors.Grey.Lighten2)
                .Padding(5);
        }

        private static IContainer TotalCell(IContainer container)
        {
            return container
                .Border(1)
                .BorderColor(Colors.Grey.Lighten2)
                .Padding(5);
        }

        private static IContainer GrandTotalCell(IContainer container)
        {
            return container
                .Background(Colors.Blue.Darken3)
                .Border(1)
                .BorderColor(Colors.Blue.Darken3)
                .Padding(6);
        }

        private static void AddTotalRow(
            TableDescriptor table,
            string label,
            decimal amount,
            CultureInfo culture)
        {
            table.Cell().Element(TotalCell).Text(label);
            table.Cell().Element(TotalCell).AlignRight()
                .Text($"Rs. {amount.ToString("N2", culture)}");
        }

        private static void AddPaymentRow(
            TableDescriptor table,
            string label,
            decimal amount,
            CultureInfo culture)
        {
            table.Cell().Element(TotalCell).Text(label);
            table.Cell().Element(TotalCell).AlignRight()
                .Text($"Rs. {amount.ToString("N2", culture)}");
        }

        private static string GetStateCode(string? gstin)
        {
            if (!string.IsNullOrWhiteSpace(gstin) && gstin.Length >= 2)
            {
                return gstin.Substring(0, 2);
            }

            return "-";
        }

        private static string AmountInWords(decimal amount)
        {
            amount = Math.Round(amount, 2);

            long rupees = (long)amount;
            int paise = (int)Math.Round((amount - rupees) * 100);

            string result = NumberToWords(rupees) + " Rupees";

            if (paise > 0)
            {
                result += " and " + NumberToWords(paise) + " Paise";
            }

            return result + " Only";
        }

        private static string NumberToWords(long number)
        {
            string[] ones =
            {
                "Zero", "One", "Two", "Three", "Four",
                "Five", "Six", "Seven", "Eight", "Nine",
                "Ten", "Eleven", "Twelve", "Thirteen",
                "Fourteen", "Fifteen", "Sixteen",
                "Seventeen", "Eighteen", "Nineteen"
            };

            string[] tens =
            {
                "", "", "Twenty", "Thirty", "Forty",
                "Fifty", "Sixty", "Seventy", "Eighty", "Ninety"
            };

            if (number < 20)
                return ones[number];

            if (number < 100)
                return tens[number / 10] +
                    (number % 10 > 0 ? " " + ones[number % 10] : "");

            if (number < 1000)
                return ones[number / 100] + " Hundred" +
                    (number % 100 > 0 ? " " + NumberToWords(number % 100) : "");

            if (number < 100000)
                return NumberToWords(number / 1000) + " Thousand" +
                    (number % 1000 > 0 ? " " + NumberToWords(number % 1000) : "");

            if (number < 10000000)
                return NumberToWords(number / 100000) + " Lakh" +
                    (number % 100000 > 0 ? " " + NumberToWords(number % 100000) : "");

            return NumberToWords(number / 10000000) + " Crore" +
                (number % 10000000 > 0 ? " " + NumberToWords(number % 10000000) : "");
        }
    }
}
