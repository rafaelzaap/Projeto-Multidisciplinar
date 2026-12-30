using SGHSS.Domain.Entidades;
using SGHSS.Domain.Enums;

namespace SGHSS.Api.Tests;

public sealed class EntidadesDoDominioTests
{
    [Fact]
    public void Consulta_deve_permitir_transicao_de_agendada_para_confirmada_e_concluida()
    {
        var consulta = CriarConsultaValida();

        consulta.Confirmar();
        consulta.Concluir();

        Assert.Equal(StatusConsulta.Concluida, consulta.Status);
    }

    [Fact]
    public void Consulta_deve_rejeitar_periodo_fora_de_utc_ou_invertido()
    {
        var consulta = CriarConsultaValida();

        Assert.Throws<ArgumentException>(() =>
            consulta.AlterarPeriodo(consulta.InicioUtc, consulta.InicioUtc.AddMinutes(-1)));
    }

    [Fact]
    public void Paciente_deve_rejeitar_data_de_nascimento_no_futuro()
    {
        var paciente = new Paciente
        {
            UnidadeId = Guid.NewGuid(),
            Nome = "Paciente de teste",
            Documento = "12345678900",
            DataNascimento = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1))
        };

        Assert.Throws<ArgumentException>(() => paciente.Validar());
    }

    [Fact]
    public void Identificadores_devem_ser_normalizados_antes_da_persistencia()
    {
        var usuario = new Usuario { Email = "  ADMIN@VIDAPLUS.LOCAL " };
        var paciente = new Paciente { Documento = "123.456.789-00" };
        var profissional = new Profissional { Registro = "crm-sp 12345" };

        Assert.Equal("admin@vidaplus.local", usuario.Email);
        Assert.Equal("12345678900", paciente.Documento);
        Assert.Equal("CRMSP12345", profissional.Registro);
    }

    [Fact]
    public void Consulta_deve_rejeitar_paciente_de_unidade_diferente()
    {
        var unidadeDaConsulta = CriarUnidade();
        var paciente = CriarPaciente(unidadeDaConsulta);
        var profissional = CriarProfissional(unidadeDaConsulta);
        paciente.UnidadeId = Guid.NewGuid();
        var inicio = DateTime.UtcNow.AddDays(1);

        Assert.Throws<InvalidOperationException>(() => Consulta.Criar(
            paciente,
            profissional,
            unidadeDaConsulta,
            inicio,
            inicio.AddHours(1),
            "teste-unidade-diferente",
            profissional.UsuarioId));
    }

    private static Consulta CriarConsultaValida()
    {
        var unidade = CriarUnidade();
        var paciente = CriarPaciente(unidade);
        var profissional = CriarProfissional(unidade);
        var inicio = DateTime.SpecifyKind(DateTime.UtcNow.AddDays(1), DateTimeKind.Utc);

        return Consulta.Criar(
            paciente,
            profissional,
            unidade,
            inicio,
            inicio.AddHours(1),
            "teste-consulta-001",
            profissional.UsuarioId);
    }

    private static Unidade CriarUnidade()
    {
        return new Unidade
        {
            Nome = "Unidade de teste",
            FusoHorario = "America/Sao_Paulo"
        };
    }

    private static Paciente CriarPaciente(Unidade unidade)
    {
        return new Paciente
        {
            UnidadeId = unidade.Id,
            Nome = "Paciente de teste",
            Documento = Guid.NewGuid().ToString("N"),
            DataNascimento = new DateOnly(1990, 1, 1)
        };
    }

    private static Profissional CriarProfissional(Unidade unidade)
    {
        return new Profissional
        {
            UsuarioId = Guid.NewGuid(),
            UnidadeId = unidade.Id,
            Nome = "Profissional de teste",
            Registro = Guid.NewGuid().ToString("N"),
            Especialidade = "Clínica geral"
        };
    }
}
