using System;
using Microsoft.EntityFrameworkCore.Migrations;
using NetTopologySuite.Geometries;

#nullable disable

namespace SistemaAlertas.Infrastructure.Persistence.Migraciones
{
    /// <inheritdoc />
    public partial class Sprint3CierreRequisitos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "comunidad_canales",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    comunidad_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tipo = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    descripcion = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    responsable = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    contacto_responsable = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    acordado = table.Column<bool>(type: "boolean", nullable: false),
                    creado_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_comunidad_canales", x => x.id);
                    table.ForeignKey(
                        name: "fk_comunidad_canales_comunidades_comunidad_id",
                        column: x => x.comunidad_id,
                        principalTable: "comunidades",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "evidencias_tarea",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    tarea_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nombre_archivo = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    tipo_contenido = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    datos = table.Column<byte[]>(type: "bytea", nullable: false),
                    tamano = table.Column<int>(type: "integer", nullable: false),
                    subido_por_id = table.Column<Guid>(type: "uuid", nullable: false),
                    creado_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_evidencias_tarea", x => x.id);
                    table.ForeignKey(
                        name: "fk_evidencias_tarea_trabajos_difusion_tarea_id",
                        column: x => x.tarea_id,
                        principalTable: "trabajos_difusion",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_evidencias_tarea_usuarios_subido_por_id",
                        column: x => x.subido_por_id,
                        principalTable: "usuarios",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "latido_servicio",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false),
                    ultimo_latido = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    medido_desde = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_latido_servicio", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "periodos_indisponibilidad",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    inicio = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    fin = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    motivo = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    creado_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_periodos_indisponibilidad", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "zonas_historial",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    zona_id = table.Column<Guid>(type: "uuid", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false),
                    nombre = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    descripcion = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    nivel_riesgo = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    area = table.Column<Geometry>(type: "geometry(Geometry, 4326)", nullable: false),
                    fuente_institucional = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    referencia_documento = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    fecha_documento = table.Column<DateOnly>(type: "date", nullable: true),
                    vigente_desde = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    vigente_hasta = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    motivo = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    cambiado_por_id = table.Column<Guid>(type: "uuid", nullable: true),
                    creado_en = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_zonas_historial", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_comunidad_canales_comunidad_id",
                table: "comunidad_canales",
                column: "comunidad_id");

            migrationBuilder.CreateIndex(
                name: "ix_evidencias_tarea_subido_por_id",
                table: "evidencias_tarea",
                column: "subido_por_id");

            migrationBuilder.CreateIndex(
                name: "ix_evidencias_tarea_tarea_id",
                table: "evidencias_tarea",
                column: "tarea_id");

            migrationBuilder.CreateIndex(
                name: "ix_periodos_indisponibilidad_inicio",
                table: "periodos_indisponibilidad",
                column: "inicio");

            migrationBuilder.CreateIndex(
                name: "ix_zonas_historial_zona_id_version",
                table: "zonas_historial",
                columns: new[] { "zona_id", "version" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "comunidad_canales");

            migrationBuilder.DropTable(
                name: "evidencias_tarea");

            migrationBuilder.DropTable(
                name: "latido_servicio");

            migrationBuilder.DropTable(
                name: "periodos_indisponibilidad");

            migrationBuilder.DropTable(
                name: "zonas_historial");
        }
    }
}
