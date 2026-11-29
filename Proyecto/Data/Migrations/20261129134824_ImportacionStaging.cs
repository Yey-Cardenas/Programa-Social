using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Proyecto.Data.Migrations
{
    /// <inheritdoc />
    public partial class ImportacionStaging : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "LotesImportacion",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UsuarioCargaId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    FechaCargaUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Estado = table.Column<int>(type: "int", nullable: false),
                    UsuarioAprobacionId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    FechaAprobacionUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UsuarioDescarteId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    FechaDescarteUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    TotalFilas = table.Column<int>(type: "int", nullable: false),
                    FilasValidas = table.Column<int>(type: "int", nullable: false),
                    FilasConError = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LotesImportacion", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "FilasImportacionStaging",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LoteImportacionId = table.Column<int>(type: "int", nullable: false),
                    NumeroFila = table.Column<int>(type: "int", nullable: false),
                    Dni = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Nombres = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Apellidos = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Direccion = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Comite = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ComiteId = table.Column<int>(type: "int", nullable: true),
                    Estado = table.Column<int>(type: "int", nullable: false),
                    MotivoError = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FilasImportacionStaging", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FilasImportacionStaging_Comites_ComiteId",
                        column: x => x.ComiteId,
                        principalTable: "Comites",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FilasImportacionStaging_LotesImportacion_LoteImportacionId",
                        column: x => x.LoteImportacionId,
                        principalTable: "LotesImportacion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FilasImportacionStaging_ComiteId",
                table: "FilasImportacionStaging",
                column: "ComiteId");

            migrationBuilder.CreateIndex(
                name: "IX_FilasImportacionStaging_LoteImportacionId_NumeroFila",
                table: "FilasImportacionStaging",
                columns: new[] { "LoteImportacionId", "NumeroFila" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LotesImportacion_Estado_FechaCargaUtc",
                table: "LotesImportacion",
                columns: new[] { "Estado", "FechaCargaUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FilasImportacionStaging");

            migrationBuilder.DropTable(
                name: "LotesImportacion");
        }
    }
}
