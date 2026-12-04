using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace InvoDesk.Migrations
{
    /// <inheritdoc />
    public partial class AddCompanyInvoiceSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AuthorizedSignatoryName",
                table: "Companies",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TermsAndConditions",
                table: "Companies",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AuthorizedSignatoryName",
                table: "Companies");

            migrationBuilder.DropColumn(
                name: "TermsAndConditions",
                table: "Companies");
        }
    }
}
