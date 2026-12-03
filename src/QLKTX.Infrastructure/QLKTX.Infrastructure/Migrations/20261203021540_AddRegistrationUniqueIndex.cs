using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QLKTX.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddRegistrationUniqueIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Registrations_StudentId",
                table: "Registrations");

            migrationBuilder.CreateIndex(
                name: "IX_Registrations_StudentId_RegistrationPeriodId",
                table: "Registrations",
                columns: new[] { "StudentId", "RegistrationPeriodId" },
                unique: true,
                filter: "\"IsDeleted\" = false");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Registrations_StudentId_RegistrationPeriodId",
                table: "Registrations");

            migrationBuilder.CreateIndex(
                name: "IX_Registrations_StudentId",
                table: "Registrations",
                column: "StudentId");
        }
    }
}
