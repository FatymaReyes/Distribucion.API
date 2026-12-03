using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Distribucion.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UniqueStorePerRouteVersion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_ParadasRuta_VersionRutaId_TiendaId",
                table: "ParadasRuta",
                columns: new[] { "VersionRutaId", "TiendaId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ParadasRuta_VersionRutaId_TiendaId",
                table: "ParadasRuta");
        }
    }
}
