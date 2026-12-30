using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using SGHSS.Domain.Entidades;
using SGHSS.Domain.Enums;
using SGHSS.Infrastructure.Persistence;

namespace SGHSS.Api.Autenticacao;

public enum ResultadoDaAutorizacao
{
    Permitido,
    Negado,
    NaoEncontrado,
    IdentidadeInvalida
}

public sealed record ResultadoDeAcesso<T>(ResultadoDaAutorizacao Resultado, T? Dados = null)
    where T : class;

public sealed record DadosDoUsuario(Guid UserId, string Email, PerfilUsuario Perfil, Guid UnidadeId, bool Ativo);

public sealed record DadosDoPaciente(
    Guid Id,
    Guid? UsuarioId,
    string Nome,
    string Documento,
    DateOnly DataNascimento,
    Guid UnidadeId);

public sealed record DadosDaConsulta(
    Guid Id,
    Guid PacienteId,
    Guid ProfissionalId,
    Guid UnidadeId,
    DateTime InicioUtc,
    DateTime FimUtc,
    StatusConsulta Status);

public sealed class ServicoDeAutorizacaoContextual(ContextoSghss contexto)
{
    public async Task<ResultadoDeAcesso<DadosDoUsuario>> ObterUsuarioAsync(
        Guid id,
        ClaimsPrincipal ator,
        CancellationToken cancelamento)
    {
        var identidade = ObterIdentidade(ator);
        if (identidade is null)
        {
            return new(ResultadoDaAutorizacao.IdentidadeInvalida);
        }

        if (identidade.Perfil != PerfilUsuario.Administrador && identidade.UserId != id)
        {
            return new(ResultadoDaAutorizacao.Negado);
        }

        var usuario = await contexto.Usuarios.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id && x.UnidadeId == identidade.UnidadeId, cancelamento);
        return usuario is null
            ? new(ResultadoDaAutorizacao.NaoEncontrado)
            : new(ResultadoDaAutorizacao.Permitido, new DadosDoUsuario(
                usuario.Id, usuario.Email, usuario.Perfil, usuario.UnidadeId, usuario.Ativo));
    }

    public async Task<ResultadoDeAcesso<DadosDoPaciente>> ObterPacienteAsync(
        Guid id,
        ClaimsPrincipal ator,
        CancellationToken cancelamento)
    {
        var identidade = ObterIdentidade(ator);
        if (identidade is null)
        {
            return new(ResultadoDaAutorizacao.IdentidadeInvalida);
        }

        var paciente = await contexto.Pacientes.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id && x.UnidadeId == identidade.UnidadeId, cancelamento);
        if (paciente is null)
        {
            return new(ResultadoDaAutorizacao.NaoEncontrado);
        }

        var autorizado = identidade.Perfil switch
        {
            PerfilUsuario.Administrador => true,
            PerfilUsuario.Paciente => paciente.UsuarioId == identidade.UserId,
            PerfilUsuario.Profissional => await contexto.Profissionais.AsNoTracking()
                .Where(x => x.UsuarioId == identidade.UserId && x.UnidadeId == identidade.UnidadeId)
                .SelectMany(x => contexto.Consultas.Where(c => c.ProfissionalId == x.Id && c.UnidadeId == identidade.UnidadeId))
                .AnyAsync(x => x.PacienteId == id, cancelamento),
            _ => false
        };

        return autorizado
            ? new(ResultadoDaAutorizacao.Permitido, new DadosDoPaciente(
                paciente.Id, paciente.UsuarioId, paciente.Nome, paciente.Documento,
                paciente.DataNascimento, paciente.UnidadeId))
            : new(ResultadoDaAutorizacao.Negado);
    }

    public async Task<ResultadoDeAcesso<DadosDaConsulta>> ObterConsultaAsync(
        Guid id,
        ClaimsPrincipal ator,
        CancellationToken cancelamento)
    {
        var identidade = ObterIdentidade(ator);
        if (identidade is null)
        {
            return new(ResultadoDaAutorizacao.IdentidadeInvalida);
        }

        var consulta = await contexto.Consultas.AsNoTracking()
            .Include(x => x.Paciente)
            .Include(x => x.Profissional)
            .SingleOrDefaultAsync(x => x.Id == id && x.UnidadeId == identidade.UnidadeId, cancelamento);
        if (consulta is null)
        {
            return new(ResultadoDaAutorizacao.NaoEncontrado);
        }

        var autorizado = identidade.Perfil switch
        {
            PerfilUsuario.Administrador => true,
            PerfilUsuario.Paciente => consulta.Paciente?.UsuarioId == identidade.UserId,
            PerfilUsuario.Profissional => consulta.Profissional?.UsuarioId == identidade.UserId,
            _ => false
        };

        return autorizado
            ? new(ResultadoDaAutorizacao.Permitido, Converter(consulta))
            : new(ResultadoDaAutorizacao.Negado);
    }

    public async Task<IReadOnlyList<DadosDaConsulta>> ListarConsultasAsync(
        ClaimsPrincipal ator,
        CancellationToken cancelamento)
    {
        var identidade = ObterIdentidade(ator)
            ?? throw new UnauthorizedAccessException("A identidade do token é inválida.");

        var consultas = contexto.Consultas.AsNoTracking()
            .Where(x => x.UnidadeId == identidade.UnidadeId);
        consultas = identidade.Perfil switch
        {
            PerfilUsuario.Administrador => consultas,
            PerfilUsuario.Paciente => consultas.Where(x => x.Paciente!.UsuarioId == identidade.UserId),
            PerfilUsuario.Profissional => consultas.Where(x => x.Profissional!.UsuarioId == identidade.UserId),
            _ => consultas.Where(_ => false)
        };

        return await consultas.OrderBy(x => x.InicioUtc)
            .Select(x => new DadosDaConsulta(
                x.Id, x.PacienteId, x.ProfissionalId, x.UnidadeId,
                x.InicioUtc, x.FimUtc, x.Status))
            .ToListAsync(cancelamento);
    }

    private static Identidade? ObterIdentidade(ClaimsPrincipal ator)
    {
        return Guid.TryParse(ator.FindFirstValue("UserId"), out var userId) &&
               Guid.TryParse(ator.FindFirstValue("UnidadeId"), out var unidadeId) &&
               Enum.TryParse<PerfilUsuario>(ator.FindFirstValue("Perfil"), out var perfil)
            ? new Identidade(userId, unidadeId, perfil)
            : null;
    }

    private static DadosDaConsulta Converter(Consulta consulta) => new(
        consulta.Id, consulta.PacienteId, consulta.ProfissionalId, consulta.UnidadeId,
        consulta.InicioUtc, consulta.FimUtc, consulta.Status);

    private sealed record Identidade(Guid UserId, Guid UnidadeId, PerfilUsuario Perfil);
}
