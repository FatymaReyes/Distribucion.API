using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Distribucion.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAssignmentAvailabilityAndRowVersion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Asignaciones_ConductorId",
                table: "Asignaciones");

            migrationBuilder.DropIndex(
                name: "IX_Asignaciones_VehiculoId",
                table: "Asignaciones");

            migrationBuilder.AddColumn<byte[]>(
                name: "RowVersion",
                table: "Asignaciones",
                type: "rowversion",
                rowVersion: true,
                nullable: false,
                defaultValue: new byte[0]);

            migrationBuilder.CreateIndex(
                name: "IX_Asignaciones_ConductorId",
                table: "Asignaciones",
                column: "ConductorId",
                unique: true,
                filter: "[Estado] IN (0, 1)");

            migrationBuilder.CreateIndex(
                name: "IX_Asignaciones_VehiculoId",
                table: "Asignaciones",
                column: "VehiculoId",
                unique: true,
                filter: "[Estado] IN (0, 1)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Asignaciones_ConductorId",
                table: "Asignaciones");

            migrationBuilder.DropIndex(
                name: "IX_Asignaciones_VehiculoId",
                table: "Asignaciones");

            migrationBuilder.DropColumn(
                name: "RowVersion",
                table: "Asignaciones");

            migrationBuilder.CreateIndex(
                name: "IX_Asignaciones_ConductorId",
                table: "Asignaciones",
                column: "ConductorId");

            migrationBuilder.CreateIndex(
                name: "IX_Asignaciones_VehiculoId",
                table: "Asignaciones",
                column: "VehiculoId");
        }
    }
}
