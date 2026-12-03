using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Distribucion.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRefreshTokens : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RefreshTokens",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    TokenHash = table.Column<string>(type: "char(64)", unicode: false, fixedLength: true, maxLength: 64, nullable: false),
                    FamilyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FechaCreacionUtc = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: false),
                    FechaExpiracionUtc = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: false),
                    FechaUsoUtc = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: true),
                    FechaRevocacionUtc = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: true),
                    ReplacedByTokenId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RefreshTokens", x => x.Id);
                    table.CheckConstraint("CK_RefreshTokens_Expiration", "[FechaExpiracionUtc] > [FechaCreacionUtc]");
                    table.CheckConstraint("CK_RefreshTokens_NotSelfReplaced", "[ReplacedByTokenId] IS NULL OR [ReplacedByTokenId] <> [Id]");
                    table.CheckConstraint(
                        "CK_RefreshTokens_RevokedDate",
                        "[FechaRevocacionUtc] IS NULL OR ([FechaRevocacionUtc] >= [FechaCreacionUtc] AND ([FechaUsoUtc] IS NULL OR [FechaRevocacionUtc] >= [FechaUsoUtc]))");
                    table.CheckConstraint("CK_RefreshTokens_TokenHash", "LEN([TokenHash]) = 64 AND [TokenHash] NOT LIKE '%[^0-9a-f]%'");
                    table.CheckConstraint("CK_RefreshTokens_UsedAndReplacement", "([FechaUsoUtc] IS NULL AND [ReplacedByTokenId] IS NULL) OR ([FechaUsoUtc] IS NOT NULL AND [ReplacedByTokenId] IS NOT NULL)");
                    table.CheckConstraint("CK_RefreshTokens_UsedDate", "[FechaUsoUtc] IS NULL OR ([FechaUsoUtc] >= [FechaCreacionUtc] AND [FechaUsoUtc] < [FechaExpiracionUtc])");
                    table.ForeignKey(
                        name: "FK_RefreshTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RefreshTokens_RefreshTokens_ReplacedByTokenId",
                        column: x => x.ReplacedByTokenId,
                        principalTable: "RefreshTokens",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_FamilyId",
                table: "RefreshTokens",
                column: "FamilyId");

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_ReplacedByTokenId",
                table: "RefreshTokens",
                column: "ReplacedByTokenId",
                unique: true,
                filter: "[ReplacedByTokenId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_TokenHash",
                table: "RefreshTokens",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RefreshTokens_UserId_FamilyId",
                table: "RefreshTokens",
                columns: new[] { "UserId", "FamilyId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RefreshTokens");
        }
    }
}
