using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BTP.Web.Migrations
{
    /// <inheritdoc />
    public partial class TalleresConstanciasYModeracion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "HabilidadesSolicitadas",
                table: "Vacantes",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Horario",
                table: "Vacantes",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "TipoPuesto",
                table: "Vacantes",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "PersonaContacto",
                table: "Empresas",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "Inactivo",
                table: "Categorias",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "Disponibilidad",
                table: "Candidatos",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "MostrarCorreo",
                table: "Candidatos",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "MostrarPerfilANegocios",
                table: "Candidatos",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "MostrarTelefono",
                table: "Candidatos",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "MotivoRetiro",
                table: "Candidatos",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "PerfilRetirado",
                table: "Candidatos",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "MotivoSuspension",
                table: "AspNetUsers",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Constancias",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CandidatoId = table.Column<int>(type: "int", nullable: false),
                    CategoriaId = table.Column<int>(type: "int", nullable: false),
                    ArchivoRuta = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    NombreOriginal = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    TipoContenido = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TamanioBytes = table.Column<long>(type: "bigint", nullable: false),
                    FechaSubida = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Estatus = table.Column<int>(type: "int", nullable: false),
                    MotivoRechazo = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    FechaRevision = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Constancias", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Constancias_Candidatos_CandidatoId",
                        column: x => x.CandidatoId,
                        principalTable: "Candidatos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Constancias_Categorias_CategoriaId",
                        column: x => x.CategoriaId,
                        principalTable: "Categorias",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FotosPortafolio",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CandidatoId = table.Column<int>(type: "int", nullable: false),
                    ArchivoRuta = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    TipoContenido = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    TamanioBytes = table.Column<long>(type: "bigint", nullable: false),
                    Descripcion = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    FechaSubida = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FotosPortafolio", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FotosPortafolio_Candidatos_CandidatoId",
                        column: x => x.CandidatoId,
                        principalTable: "Candidatos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TalleresCursados",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CandidatoId = table.Column<int>(type: "int", nullable: false),
                    CategoriaId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TalleresCursados", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TalleresCursados_Candidatos_CandidatoId",
                        column: x => x.CandidatoId,
                        principalTable: "Candidatos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TalleresCursados_Categorias_CategoriaId",
                        column: x => x.CategoriaId,
                        principalTable: "Categorias",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Constancias_CandidatoId",
                table: "Constancias",
                column: "CandidatoId");

            migrationBuilder.CreateIndex(
                name: "IX_Constancias_CategoriaId",
                table: "Constancias",
                column: "CategoriaId");

            migrationBuilder.CreateIndex(
                name: "IX_Constancias_Estatus",
                table: "Constancias",
                column: "Estatus");

            migrationBuilder.CreateIndex(
                name: "IX_FotosPortafolio_CandidatoId",
                table: "FotosPortafolio",
                column: "CandidatoId");

            migrationBuilder.CreateIndex(
                name: "IX_TalleresCursados_CandidatoId_CategoriaId",
                table: "TalleresCursados",
                columns: new[] { "CandidatoId", "CategoriaId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TalleresCursados_CategoriaId",
                table: "TalleresCursados",
                column: "CategoriaId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Constancias");

            migrationBuilder.DropTable(
                name: "FotosPortafolio");

            migrationBuilder.DropTable(
                name: "TalleresCursados");

            migrationBuilder.DropColumn(
                name: "HabilidadesSolicitadas",
                table: "Vacantes");

            migrationBuilder.DropColumn(
                name: "Horario",
                table: "Vacantes");

            migrationBuilder.DropColumn(
                name: "TipoPuesto",
                table: "Vacantes");

            migrationBuilder.DropColumn(
                name: "PersonaContacto",
                table: "Empresas");

            migrationBuilder.DropColumn(
                name: "Inactivo",
                table: "Categorias");

            migrationBuilder.DropColumn(
                name: "Disponibilidad",
                table: "Candidatos");

            migrationBuilder.DropColumn(
                name: "MostrarCorreo",
                table: "Candidatos");

            migrationBuilder.DropColumn(
                name: "MostrarPerfilANegocios",
                table: "Candidatos");

            migrationBuilder.DropColumn(
                name: "MostrarTelefono",
                table: "Candidatos");

            migrationBuilder.DropColumn(
                name: "MotivoRetiro",
                table: "Candidatos");

            migrationBuilder.DropColumn(
                name: "PerfilRetirado",
                table: "Candidatos");

            migrationBuilder.DropColumn(
                name: "MotivoSuspension",
                table: "AspNetUsers");
        }
    }
}
