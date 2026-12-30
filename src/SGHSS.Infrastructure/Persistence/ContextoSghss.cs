using Microsoft.EntityFrameworkCore;
using SGHSS.Domain.Entidades;
using SGHSS.Domain.Enums;

namespace SGHSS.Infrastructure.Persistence;

public sealed class ContextoSghss(DbContextOptions<ContextoSghss> opcoes) : DbContext(opcoes)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();
    public DbSet<Unidade> Unidades => Set<Unidade>();
    public DbSet<Paciente> Pacientes => Set<Paciente>();
    public DbSet<Profissional> Profissionais => Set<Profissional>();
    public DbSet<Consulta> Consultas => Set<Consulta>();
    public DbSet<Auditoria> Auditorias => Set<Auditoria>();

    protected override void OnModelCreating(ModelBuilder modelo)
    {
        modelo.HasPostgresExtension("btree_gist");

        ConfigurarEntidadeBase<Unidade>(modelo.Entity<Unidade>());
        modelo.Entity<Unidade>(entidade =>
        {
            entidade.ToTable("unidades");
            entidade.Property(x => x.Nome).HasMaxLength(160).IsRequired();
            entidade.Property(x => x.FusoHorario).HasMaxLength(80).IsRequired();
            entidade.Property(x => x.Ativa).IsRequired();
            entidade.HasIndex(x => x.Nome).IsUnique();
        });

        ConfigurarEntidadeBase<Usuario>(modelo.Entity<Usuario>());
        modelo.Entity<Usuario>(entidade =>
        {
            entidade.ToTable("usuarios");
            entidade.Property(x => x.Email).HasMaxLength(180).IsRequired();
            entidade.Property(x => x.SenhaHash).HasMaxLength(500).IsRequired();
            entidade.Property(x => x.Perfil).HasConversion<int>().IsRequired();
            entidade.Property(x => x.Ativo).IsRequired();
            entidade.HasIndex(x => x.Email).IsUnique();
            entidade.HasIndex(x => new { x.Id, x.UnidadeId }).IsUnique();
            entidade.HasOne(x => x.Unidade).WithMany(x => x.Usuarios)
                .HasForeignKey(x => x.UnidadeId).OnDelete(DeleteBehavior.Restrict);
        });

        ConfigurarEntidadeBase<Paciente>(modelo.Entity<Paciente>());
        modelo.Entity<Paciente>(entidade =>
        {
            entidade.ToTable("pacientes");
            entidade.Property(x => x.Nome).HasMaxLength(180).IsRequired();
            entidade.Property(x => x.Documento).HasMaxLength(30).IsRequired();
            entidade.Property(x => x.DataNascimento).HasColumnType("date").IsRequired();
            entidade.HasIndex(x => x.Documento).IsUnique();
            entidade.HasIndex(x => new { x.Id, x.UnidadeId }).IsUnique();
            entidade.HasOne(x => x.Unidade).WithMany(x => x.Pacientes)
                .HasForeignKey(x => x.UnidadeId).OnDelete(DeleteBehavior.Restrict);
            entidade.HasOne(x => x.Usuario).WithOne()
                .HasForeignKey<Paciente>(x => new { x.UsuarioId, x.UnidadeId })
                .HasPrincipalKey<Usuario>(x => new { x.Id, x.UnidadeId }).OnDelete(DeleteBehavior.Restrict);
        });

        ConfigurarEntidadeBase<Profissional>(modelo.Entity<Profissional>());
        modelo.Entity<Profissional>(entidade =>
        {
            entidade.ToTable("profissionais");
            entidade.Property(x => x.Nome).HasMaxLength(180).IsRequired();
            entidade.Property(x => x.Registro).HasMaxLength(60).IsRequired();
            entidade.Property(x => x.Especialidade).HasMaxLength(120).IsRequired();
            entidade.HasIndex(x => x.Registro).IsUnique();
            entidade.HasIndex(x => new { x.Id, x.UnidadeId }).IsUnique();
            entidade.HasOne(x => x.Unidade).WithMany(x => x.Profissionais)
                .HasForeignKey(x => x.UnidadeId).OnDelete(DeleteBehavior.Restrict);
            entidade.HasOne(x => x.Usuario).WithOne()
                .HasForeignKey<Profissional>(x => new { x.UsuarioId, x.UnidadeId })
                .HasPrincipalKey<Usuario>(x => new { x.Id, x.UnidadeId }).OnDelete(DeleteBehavior.Restrict);
        });

        ConfigurarEntidadeBase<Consulta>(modelo.Entity<Consulta>());
        modelo.Entity<Consulta>(entidade =>
        {
            entidade.ToTable("consultas");
            entidade.Property(x => x.InicioUtc).HasColumnType("timestamp with time zone").IsRequired();
            entidade.Property(x => x.FimUtc).HasColumnType("timestamp with time zone").IsRequired();
            entidade.Property(x => x.Status).HasConversion<int>().IsRequired();
            entidade.Property(x => x.IdempotencyKey).HasMaxLength(120).IsRequired();
            entidade.HasIndex(x => new { x.SolicitanteId, x.UnidadeId, x.IdempotencyKey }).IsUnique();
            entidade.HasIndex(x => new { x.UnidadeId, x.InicioUtc, x.FimUtc });
            entidade.HasOne(x => x.Unidade).WithMany(x => x.Consultas)
                .HasForeignKey(x => x.UnidadeId).OnDelete(DeleteBehavior.Restrict);
            entidade.HasOne(x => x.Paciente).WithMany()
                .HasForeignKey(x => new { x.PacienteId, x.UnidadeId })
                .HasPrincipalKey(x => new { x.Id, x.UnidadeId }).OnDelete(DeleteBehavior.Restrict);
            entidade.HasOne(x => x.Profissional).WithMany()
                .HasForeignKey(x => new { x.ProfissionalId, x.UnidadeId })
                .HasPrincipalKey(x => new { x.Id, x.UnidadeId }).OnDelete(DeleteBehavior.Restrict);
            entidade.HasOne<Usuario>().WithMany()
                .HasForeignKey(x => new { x.SolicitanteId, x.UnidadeId })
                .HasPrincipalKey(x => new { x.Id, x.UnidadeId }).OnDelete(DeleteBehavior.Restrict);
        });

        ConfigurarEntidadeBase<Auditoria>(modelo.Entity<Auditoria>());
        modelo.Entity<Auditoria>(entidade =>
        {
            entidade.ToTable("auditorias");
            entidade.Property(x => x.Acao).HasMaxLength(100).IsRequired();
            entidade.Property(x => x.Recurso).HasMaxLength(160).IsRequired();
            entidade.Property(x => x.Resultado).HasMaxLength(40).IsRequired();
            entidade.HasIndex(x => new { x.UnidadeId, x.CriadoEmUtc });
            entidade.HasOne(x => x.Usuario).WithMany()
                .HasForeignKey(x => new { x.UsuarioId, x.UnidadeId })
                .HasPrincipalKey(x => new { x.Id, x.UnidadeId }).OnDelete(DeleteBehavior.Restrict);
            entidade.HasOne(x => x.Unidade).WithMany().HasForeignKey(x => x.UnidadeId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigurarEntidadeBase<TEntity>(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<TEntity> entidade)
        where TEntity : EntidadeBase
    {
        entidade.HasKey(x => x.Id);
        entidade.Property(x => x.Id).ValueGeneratedNever();
        entidade.Property(x => x.CriadoEmUtc).HasColumnType("timestamp with time zone").IsRequired();
        entidade.Property(x => x.AtualizadoEmUtc).HasColumnType("timestamp with time zone").IsRequired();
    }
}
