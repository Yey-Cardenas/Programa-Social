using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Proyecto.Data.Migrations
{
    /// <inheritdoc />
    public partial class GestionComitesYDirigentes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "Activo",
                table: "Comites",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "ActualizadoPorUsuarioId",
                table: "Comites",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ActualizadoUtc",
                table: "Comites",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CreadoPorUsuarioId",
                table: "Comites",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CreadoUtc",
                table: "Comites",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "Activo",
                table: "AspNetUsers",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "ActualizadoPorUsuarioId",
                table: "AspNetUsers",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ActualizadoUtc",
                table: "AspNetUsers",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CreadoPorUsuarioId",
                table: "AspNetUsers",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "CreadoUtc",
                table: "AspNetUsers",
                type: "datetimeoffset",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "DebeCambiarContrasena",
                table: "AspNetUsers",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_Comites_Nombre",
                table: "Comites",
                column: "Nombre",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Comites_Nombre",
                table: "Comites");

            migrationBuilder.DropColumn(
                name: "Activo",
                table: "Comites");

            migrationBuilder.DropColumn(
                name: "ActualizadoPorUsuarioId",
                table: "Comites");

            migrationBuilder.DropColumn(
                name: "ActualizadoUtc",
                table: "Comites");

            migrationBuilder.DropColumn(
                name: "CreadoPorUsuarioId",
                table: "Comites");

            migrationBuilder.DropColumn(
                name: "CreadoUtc",
                table: "Comites");

            migrationBuilder.DropColumn(
                name: "Activo",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "ActualizadoPorUsuarioId",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "ActualizadoUtc",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "CreadoPorUsuarioId",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "CreadoUtc",
                table: "AspNetUsers");

            migrationBuilder.DropColumn(
                name: "DebeCambiarContrasena",
                table: "AspNetUsers");
        }
    }
}
