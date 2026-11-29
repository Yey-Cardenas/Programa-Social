using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Proyecto.Data.Migrations
{
    /// <inheritdoc />
    public partial class RevalidacionYNotificaciones : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Revalidaciones_BeneficiarioId",
                table: "Revalidaciones");

            migrationBuilder.AddColumn<string>(
                name: "UsuarioId",
                table: "Revalidaciones",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "FechaAltaUtc",
                table: "Beneficiarios",
                type: "datetimeoffset",
                nullable: false,
                defaultValueSql: "SYSUTCDATETIME()");

            migrationBuilder.CreateTable(
                name: "Notificaciones",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BeneficiarioId = table.Column<int>(type: "int", nullable: false),
                    RevalidacionId = table.Column<int>(type: "int", nullable: false),
                    Mensaje = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    CreadaUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    FechaEnvioUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UltimoIntentoUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    Intentos = table.Column<int>(type: "int", nullable: false),
                    Estado = table.Column<int>(type: "int", nullable: false),
                    BeneficiarioActivoId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Notificaciones", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Notificaciones_Beneficiarios_BeneficiarioId",
                        column: x => x.BeneficiarioId,
                        principalTable: "Beneficiarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Notificaciones_Revalidaciones_RevalidacionId",
                        column: x => x.RevalidacionId,
                        principalTable: "Revalidaciones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Revalidaciones_BeneficiarioId",
                table: "Revalidaciones",
                column: "BeneficiarioId",
                unique: true,
                filter: "[Estado] = 0");

            migrationBuilder.CreateIndex(
                name: "IX_Notificaciones_BeneficiarioActivoId",
                table: "Notificaciones",
                column: "BeneficiarioActivoId",
                unique: true,
                filter: "[BeneficiarioActivoId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Notificaciones_BeneficiarioId",
                table: "Notificaciones",
                column: "BeneficiarioId");

            migrationBuilder.CreateIndex(
                name: "IX_Notificaciones_Estado_CreadaUtc",
                table: "Notificaciones",
                columns: new[] { "Estado", "CreadaUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_Notificaciones_RevalidacionId",
                table: "Notificaciones",
                column: "RevalidacionId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Notificaciones");

            migrationBuilder.DropIndex(
                name: "IX_Revalidaciones_BeneficiarioId",
                table: "Revalidaciones");

            migrationBuilder.DropColumn(
                name: "UsuarioId",
                table: "Revalidaciones");

            migrationBuilder.DropColumn(
                name: "FechaAltaUtc",
                table: "Beneficiarios");

            migrationBuilder.CreateIndex(
                name: "IX_Revalidaciones_BeneficiarioId",
                table: "Revalidaciones",
                column: "BeneficiarioId");
        }
    }
}
