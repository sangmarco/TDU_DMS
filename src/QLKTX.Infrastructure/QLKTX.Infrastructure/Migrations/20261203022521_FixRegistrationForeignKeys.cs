using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace QLKTX.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class FixRegistrationForeignKeys : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Registrations_Areas_PreferredArea2Id",
                table: "Registrations");

            migrationBuilder.DropForeignKey(
                name: "FK_Registrations_Users_ReviewerId",
                table: "Registrations");

            migrationBuilder.DropIndex(
                name: "IX_Registrations_PreferredArea2Id",
                table: "Registrations");

            migrationBuilder.DropIndex(
                name: "IX_Registrations_ReviewerId",
                table: "Registrations");

            migrationBuilder.DropColumn(
                name: "PreferredArea2Id",
                table: "Registrations");

            migrationBuilder.DropColumn(
                name: "ReviewerId",
                table: "Registrations");

            migrationBuilder.CreateIndex(
                name: "IX_Registrations_PreferredAreaId2",
                table: "Registrations",
                column: "PreferredAreaId2");

            migrationBuilder.CreateIndex(
                name: "IX_Registrations_ReviewedBy",
                table: "Registrations",
                column: "ReviewedBy");

            migrationBuilder.AddForeignKey(
                name: "FK_Registrations_Areas_PreferredAreaId2",
                table: "Registrations",
                column: "PreferredAreaId2",
                principalTable: "Areas",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Registrations_Users_ReviewedBy",
                table: "Registrations",
                column: "ReviewedBy",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Registrations_Areas_PreferredAreaId2",
                table: "Registrations");

            migrationBuilder.DropForeignKey(
                name: "FK_Registrations_Users_ReviewedBy",
                table: "Registrations");

            migrationBuilder.DropIndex(
                name: "IX_Registrations_PreferredAreaId2",
                table: "Registrations");

            migrationBuilder.DropIndex(
                name: "IX_Registrations_ReviewedBy",
                table: "Registrations");

            migrationBuilder.AddColumn<int>(
                name: "PreferredArea2Id",
                table: "Registrations",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReviewerId",
                table: "Registrations",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Registrations_PreferredArea2Id",
                table: "Registrations",
                column: "PreferredArea2Id");

            migrationBuilder.CreateIndex(
                name: "IX_Registrations_ReviewerId",
                table: "Registrations",
                column: "ReviewerId");

            migrationBuilder.AddForeignKey(
                name: "FK_Registrations_Areas_PreferredArea2Id",
                table: "Registrations",
                column: "PreferredArea2Id",
                principalTable: "Areas",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Registrations_Users_ReviewerId",
                table: "Registrations",
                column: "ReviewerId",
                principalTable: "Users",
                principalColumn: "Id");
        }
    }
}
