using Microsoft.EntityFrameworkCore;

namespace SGHSS.Infrastructure.Persistence;

public sealed class ContextoSghss(DbContextOptions<ContextoSghss> opcoes) : DbContext(opcoes)
{
}
