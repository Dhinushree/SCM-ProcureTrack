using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DotNetAssignmentApp.Migrations;

/// <inheritdoc />
public partial class _20261216141804_AddCurrencyToPurchaseOrder : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Currency",
            table: "PurchaseOrders",
            type: "nvarchar(3)",
            maxLength: 3,
            nullable: false,
            defaultValue: "");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Currency",
            table: "PurchaseOrders");
    }
}
