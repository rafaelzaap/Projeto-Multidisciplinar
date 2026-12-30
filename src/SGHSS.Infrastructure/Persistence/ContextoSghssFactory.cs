using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SGHSS.Infrastructure.Persistence;

public sealed class ContextoSghssFactory : IDesignTimeDbContextFactory<ContextoSghss>
{
    public ContextoSghss CreateDbContext(string[] args)
    {
        var cadeiaDeConexao = args
            .FirstOrDefault(x => x.StartsWith("--connection=", StringComparison.OrdinalIgnoreCase))?
            .Split('=', 2)[1]
            ?? Environment.GetEnvironmentVariable("ConnectionStrings__Postgres");

        if (string.IsNullOrWhiteSpace(cadeiaDeConexao))
        {
            throw new InvalidOperationException("Informe --connection=... ou ConnectionStrings__Postgres para executar o EF Core.");
        }

        var construtor = new DbContextOptionsBuilder<ContextoSghss>();
        construtor.UseNpgsql(cadeiaDeConexao);
        return new ContextoSghss(construtor.Options);
    }
}
