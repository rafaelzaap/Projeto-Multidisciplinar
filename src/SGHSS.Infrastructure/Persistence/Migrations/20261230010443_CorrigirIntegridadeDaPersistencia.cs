using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SGHSS.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CorrigirIntegridadeDaPersistencia : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_auditorias_usuarios_UsuarioId",
                table: "auditorias");

            migrationBuilder.DropForeignKey(
                name: "FK_pacientes_usuarios_UsuarioId",
                table: "pacientes");

            migrationBuilder.DropForeignKey(
                name: "FK_profissionais_usuarios_UsuarioId",
                table: "profissionais");

            migrationBuilder.DropIndex(
                name: "IX_profissionais_UsuarioId",
                table: "profissionais");

            migrationBuilder.DropIndex(
                name: "IX_pacientes_UsuarioId",
                table: "pacientes");

            migrationBuilder.DropIndex(
                name: "IX_consultas_IdempotencyKey",
                table: "consultas");

            migrationBuilder.DropIndex(
                name: "IX_auditorias_UsuarioId",
                table: "auditorias");

            migrationBuilder.AddColumn<Guid>(
                name: "SolicitanteId",
                table: "consultas",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddUniqueConstraint(
                name: "AK_usuarios_Id_UnidadeId",
                table: "usuarios",
                columns: new[] { "Id", "UnidadeId" });

            migrationBuilder.CreateIndex(
                name: "IX_usuarios_Id_UnidadeId",
                table: "usuarios",
                columns: new[] { "Id", "UnidadeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_unidades_Nome",
                table: "unidades",
                column: "Nome",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_profissionais_UsuarioId_UnidadeId",
                table: "profissionais",
                columns: new[] { "UsuarioId", "UnidadeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_pacientes_UsuarioId_UnidadeId",
                table: "pacientes",
                columns: new[] { "UsuarioId", "UnidadeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_consultas_SolicitanteId_UnidadeId_IdempotencyKey",
                table: "consultas",
                columns: new[] { "SolicitanteId", "UnidadeId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_auditorias_UsuarioId_UnidadeId",
                table: "auditorias",
                columns: new[] { "UsuarioId", "UnidadeId" });

            migrationBuilder.AddForeignKey(
                name: "FK_auditorias_usuarios_UsuarioId_UnidadeId",
                table: "auditorias",
                columns: new[] { "UsuarioId", "UnidadeId" },
                principalTable: "usuarios",
                principalColumns: new[] { "Id", "UnidadeId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_consultas_usuarios_SolicitanteId_UnidadeId",
                table: "consultas",
                columns: new[] { "SolicitanteId", "UnidadeId" },
                principalTable: "usuarios",
                principalColumns: new[] { "Id", "UnidadeId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_pacientes_usuarios_UsuarioId_UnidadeId",
                table: "pacientes",
                columns: new[] { "UsuarioId", "UnidadeId" },
                principalTable: "usuarios",
                principalColumns: new[] { "Id", "UnidadeId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_profissionais_usuarios_UsuarioId_UnidadeId",
                table: "profissionais",
                columns: new[] { "UsuarioId", "UnidadeId" },
                principalTable: "usuarios",
                principalColumns: new[] { "Id", "UnidadeId" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_auditorias_usuarios_UsuarioId_UnidadeId",
                table: "auditorias");

            migrationBuilder.DropForeignKey(
                name: "FK_consultas_usuarios_SolicitanteId_UnidadeId",
                table: "consultas");

            migrationBuilder.DropForeignKey(
                name: "FK_pacientes_usuarios_UsuarioId_UnidadeId",
                table: "pacientes");

            migrationBuilder.DropForeignKey(
                name: "FK_profissionais_usuarios_UsuarioId_UnidadeId",
                table: "profissionais");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_usuarios_Id_UnidadeId",
                table: "usuarios");

            migrationBuilder.DropIndex(
                name: "IX_usuarios_Id_UnidadeId",
                table: "usuarios");

            migrationBuilder.DropIndex(
                name: "IX_unidades_Nome",
                table: "unidades");

            migrationBuilder.DropIndex(
                name: "IX_profissionais_UsuarioId_UnidadeId",
                table: "profissionais");

            migrationBuilder.DropIndex(
                name: "IX_pacientes_UsuarioId_UnidadeId",
                table: "pacientes");

            migrationBuilder.DropIndex(
                name: "IX_consultas_SolicitanteId_UnidadeId_IdempotencyKey",
                table: "consultas");

            migrationBuilder.DropIndex(
                name: "IX_auditorias_UsuarioId_UnidadeId",
                table: "auditorias");

            migrationBuilder.DropColumn(
                name: "SolicitanteId",
                table: "consultas");

            migrationBuilder.CreateIndex(
                name: "IX_profissionais_UsuarioId",
                table: "profissionais",
                column: "UsuarioId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_pacientes_UsuarioId",
                table: "pacientes",
                column: "UsuarioId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_consultas_IdempotencyKey",
                table: "consultas",
                column: "IdempotencyKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_auditorias_UsuarioId",
                table: "auditorias",
                column: "UsuarioId");

            migrationBuilder.AddForeignKey(
                name: "FK_auditorias_usuarios_UsuarioId",
                table: "auditorias",
                column: "UsuarioId",
                principalTable: "usuarios",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_pacientes_usuarios_UsuarioId",
                table: "pacientes",
                column: "UsuarioId",
                principalTable: "usuarios",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_profissionais_usuarios_UsuarioId",
                table: "profissionais",
                column: "UsuarioId",
                principalTable: "usuarios",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
