using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Proyecto.Data.Migrations
{
    /// <inheritdoc />
    public partial class AlertasDuplicados : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AlertasDuplicados",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BeneficiarioId = table.Column<int>(type: "int", nullable: false),
                    ComiteSolicitadoId = table.Column<int>(type: "int", nullable: false),
                    Dni = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    NombresSolicitados = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    ApellidosSolicitados = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    DireccionSolicitada = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    UsuarioReportaId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreadaUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Estado = table.Column<int>(type: "int", nullable: false),
                    ResueltaPorUsuarioId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    ResueltaUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AlertasDuplicados", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AlertasDuplicados_Beneficiarios_BeneficiarioId",
                        column: x => x.BeneficiarioId,
                        principalTable: "Beneficiarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AlertasDuplicados_Comites_ComiteSolicitadoId",
                        column: x => x.ComiteSolicitadoId,
                        principalTable: "Comites",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AlertasDuplicados_BeneficiarioId",
                table: "AlertasDuplicados",
                column: "BeneficiarioId");

            migrationBuilder.CreateIndex(
                name: "IX_AlertasDuplicados_ComiteSolicitadoId",
                table: "AlertasDuplicados",
                column: "ComiteSolicitadoId");

            migrationBuilder.CreateIndex(
                name: "IX_AlertasDuplicados_Estado_CreadaUtc",
                table: "AlertasDuplicados",
                columns: new[] { "Estado", "CreadaUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AlertasDuplicados");
        }
    }
}
