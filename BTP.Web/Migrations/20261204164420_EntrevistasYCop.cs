using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace BTP.Web.Migrations
{
    /// <inheritdoc />
    public partial class EntrevistasYCop : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "MostrarEntrevistasEnCop",
                table: "Candidatos",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "Entrevistas",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PostulacionId = table.Column<int>(type: "integer", nullable: false),
                    Fecha = table.Column<DateOnly>(type: "date", nullable: false),
                    Hora = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    DuracionMinutos = table.Column<int>(type: "integer", nullable: false),
                    Modalidad = table.Column<int>(type: "integer", nullable: false),
                    Lugar = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Enlace = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    Notas = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Estado = table.Column<int>(type: "integer", nullable: false),
                    MotivoCambio = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    ConfirmadaDesdeCop = table.Column<bool>(type: "boolean", nullable: false),
                    FechaCreacion = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    FechaActualizacion = table.Column<DateTime>(type: "timestamp without time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Entrevistas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Entrevistas_Postulaciones_PostulacionId",
                        column: x => x.PostulacionId,
                        principalTable: "Postulaciones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "EnviosCopPendientes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    EntrevistaId = table.Column<int>(type: "integer", nullable: false),
                    Operacion = table.Column<int>(type: "integer", nullable: false),
                    Intentos = table.Column<int>(type: "integer", nullable: false),
                    FechaCreacionUtc = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    ProximoIntentoUtc = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    UltimoIntentoUtc = table.Column<DateTime>(type: "timestamp without time zone", nullable: true),
                    LimiteUtc = table.Column<DateTime>(type: "timestamp without time zone", nullable: false),
                    Abandonado = table.Column<bool>(type: "boolean", nullable: false),
                    UltimoError = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EnviosCopPendientes", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Entrevistas_PostulacionId",
                table: "Entrevistas",
                column: "PostulacionId");

            migrationBuilder.CreateIndex(
                name: "IX_EnviosCopPendientes_EntrevistaId",
                table: "EnviosCopPendientes",
                column: "EntrevistaId");

            migrationBuilder.CreateIndex(
                name: "IX_EnviosCopPendientes_ProximoIntentoUtc",
                table: "EnviosCopPendientes",
                column: "ProximoIntentoUtc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Entrevistas");

            migrationBuilder.DropTable(
                name: "EnviosCopPendientes");

            migrationBuilder.DropColumn(
                name: "MostrarEntrevistasEnCop",
                table: "Candidatos");
        }
    }
}
