using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Distribucion.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUbicacionesGps : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "UbicacionesGps",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AsignacionId = table.Column<int>(type: "int", nullable: false),
                    IdentificadorPuntoDispositivo = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Latitud = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: false),
                    Longitud = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: false),
                    PrecisionMetros = table.Column<decimal>(type: "decimal(8,2)", precision: 8, scale: 2, nullable: false),
                    VelocidadMetrosPorSegundo = table.Column<decimal>(type: "decimal(8,3)", precision: 8, scale: 3, nullable: true),
                    FechaCapturaUtc = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: false),
                    FechaRecepcionUtc = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UbicacionesGps", x => x.Id);
                    table.CheckConstraint("CK_UbicacionesGps_Latitud", "[Latitud] >= -90 AND [Latitud] <= 90");
                    table.CheckConstraint("CK_UbicacionesGps_Longitud", "[Longitud] >= -180 AND [Longitud] <= 180");
                    table.CheckConstraint("CK_UbicacionesGps_PrecisionMetros", "[PrecisionMetros] >= 0");
                    table.CheckConstraint("CK_UbicacionesGps_VelocidadMetrosPorSegundo", "[VelocidadMetrosPorSegundo] IS NULL OR [VelocidadMetrosPorSegundo] >= 0");
                    table.ForeignKey(
                        name: "FK_UbicacionesGps_Asignaciones_AsignacionId",
                        column: x => x.AsignacionId,
                        principalTable: "Asignaciones",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_UbicacionesGps_AsignacionId_FechaCapturaUtc",
                table: "UbicacionesGps",
                columns: new[] { "AsignacionId", "FechaCapturaUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_UbicacionesGps_AsignacionId_IdentificadorPuntoDispositivo",
                table: "UbicacionesGps",
                columns: new[] { "AsignacionId", "IdentificadorPuntoDispositivo" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UbicacionesGps");
        }
    }
}
