using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SGHSS.Domain.Entidades;
using SGHSS.Domain.Enums;

namespace SGHSS.Infrastructure.Persistence;

public static class InicializadorDoBanco
{
    public static async Task InicializarAsync(IServiceProvider servicos, IConfiguration configuracao)
    {
        await using var escopo = servicos.CreateAsyncScope();
        var contexto = escopo.ServiceProvider.GetRequiredService<ContextoSghss>();
        await contexto.Database.OpenConnectionAsync();
        await using var transacao = await contexto.Database.BeginTransactionAsync();
        await contexto.Database.ExecuteSqlRawAsync("SELECT pg_advisory_xact_lock(hashtextextended('sghss:inicializacao', 0));");
        await contexto.Database.MigrateAsync();

        var email = configuracao["AdministradorInicial:Email"];
        var senha = configuracao["AdministradorInicial:Senha"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(senha))
        {
            throw new InvalidOperationException("AdministradorInicial:Email e AdministradorInicial:Senha devem ser configurados.");
        }

        var usuarioExistente = await contexto.Usuarios.SingleOrDefaultAsync(x => x.Email == email);
        if (usuarioExistente is not null)
        {
            var unidadeExistente = await contexto.Unidades.SingleAsync(x => x.Id == usuarioExistente.UnidadeId);
            if (usuarioExistente.Perfil != PerfilUsuario.Administrador || !usuarioExistente.Ativo || unidadeExistente.Nome != "VidaPlus - Unidade Principal")
            {
                throw new InvalidOperationException($"O e-mail do administrador inicial já está associado a um usuário incompatível: {email}.");
            }

            await transacao.CommitAsync();
            return;
        }

        var unidade = await contexto.Unidades.SingleOrDefaultAsync(x => x.Nome == "VidaPlus - Unidade Principal");
        if (unidade is null)
        {
            unidade = new Unidade { Nome = "VidaPlus - Unidade Principal", FusoHorario = "America/Sao_Paulo" };
            contexto.Unidades.Add(unidade);
        }

        var administrador = new Usuario
        {
            Unidade = unidade,
            UnidadeId = unidade.Id,
            Email = email,
            Perfil = PerfilUsuario.Administrador
        };
        administrador.SenhaHash = new PasswordHasher<Usuario>().HashPassword(administrador, senha);
        contexto.Usuarios.Add(administrador);
        await contexto.SaveChangesAsync();
        await transacao.CommitAsync();
    }
}
