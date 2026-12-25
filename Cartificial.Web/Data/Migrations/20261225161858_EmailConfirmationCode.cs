using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Cartificial.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class EmailConfirmationCode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "EmailCodeAttempts",
                table: "AspNetUsers",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "EmailCodeHash",
                table: "AspNetUsers",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "EmailCodeSentAtUtc",
                table: "AspNetUsers",
                type: "datetime2",
                nullable: true);

            // Accounts created before this feature never received a code, so accept them.
            migrationBuilder.Sql("UPDATE AspNetUsers SET EmailConfirmed = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EmailCodeAttempts",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "EmailCodeHash",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "EmailCodeSentAtUtc",
                table: "AspNetUsers");
        }
    }
}
