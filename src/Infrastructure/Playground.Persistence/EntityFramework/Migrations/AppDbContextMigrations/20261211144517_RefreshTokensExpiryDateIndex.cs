using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Playground.Persistence.EntityFramework.Migrations.AppDbContextMigrations;

/// <inheritdoc />
public partial class _20261211144517_RefreshTokensExpiryDateIndex : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "IX_RefreshTokens_ExpiryDate",
            table: "RefreshTokens",
            column: "ExpiryDate");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_RefreshTokens_ExpiryDate",
            table: "RefreshTokens");
    }
}
