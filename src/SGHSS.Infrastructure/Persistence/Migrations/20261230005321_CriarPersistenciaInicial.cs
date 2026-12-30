using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SGHSS.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CriarPersistenciaInicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:btree_gist", ",,");

            migrationBuilder.CreateTable(
                name: "unidades",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Nome = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    FusoHorario = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    Ativa = table.Column<bool>(type: "boolean", nullable: false),
                    CriadoEmUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AtualizadoEmUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_unidades", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "usuarios",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UnidadeId = table.Column<Guid>(type: "uuid", nullable: false),
                    Email = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    SenhaHash = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Perfil = table.Column<int>(type: "integer", nullable: false),
                    Ativo = table.Column<bool>(type: "boolean", nullable: false),
                    CriadoEmUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AtualizadoEmUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_usuarios", x => x.Id);
                    table.ForeignKey(
                        name: "FK_usuarios_unidades_UnidadeId",
                        column: x => x.UnidadeId,
                        principalTable: "unidades",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "auditorias",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uuid", nullable: true),
                    UnidadeId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecursoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Acao = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Recurso = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    Resultado = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CriadoEmUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AtualizadoEmUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_auditorias", x => x.Id);
                    table.ForeignKey(
                        name: "FK_auditorias_unidades_UnidadeId",
                        column: x => x.UnidadeId,
                        principalTable: "unidades",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_auditorias_usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "pacientes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uuid", nullable: true),
                    UnidadeId = table.Column<Guid>(type: "uuid", nullable: false),
                    Nome = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    Documento = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    DataNascimento = table.Column<DateOnly>(type: "date", nullable: false),
                    CriadoEmUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AtualizadoEmUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pacientes", x => x.Id);
                    table.UniqueConstraint("AK_pacientes_Id_UnidadeId", x => new { x.Id, x.UnidadeId });
                    table.ForeignKey(
                        name: "FK_pacientes_unidades_UnidadeId",
                        column: x => x.UnidadeId,
                        principalTable: "unidades",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_pacientes_usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "profissionais",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UsuarioId = table.Column<Guid>(type: "uuid", nullable: false),
                    UnidadeId = table.Column<Guid>(type: "uuid", nullable: false),
                    Nome = table.Column<string>(type: "character varying(180)", maxLength: 180, nullable: false),
                    Registro = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    Especialidade = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    CriadoEmUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AtualizadoEmUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_profissionais", x => x.Id);
                    table.UniqueConstraint("AK_profissionais_Id_UnidadeId", x => new { x.Id, x.UnidadeId });
                    table.ForeignKey(
                        name: "FK_profissionais_unidades_UnidadeId",
                        column: x => x.UnidadeId,
                        principalTable: "unidades",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_profissionais_usuarios_UsuarioId",
                        column: x => x.UsuarioId,
                        principalTable: "usuarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "consultas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PacienteId = table.Column<Guid>(type: "uuid", nullable: false),
                    ProfissionalId = table.Column<Guid>(type: "uuid", nullable: false),
                    UnidadeId = table.Column<Guid>(type: "uuid", nullable: false),
                    InicioUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    FimUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    IdempotencyKey = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    CriadoEmUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    AtualizadoEmUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_consultas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_consultas_pacientes_PacienteId_UnidadeId",
                        columns: x => new { x.PacienteId, x.UnidadeId },
                        principalTable: "pacientes",
                        principalColumns: new[] { "Id", "UnidadeId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_consultas_profissionais_ProfissionalId_UnidadeId",
                        columns: x => new { x.ProfissionalId, x.UnidadeId },
                        principalTable: "profissionais",
                        principalColumns: new[] { "Id", "UnidadeId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_consultas_unidades_UnidadeId",
                        column: x => x.UnidadeId,
                        principalTable: "unidades",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_auditorias_UnidadeId_CriadoEmUtc",
                table: "auditorias",
                columns: new[] { "UnidadeId", "CriadoEmUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_auditorias_UsuarioId",
                table: "auditorias",
                column: "UsuarioId");

            migrationBuilder.CreateIndex(
                name: "IX_consultas_IdempotencyKey",
                table: "consultas",
                column: "IdempotencyKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_consultas_PacienteId_UnidadeId",
                table: "consultas",
                columns: new[] { "PacienteId", "UnidadeId" });

            migrationBuilder.CreateIndex(
                name: "IX_consultas_ProfissionalId_UnidadeId",
                table: "consultas",
                columns: new[] { "ProfissionalId", "UnidadeId" });

            migrationBuilder.CreateIndex(
                name: "IX_consultas_UnidadeId_InicioUtc_FimUtc",
                table: "consultas",
                columns: new[] { "UnidadeId", "InicioUtc", "FimUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_pacientes_Documento",
                table: "pacientes",
                column: "Documento",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_pacientes_Id_UnidadeId",
                table: "pacientes",
                columns: new[] { "Id", "UnidadeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_pacientes_UnidadeId",
                table: "pacientes",
                column: "UnidadeId");

            migrationBuilder.CreateIndex(
                name: "IX_pacientes_UsuarioId",
                table: "pacientes",
                column: "UsuarioId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_profissionais_Id_UnidadeId",
                table: "profissionais",
                columns: new[] { "Id", "UnidadeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_profissionais_Registro",
                table: "profissionais",
                column: "Registro",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_profissionais_UnidadeId",
                table: "profissionais",
                column: "UnidadeId");

            migrationBuilder.CreateIndex(
                name: "IX_profissionais_UsuarioId",
                table: "profissionais",
                column: "UsuarioId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_usuarios_Email",
                table: "usuarios",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_usuarios_UnidadeId",
                table: "usuarios",
                column: "UnidadeId");

            migrationBuilder.Sql("ALTER TABLE consultas ADD CONSTRAINT ck_consultas_periodo_valido CHECK (\"InicioUtc\" < \"FimUtc\");");
            migrationBuilder.Sql("ALTER TABLE consultas ADD CONSTRAINT ex_consultas_profissional_periodo EXCLUDE USING gist (\"ProfissionalId\" WITH =, tstzrange(\"InicioUtc\", \"FimUtc\", '[)') WITH &&) WHERE (\"Status\" IN (1, 2));");
            migrationBuilder.Sql("ALTER TABLE consultas ADD CONSTRAINT ex_consultas_paciente_periodo EXCLUDE USING gist (\"PacienteId\" WITH =, tstzrange(\"InicioUtc\", \"FimUtc\", '[)') WITH &&) WHERE (\"Status\" IN (1, 2));");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE consultas DROP CONSTRAINT IF EXISTS ex_consultas_paciente_periodo;");
            migrationBuilder.Sql("ALTER TABLE consultas DROP CONSTRAINT IF EXISTS ex_consultas_profissional_periodo;");
            migrationBuilder.Sql("ALTER TABLE consultas DROP CONSTRAINT IF EXISTS ck_consultas_periodo_valido;");
            migrationBuilder.DropTable(
                name: "auditorias");

            migrationBuilder.DropTable(
                name: "consultas");

            migrationBuilder.DropTable(
                name: "pacientes");

            migrationBuilder.DropTable(
                name: "profissionais");

            migrationBuilder.DropTable(
                name: "usuarios");

            migrationBuilder.DropTable(
                name: "unidades");
        }
    }
}
