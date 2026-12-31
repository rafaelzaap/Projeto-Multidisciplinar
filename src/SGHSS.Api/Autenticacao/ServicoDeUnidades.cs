using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SGHSS.Domain.Entidades;
using SGHSS.Infrastructure.Persistence;

namespace SGHSS.Api.Autenticacao;

public sealed record DadosDeCadastroDeUnidade(string Nome, string FusoHorario);

public sealed record DadosDaUnidade(Guid Id, string Nome, string FusoHorario, bool Ativa);

public sealed class ServicoDeUnidades(ContextoSghss contexto)
{
    public async Task<(DadosDaUnidade? Unidade, string? Erro)> CadastrarAsync(
        DadosDeCadastroDeUnidade dados,
        ClaimsPrincipal administrador,
        CancellationToken cancelamento)
    {
        if (!AdministradorDaUnidade(administrador))
        {
            return (null, "acesso_negado");
        }

        var unidade = new Unidade
        {
            Nome = dados.Nome?.Trim() ?? string.Empty,
            FusoHorario = dados.FusoHorario?.Trim() ?? string.Empty
        };
        unidade.Validar();

        if (await contexto.Unidades.AnyAsync(x => x.Nome == unidade.Nome, cancelamento))
        {
            return (null, "unidade_ja_cadastrada");
        }

        contexto.Unidades.Add(unidade);
        try
        {
            await contexto.SaveChangesAsync(cancelamento);
        }
        catch (DbUpdateException erro) when (erro.InnerException is PostgresException postgres &&
                                             postgres.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return (null, "unidade_ja_cadastrada");
        }

        return (Converter(unidade), null);
    }

    public async Task<IReadOnlyList<DadosDaUnidade>> ListarAsync(
        ClaimsPrincipal administrador,
        CancellationToken cancelamento)
    {
        ObterUnidadeDoAdministrador(administrador);
        return await contexto.Unidades.AsNoTracking()
            .Where(x => x.Ativa)
            .OrderBy(x => x.Nome)
            .Select(x => new DadosDaUnidade(x.Id, x.Nome, x.FusoHorario, x.Ativa))
            .ToListAsync(cancelamento);
    }

    public async Task<DadosDaUnidade?> ObterAsync(
        Guid id,
        ClaimsPrincipal administrador,
        CancellationToken cancelamento)
    {
        ObterUnidadeDoAdministrador(administrador);
        return await contexto.Unidades.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new DadosDaUnidade(x.Id, x.Nome, x.FusoHorario, x.Ativa))
            .SingleOrDefaultAsync(cancelamento);
    }

    private static bool AdministradorDaUnidade(ClaimsPrincipal ator)
        => ator.FindFirstValue("Perfil") == nameof(SGHSS.Domain.Enums.PerfilUsuario.Administrador) &&
           Guid.TryParse(ator.FindFirstValue("UnidadeId"), out _);

    private static Guid ObterUnidadeDoAdministrador(ClaimsPrincipal ator)
    {
        if (!AdministradorDaUnidade(ator) || !Guid.TryParse(ator.FindFirstValue("UnidadeId"), out var unidadeId))
        {
            throw new UnauthorizedAccessException("A identidade do administrador é inválida.");
        }

        return unidadeId;
    }

    private static DadosDaUnidade Converter(Unidade unidade) =>
        new(unidade.Id, unidade.Nome, unidade.FusoHorario, unidade.Ativa);
}
