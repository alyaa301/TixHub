using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TixHub.Modules.Catalog.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EarlyBirdPrice : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "EarlyBirdEndsAtUtc",
                schema: "catalog",
                table: "TicketCategories",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "EarlyBirdPrice",
                schema: "catalog",
                table: "TicketCategories",
                type: "decimal(18,2)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EarlyBirdEndsAtUtc",
                schema: "catalog",
                table: "TicketCategories");

            migrationBuilder.DropColumn(
                name: "EarlyBirdPrice",
                schema: "catalog",
                table: "TicketCategories");
        }
    }
}
