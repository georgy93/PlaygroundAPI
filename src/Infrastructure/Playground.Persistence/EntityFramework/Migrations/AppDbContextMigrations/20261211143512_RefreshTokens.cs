using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Playground.Persistence.EntityFramework.Migrations.AppDbContextMigrations;

/// <inheritdoc />
public partial class _20261211143512_RefreshTokens : Migration
{
    // Recreated instead of altered: SQL Server cannot add IDENTITY to an existing column, and no refresh token was ever stored.
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "RefreshTokens");

        migrationBuilder.CreateTable(
            name: "RefreshTokens",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                TokenHash = table.Column<string>(type: "char(64)", unicode: false, fixedLength: true, maxLength: 64, nullable: false),
                JwtId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                CreationDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                ExpiryDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                Used = table.Column<bool>(type: "bit", nullable: false),
                Invalidated = table.Column<bool>(type: "bit", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RefreshTokens", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_RefreshTokens_JwtId",
            table: "RefreshTokens",
            column: "JwtId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_RefreshTokens_TokenHash",
            table: "RefreshTokens",
            column: "TokenHash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_RefreshTokens_UserId",
            table: "RefreshTokens",
            column: "UserId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "RefreshTokens");

        migrationBuilder.CreateTable(
            name: "RefreshTokens",
            columns: table => new
            {
                Token = table.Column<string>(type: "nvarchar(450)", nullable: false),
                Id = table.Column<int>(type: "int", nullable: false),
                JwtId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                CreationDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                ExpiryDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                Used = table.Column<bool>(type: "bit", nullable: false),
                Invalidated = table.Column<bool>(type: "bit", nullable: false),
                UserId = table.Column<string>(type: "nvarchar(max)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RefreshTokens", x => x.Token);
            });
    }
}
