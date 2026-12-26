using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GymYanten.Migrations
{
    /// <inheritdoc />
    public partial class RutinasConEjercicios : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Progresos_ClienteId",
                table: "Progresos");

            migrationBuilder.CreateTable(
                name: "Asignaciones",
                columns: table => new
                {
                    RutinaId = table.Column<int>(type: "int", nullable: false),
                    ClienteId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Fecha = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Asignaciones", x => new { x.RutinaId, x.ClienteId });
                    table.ForeignKey(
                        name: "FK_Asignaciones_AspNetUsers_ClienteId",
                        column: x => x.ClienteId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Asignaciones_Rutinas_RutinaId",
                        column: x => x.RutinaId,
                        principalTable: "Rutinas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RutinaEjercicios",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RutinaId = table.Column<int>(type: "int", nullable: false),
                    EjercicioId = table.Column<int>(type: "int", nullable: false),
                    Orden = table.Column<int>(type: "int", nullable: false),
                    Series = table.Column<int>(type: "int", nullable: false),
                    Repeticiones = table.Column<int>(type: "int", nullable: false),
                    DescansoSegundos = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RutinaEjercicios", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RutinaEjercicios_Ejercicios_EjercicioId",
                        column: x => x.EjercicioId,
                        principalTable: "Ejercicios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RutinaEjercicios_Rutinas_RutinaId",
                        column: x => x.RutinaId,
                        principalTable: "Rutinas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Progresos_ClienteId_Fecha",
                table: "Progresos",
                columns: new[] { "ClienteId", "Fecha" });

            migrationBuilder.CreateIndex(
                name: "IX_Asignaciones_ClienteId",
                table: "Asignaciones",
                column: "ClienteId");

            migrationBuilder.CreateIndex(
                name: "IX_RutinaEjercicios_EjercicioId",
                table: "RutinaEjercicios",
                column: "EjercicioId");

            migrationBuilder.CreateIndex(
                name: "IX_RutinaEjercicios_RutinaId_EjercicioId",
                table: "RutinaEjercicios",
                columns: new[] { "RutinaId", "EjercicioId" },
                unique: true);

            // Quien ya entrenaba con una rutina queda asignado a ella
            migrationBuilder.Sql("""
                INSERT INTO Asignaciones (RutinaId, ClienteId, Fecha)
                SELECT RutinaId, ClienteId, MIN(Fecha) FROM Progresos GROUP BY RutinaId, ClienteId;
                """);
            // Y cada rutina recibe los ejercicios que sus clientes registraban, con lo que hacían más a menudo
            migrationBuilder.Sql("""
                INSERT INTO RutinaEjercicios (RutinaId, EjercicioId, Orden, Series, Repeticiones, DescansoSegundos)
                SELECT RutinaId, EjercicioId, ROW_NUMBER() OVER (PARTITION BY RutinaId ORDER BY EjercicioId) - 1, SeriesRealizadas, Repeticiones, 90
                FROM (SELECT RutinaId, EjercicioId, SeriesRealizadas, Repeticiones,
                             ROW_NUMBER() OVER (PARTITION BY RutinaId, EjercicioId ORDER BY COUNT(*) DESC, SeriesRealizadas DESC, Repeticiones DESC) AS Puesto
                      FROM Progresos GROUP BY RutinaId, EjercicioId, SeriesRealizadas, Repeticiones) AS habito
                WHERE Puesto = 1;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Asignaciones");

            migrationBuilder.DropTable(
                name: "RutinaEjercicios");

            migrationBuilder.DropIndex(
                name: "IX_Progresos_ClienteId_Fecha",
                table: "Progresos");

            migrationBuilder.CreateIndex(
                name: "IX_Progresos_ClienteId",
                table: "Progresos",
                column: "ClienteId");
        }
    }
}
