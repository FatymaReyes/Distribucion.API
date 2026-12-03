using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Distribucion.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Conductores",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Apellidos = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Telefono = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Correo = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Conductores", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Rutas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    FechaCreacion = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: false),
                    Estado = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Rutas", x => x.Id);
                    table.CheckConstraint("CK_Rutas_Estado", "[Estado] IN (0, 1)");
                });

            migrationBuilder.CreateTable(
                name: "Tiendas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nombre = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Direccion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Latitud = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: false),
                    Longitud = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: false),
                    Activa = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tiendas", x => x.Id);
                    table.CheckConstraint("CK_Tiendas_Latitud", "[Latitud] >= -90 AND [Latitud] <= 90");
                    table.CheckConstraint("CK_Tiendas_Longitud", "[Longitud] >= -180 AND [Longitud] <= 180");
                });

            migrationBuilder.CreateTable(
                name: "Vehiculos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Marca = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Modelo = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Placas = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CapacidadCarga = table.Column<decimal>(type: "decimal(12,3)", precision: 12, scale: 3, nullable: false),
                    Activo = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Vehiculos", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "VersionesRuta",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RutaId = table.Column<int>(type: "int", nullable: false),
                    NumeroVersion = table.Column<int>(type: "int", nullable: false),
                    FechaCreacionUtc = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VersionesRuta", x => x.Id);
                    table.CheckConstraint("CK_VersionesRuta_NumeroVersion", "[NumeroVersion] > 0");
                    table.ForeignKey(
                        name: "FK_VersionesRuta_Rutas_RutaId",
                        column: x => x.RutaId,
                        principalTable: "Rutas",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Asignaciones",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ConductorId = table.Column<int>(type: "int", nullable: false),
                    VehiculoId = table.Column<int>(type: "int", nullable: false),
                    VersionRutaId = table.Column<int>(type: "int", nullable: false),
                    FechaAsignacion = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: false),
                    Estado = table.Column<int>(type: "int", nullable: false),
                    FechaHoraInicioUtc = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: true),
                    FechaHoraFinUtc = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Asignaciones", x => x.Id);
                    table.UniqueConstraint("AK_Asignaciones_Id_VersionRutaId", x => new { x.Id, x.VersionRutaId });
                    table.CheckConstraint("CK_Asignaciones_Estado", "[Estado] IN (0, 1, 2, 3)");
                    table.ForeignKey(
                        name: "FK_Asignaciones_Conductores_ConductorId",
                        column: x => x.ConductorId,
                        principalTable: "Conductores",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Asignaciones_Vehiculos_VehiculoId",
                        column: x => x.VehiculoId,
                        principalTable: "Vehiculos",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_Asignaciones_VersionesRuta_VersionRutaId",
                        column: x => x.VersionRutaId,
                        principalTable: "VersionesRuta",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "ParadasRuta",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    VersionRutaId = table.Column<int>(type: "int", nullable: false),
                    TiendaId = table.Column<int>(type: "int", nullable: false),
                    Orden = table.Column<int>(type: "int", nullable: false),
                    NombreTiendaSnapshot = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    DireccionTiendaSnapshot = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    LatitudTiendaSnapshot = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: false),
                    LongitudTiendaSnapshot = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ParadasRuta", x => x.Id);
                    table.UniqueConstraint("AK_ParadasRuta_Id_VersionRutaId", x => new { x.Id, x.VersionRutaId });
                    table.CheckConstraint("CK_ParadasRuta_Latitud", "[LatitudTiendaSnapshot] >= -90 AND [LatitudTiendaSnapshot] <= 90");
                    table.CheckConstraint("CK_ParadasRuta_Longitud", "[LongitudTiendaSnapshot] >= -180 AND [LongitudTiendaSnapshot] <= 180");
                    table.CheckConstraint("CK_ParadasRuta_Orden", "[Orden] > 0");
                    table.ForeignKey(
                        name: "FK_ParadasRuta_Tiendas_TiendaId",
                        column: x => x.TiendaId,
                        principalTable: "Tiendas",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ParadasRuta_VersionesRuta_VersionRutaId",
                        column: x => x.VersionRutaId,
                        principalTable: "VersionesRuta",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateTable(
                name: "Visitas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AsignacionId = table.Column<int>(type: "int", nullable: false),
                    VersionRutaId = table.Column<int>(type: "int", nullable: false),
                    ParadaRutaId = table.Column<int>(type: "int", nullable: false),
                    Estado = table.Column<int>(type: "int", nullable: false),
                    FechaHoraLlegadaUtc = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: true),
                    FechaHoraFinalizacionUtc = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: true),
                    Comentario = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Visitas", x => x.Id);
                    table.CheckConstraint("CK_Visitas_ComentarioNoCompletada", "[Estado] <> 4 OR ([Comentario] IS NOT NULL AND LEN(LTRIM(RTRIM([Comentario]))) > 0)");
                    table.CheckConstraint("CK_Visitas_Estado", "[Estado] IN (0, 1, 2, 3, 4, 5)");
                    table.ForeignKey(
                        name: "FK_Visitas_Asignaciones_AsignacionId_VersionRutaId",
                        columns: x => new { x.AsignacionId, x.VersionRutaId },
                        principalTable: "Asignaciones",
                        principalColumns: new[] { "Id", "VersionRutaId" });
                    table.ForeignKey(
                        name: "FK_Visitas_ParadasRuta_ParadaRutaId_VersionRutaId",
                        columns: x => new { x.ParadaRutaId, x.VersionRutaId },
                        principalTable: "ParadasRuta",
                        principalColumns: new[] { "Id", "VersionRutaId" });
                });

            migrationBuilder.CreateIndex(
                name: "IX_Asignaciones_ConductorId",
                table: "Asignaciones",
                column: "ConductorId");

            migrationBuilder.CreateIndex(
                name: "IX_Asignaciones_VehiculoId",
                table: "Asignaciones",
                column: "VehiculoId");

            migrationBuilder.CreateIndex(
                name: "IX_Asignaciones_VersionRutaId",
                table: "Asignaciones",
                column: "VersionRutaId");

            migrationBuilder.CreateIndex(
                name: "IX_ParadasRuta_TiendaId",
                table: "ParadasRuta",
                column: "TiendaId");

            migrationBuilder.CreateIndex(
                name: "IX_ParadasRuta_VersionRutaId_Orden",
                table: "ParadasRuta",
                columns: new[] { "VersionRutaId", "Orden" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VersionesRuta_RutaId_NumeroVersion",
                table: "VersionesRuta",
                columns: new[] { "RutaId", "NumeroVersion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Visitas_AsignacionId_ParadaRutaId",
                table: "Visitas",
                columns: new[] { "AsignacionId", "ParadaRutaId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Visitas_AsignacionId_VersionRutaId",
                table: "Visitas",
                columns: new[] { "AsignacionId", "VersionRutaId" });

            migrationBuilder.CreateIndex(
                name: "IX_Visitas_ParadaRutaId_VersionRutaId",
                table: "Visitas",
                columns: new[] { "ParadaRutaId", "VersionRutaId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Visitas");

            migrationBuilder.DropTable(
                name: "Asignaciones");

            migrationBuilder.DropTable(
                name: "ParadasRuta");

            migrationBuilder.DropTable(
                name: "Conductores");

            migrationBuilder.DropTable(
                name: "Vehiculos");

            migrationBuilder.DropTable(
                name: "Tiendas");

            migrationBuilder.DropTable(
                name: "VersionesRuta");

            migrationBuilder.DropTable(
                name: "Rutas");
        }
    }
}
