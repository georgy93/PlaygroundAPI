using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Playground.Persistence.EntityFramework.Migrations.AppDbContextMigrations;

/// <inheritdoc />
public partial class _20261211121611_AddOrderBuyerEmail : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "BuyerEmail",
            schema: "playground",
            table: "Orders",
            type: "nvarchar(255)",
            maxLength: 255,
            nullable: false,
            defaultValue: "");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "BuyerEmail",
            schema: "playground",
            table: "Orders");
    }
}
