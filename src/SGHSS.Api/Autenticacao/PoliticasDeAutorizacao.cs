using Microsoft.AspNetCore.Authorization;
using SGHSS.Domain.Enums;

namespace SGHSS.Api.Autenticacao;

public static class PoliticasDeAutorizacao
{
    public const string Autenticado = "Autenticado";
    public const string Administrador = "Administrador";
    public const string Paciente = "Paciente";
    public const string Profissional = "Profissional";
    public const string AcessoPorPerfil = "AcessoPorPerfil";

    public static void AdicionarPoliticas(AuthorizationOptions opcoes)
    {
        opcoes.AddPolicy(Autenticado, politica => politica.RequireAuthenticatedUser());
        opcoes.AddPolicy(Administrador, politica => politica
            .RequireAuthenticatedUser()
            .RequireRole(nameof(PerfilUsuario.Administrador)));
        opcoes.AddPolicy(Paciente, politica => politica
            .RequireAuthenticatedUser()
            .RequireRole(nameof(PerfilUsuario.Paciente)));
        opcoes.AddPolicy(Profissional, politica => politica
            .RequireAuthenticatedUser()
            .RequireRole(nameof(PerfilUsuario.Profissional)));
        opcoes.AddPolicy(AcessoPorPerfil, politica => politica
            .RequireAuthenticatedUser()
            .RequireRole(
                nameof(PerfilUsuario.Paciente),
                nameof(PerfilUsuario.Profissional),
                nameof(PerfilUsuario.Administrador)));
    }
}
