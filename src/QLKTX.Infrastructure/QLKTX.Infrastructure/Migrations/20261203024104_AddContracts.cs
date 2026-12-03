using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QLKTX.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddContracts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Contracts_Registrations_RegistrationId",
                table: "Contracts");

            migrationBuilder.DropForeignKey(
                name: "FK_Contracts_Users_ApproverId",
                table: "Contracts");

            migrationBuilder.DropIndex(
                name: "IX_Contracts_ApproverId",
                table: "Contracts");

            migrationBuilder.DropColumn(
                name: "ApproverId",
                table: "Contracts");

            migrationBuilder.CreateIndex(
                name: "IX_Invoices_InvoiceCode",
                table: "Invoices",
                column: "InvoiceCode",
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_Contracts_ApprovedBy",
                table: "Contracts",
                column: "ApprovedBy");

            migrationBuilder.CreateIndex(
                name: "IX_Contracts_ContractCode",
                table: "Contracts",
                column: "ContractCode",
                unique: true,
                filter: "\"IsDeleted\" = false");

            migrationBuilder.AddForeignKey(
                name: "FK_Contracts_Registrations_RegistrationId",
                table: "Contracts",
                column: "RegistrationId",
                principalTable: "Registrations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Contracts_Users_ApprovedBy",
                table: "Contracts",
                column: "ApprovedBy",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Contracts_Registrations_RegistrationId",
                table: "Contracts");

            migrationBuilder.DropForeignKey(
                name: "FK_Contracts_Users_ApprovedBy",
                table: "Contracts");

            migrationBuilder.DropIndex(
                name: "IX_Invoices_InvoiceCode",
                table: "Invoices");

            migrationBuilder.DropIndex(
                name: "IX_Contracts_ApprovedBy",
                table: "Contracts");

            migrationBuilder.DropIndex(
                name: "IX_Contracts_ContractCode",
                table: "Contracts");

            migrationBuilder.AddColumn<int>(
                name: "ApproverId",
                table: "Contracts",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Contracts_ApproverId",
                table: "Contracts",
                column: "ApproverId");

            migrationBuilder.AddForeignKey(
                name: "FK_Contracts_Registrations_RegistrationId",
                table: "Contracts",
                column: "RegistrationId",
                principalTable: "Registrations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Contracts_Users_ApproverId",
                table: "Contracts",
                column: "ApproverId",
                principalTable: "Users",
                principalColumn: "Id");
        }
    }
}
