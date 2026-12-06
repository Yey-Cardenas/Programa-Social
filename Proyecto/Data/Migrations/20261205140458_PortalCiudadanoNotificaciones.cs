using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Proyecto.Data.Migrations
{
    /// <inheritdoc />
    public partial class PortalCiudadanoNotificaciones : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "NotificacionesCiudadano",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Dni = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    Titulo = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Mensaje = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Tipo = table.Column<int>(type: "int", nullable: false),
                    SolicitudTipo = table.Column<int>(type: "int", nullable: true),
                    NumeroSeguimiento = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Leida = table.Column<bool>(type: "bit", nullable: false),
                    FechaCreacionUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    FechaLecturaUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NotificacionesCiudadano", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_NotificacionesCiudadano_Dni_Leida_FechaCreacionUtc",
                table: "NotificacionesCiudadano",
                columns: new[] { "Dni", "Leida", "FechaCreacionUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_NotificacionesCiudadano_Dni_Tipo_NumeroSeguimiento",
                table: "NotificacionesCiudadano",
                columns: new[] { "Dni", "Tipo", "NumeroSeguimiento" },
                unique: true,
                filter: "[NumeroSeguimiento] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "NotificacionesCiudadano");
        }
    }
}
