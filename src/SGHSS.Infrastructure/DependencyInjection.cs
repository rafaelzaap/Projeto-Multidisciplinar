using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SGHSS.Infrastructure.Persistence;

namespace SGHSS.Infrastructure;

public static class InjecaoDeDependencias
{
    public static IServiceCollection AdicionarInfraestrutura(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var cadeiaDeConexao = configuration.GetConnectionString("Postgres");

        if (!string.IsNullOrWhiteSpace(cadeiaDeConexao))
        {
            services.AddDbContext<ContextoSghss>(opcoes =>
                opcoes.UseNpgsql(cadeiaDeConexao));
        }

        return services;
    }
}
