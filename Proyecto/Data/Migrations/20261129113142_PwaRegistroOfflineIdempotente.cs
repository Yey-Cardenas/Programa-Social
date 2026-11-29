using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Proyecto.Data.Migrations
{
    /// <inheritdoc />
    public partial class PwaRegistroOfflineIdempotente : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "RegistrosOfflineBeneficiarios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    IdLocal = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    BeneficiarioId = table.Column<int>(type: "int", nullable: false),
                    HuellaContenido = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CreadoUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RegistrosOfflineBeneficiarios", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RegistrosOfflineBeneficiarios_Beneficiarios_BeneficiarioId",
                        column: x => x.BeneficiarioId,
                        principalTable: "Beneficiarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RegistrosOfflineBeneficiarios_BeneficiarioId",
                table: "RegistrosOfflineBeneficiarios",
                column: "BeneficiarioId");

            migrationBuilder.CreateIndex(
                name: "IX_RegistrosOfflineBeneficiarios_UsuarioId_IdLocal",
                table: "RegistrosOfflineBeneficiarios",
                columns: new[] { "UsuarioId", "IdLocal" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RegistrosOfflineBeneficiarios");
        }
    }
}
