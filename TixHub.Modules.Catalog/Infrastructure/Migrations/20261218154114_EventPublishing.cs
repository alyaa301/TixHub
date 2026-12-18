using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TixHub.Modules.Catalog.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class EventPublishing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "SalesOpenAtUtc",
                schema: "catalog",
                table: "Events",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SalesOpenAtUtc",
                schema: "catalog",
                table: "Events");
        }
    }
}
