using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Proyecto.Data.Migrations
{
    /// <inheritdoc />
    public partial class IncluirSubsanadaEnSolicitudesActivas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UIX_SolicitudRevalidacion_BeneficiarioActivo",
                table: "SolicitudesRevalidacion");

            migrationBuilder.DropIndex(
                name: "UIX_SolicitudInscripcion_DniActiva",
                table: "SolicitudesInscripcion");

            migrationBuilder.CreateIndex(
                name: "UIX_SolicitudRevalidacion_BeneficiarioActivo",
                table: "SolicitudesRevalidacion",
                column: "BeneficiarioId",
                unique: true,
                filter: "[Estado] IN (0, 1, 4, 5)");

            migrationBuilder.CreateIndex(
                name: "UIX_SolicitudInscripcion_DniActiva",
                table: "SolicitudesInscripcion",
                column: "Dni",
                unique: true,
                filter: "[Estado] IN (0, 1, 4, 5)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "UIX_SolicitudRevalidacion_BeneficiarioActivo",
                table: "SolicitudesRevalidacion");

            migrationBuilder.DropIndex(
                name: "UIX_SolicitudInscripcion_DniActiva",
                table: "SolicitudesInscripcion");

            migrationBuilder.CreateIndex(
                name: "UIX_SolicitudRevalidacion_BeneficiarioActivo",
                table: "SolicitudesRevalidacion",
                column: "BeneficiarioId",
                unique: true,
                filter: "[Estado] IN (0, 1, 4)");

            migrationBuilder.CreateIndex(
                name: "UIX_SolicitudInscripcion_DniActiva",
                table: "SolicitudesInscripcion",
                column: "Dni",
                unique: true,
                filter: "[Estado] IN (0, 1, 4)");
        }
    }
}
