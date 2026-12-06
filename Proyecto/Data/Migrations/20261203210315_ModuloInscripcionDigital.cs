using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Proyecto.Data.Migrations
{
    /// <inheritdoc />
    public partial class ModuloInscripcionDigital : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BitacoraInscripcion",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TipoSolicitud = table.Column<int>(type: "int", nullable: false),
                    SolicitudId = table.Column<int>(type: "int", nullable: false),
                    EstadoAnterior = table.Column<int>(type: "int", nullable: true),
                    EstadoNuevo = table.Column<int>(type: "int", nullable: false),
                    Actor = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    TipoActor = table.Column<int>(type: "int", nullable: false),
                    FechaUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    IpOrigen = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true),
                    Notas = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BitacoraInscripcion", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SesionesCiudadanas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Token = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Dni = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    OtpHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    OtpExpiracion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    IntentosFallidos = table.Column<int>(type: "int", nullable: false),
                    Verificada = table.Column<bool>(type: "bit", nullable: false),
                    Invalidada = table.Column<bool>(type: "bit", nullable: false),
                    IpOrigen = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true),
                    UserAgent = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreadaUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UltimaActividadUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SesionesCiudadanas", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SolicitudesInscripcion",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Dni = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    Nombres = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Apellidos = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    FechaNacimiento = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Telefono = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Direccion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ComiteId = table.Column<int>(type: "int", nullable: true),
                    ProgramaId = table.Column<int>(type: "int", nullable: true),
                    NumeroSeguimiento = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Estado = table.Column<int>(type: "int", nullable: false),
                    OtpVerificado = table.Column<bool>(type: "bit", nullable: false),
                    FechaPresentacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    FechaUltimaActividad = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    FechaResolucion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UsuarioRevisionId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    MotivoObservacion = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    MotivoRechazo = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    BeneficiarioAprobadoId = table.Column<int>(type: "int", nullable: true),
                    SesionCiudadanaToken = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SolicitudesInscripcion", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SolicitudesInscripcion_AspNetUsers_UsuarioRevisionId",
                        column: x => x.UsuarioRevisionId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SolicitudesInscripcion_Beneficiarios_BeneficiarioAprobadoId",
                        column: x => x.BeneficiarioAprobadoId,
                        principalTable: "Beneficiarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SolicitudesInscripcion_Comites_ComiteId",
                        column: x => x.ComiteId,
                        principalTable: "Comites",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SolicitudesInscripcion_Programas_ProgramaId",
                        column: x => x.ProgramaId,
                        principalTable: "Programas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "SolicitudesRevalidacion",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BeneficiarioId = table.Column<int>(type: "int", nullable: false),
                    Dni = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    Telefono = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    DatosActualizados = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    NumeroSeguimiento = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Estado = table.Column<int>(type: "int", nullable: false),
                    OtpVerificado = table.Column<bool>(type: "bit", nullable: false),
                    FechaPresentacion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    FechaUltimaActividad = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    FechaResolucion = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    UsuarioRevisionId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    MotivoObservacion = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    MotivoRechazo = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    SesionCiudadanaToken = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SolicitudesRevalidacion", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SolicitudesRevalidacion_AspNetUsers_UsuarioRevisionId",
                        column: x => x.UsuarioRevisionId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_SolicitudesRevalidacion_Beneficiarios_BeneficiarioId",
                        column: x => x.BeneficiarioId,
                        principalTable: "Beneficiarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "DocumentosAdjuntos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SolicitudInscripcionId = table.Column<int>(type: "int", nullable: true),
                    SolicitudRevalidacionId = table.Column<int>(type: "int", nullable: true),
                    TipoDocumento = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    NombreOriginal = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    NombreEnDisco = table.Column<string>(type: "nvarchar(36)", maxLength: 36, nullable: false),
                    RutaRelativa = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    TipoContenido = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    TamanioBytes = table.Column<long>(type: "bigint", nullable: false),
                    Estado = table.Column<int>(type: "int", nullable: false),
                    DocumentoReemplazadoId = table.Column<int>(type: "int", nullable: true),
                    CargadoUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    IpCarga = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DocumentosAdjuntos", x => x.Id);
                    table.CheckConstraint("CK_DocumentoAdjunto_UnaFK", "([SolicitudInscripcionId] IS NOT NULL AND [SolicitudRevalidacionId] IS NULL) OR ([SolicitudInscripcionId] IS NULL AND [SolicitudRevalidacionId] IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_DocumentosAdjuntos_DocumentosAdjuntos_DocumentoReemplazadoId",
                        column: x => x.DocumentoReemplazadoId,
                        principalTable: "DocumentosAdjuntos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_DocumentosAdjuntos_SolicitudesInscripcion_SolicitudInscripcionId",
                        column: x => x.SolicitudInscripcionId,
                        principalTable: "SolicitudesInscripcion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_DocumentosAdjuntos_SolicitudesRevalidacion_SolicitudRevalidacionId",
                        column: x => x.SolicitudRevalidacionId,
                        principalTable: "SolicitudesRevalidacion",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BitacoraInscripcion_TipoSolicitud_SolicitudId_FechaUtc",
                table: "BitacoraInscripcion",
                columns: new[] { "TipoSolicitud", "SolicitudId", "FechaUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_DocumentosAdjuntos_DocumentoReemplazadoId",
                table: "DocumentosAdjuntos",
                column: "DocumentoReemplazadoId");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentosAdjuntos_SolicitudInscripcionId",
                table: "DocumentosAdjuntos",
                column: "SolicitudInscripcionId",
                filter: "[SolicitudInscripcionId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_DocumentosAdjuntos_SolicitudRevalidacionId",
                table: "DocumentosAdjuntos",
                column: "SolicitudRevalidacionId",
                filter: "[SolicitudRevalidacionId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SesionesCiudadanas_OtpExpiracion",
                table: "SesionesCiudadanas",
                column: "OtpExpiracion");

            migrationBuilder.CreateIndex(
                name: "IX_SesionesCiudadanas_Token",
                table: "SesionesCiudadanas",
                column: "Token",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesInscripcion_BeneficiarioAprobadoId",
                table: "SolicitudesInscripcion",
                column: "BeneficiarioAprobadoId");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesInscripcion_ComiteId",
                table: "SolicitudesInscripcion",
                column: "ComiteId");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesInscripcion_Estado_FechaPresentacion",
                table: "SolicitudesInscripcion",
                columns: new[] { "Estado", "FechaPresentacion" });

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesInscripcion_NumeroSeguimiento",
                table: "SolicitudesInscripcion",
                column: "NumeroSeguimiento",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesInscripcion_ProgramaId",
                table: "SolicitudesInscripcion",
                column: "ProgramaId");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesInscripcion_UsuarioRevisionId",
                table: "SolicitudesInscripcion",
                column: "UsuarioRevisionId");

            migrationBuilder.CreateIndex(
                name: "UIX_SolicitudInscripcion_DniActiva",
                table: "SolicitudesInscripcion",
                column: "Dni",
                unique: true,
                filter: "[Estado] IN (0, 1, 4)");

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesRevalidacion_Estado_FechaPresentacion",
                table: "SolicitudesRevalidacion",
                columns: new[] { "Estado", "FechaPresentacion" });

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesRevalidacion_NumeroSeguimiento",
                table: "SolicitudesRevalidacion",
                column: "NumeroSeguimiento",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SolicitudesRevalidacion_UsuarioRevisionId",
                table: "SolicitudesRevalidacion",
                column: "UsuarioRevisionId");

            migrationBuilder.CreateIndex(
                name: "UIX_SolicitudRevalidacion_BeneficiarioActivo",
                table: "SolicitudesRevalidacion",
                column: "BeneficiarioId",
                unique: true,
                filter: "[Estado] IN (0, 1, 4)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BitacoraInscripcion");

            migrationBuilder.DropTable(
                name: "DocumentosAdjuntos");

            migrationBuilder.DropTable(
                name: "SesionesCiudadanas");

            migrationBuilder.DropTable(
                name: "SolicitudesInscripcion");

            migrationBuilder.DropTable(
                name: "SolicitudesRevalidacion");
        }
    }
}
