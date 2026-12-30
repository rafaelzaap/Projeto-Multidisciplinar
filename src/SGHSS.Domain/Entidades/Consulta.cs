using SGHSS.Domain.Enums;

namespace SGHSS.Domain.Entidades;

public sealed class Consulta : EntidadeBase
{
    public Guid PacienteId { get; private set; }
    public Guid ProfissionalId { get; private set; }
    public Guid UnidadeId { get; private set; }
    public Guid SolicitanteId { get; private set; }
    public DateTime InicioUtc { get; private set; }
    public DateTime FimUtc { get; private set; }
    public StatusConsulta Status { get; private set; } = StatusConsulta.Agendada;
    public string IdempotencyKey { get; private set; } = string.Empty;
    public Paciente? Paciente { get; private set; }
    public Profissional? Profissional { get; private set; }
    public Unidade? Unidade { get; private set; }

    public static Consulta Criar(
        Paciente paciente,
        Profissional profissional,
        Unidade unidade,
        DateTime inicioUtc,
        DateTime fimUtc,
        string idempotencyKey,
        Guid solicitanteId)
    {
        var consulta = new Consulta
        {
            Paciente = paciente,
            PacienteId = paciente.Id,
            Profissional = profissional,
            ProfissionalId = profissional.Id,
            Unidade = unidade,
            UnidadeId = unidade.Id,
            SolicitanteId = solicitanteId,
            InicioUtc = inicioUtc,
            FimUtc = fimUtc,
            IdempotencyKey = idempotencyKey
        };

        consulta.Validar();
        return consulta;
    }

    public void Validar()
    {
        ValidarDadosBase();
        ValidarIdentificador(PacienteId, nameof(PacienteId));
        ValidarIdentificador(ProfissionalId, nameof(ProfissionalId));
        ValidarIdentificador(UnidadeId, nameof(UnidadeId));
        ValidarIdentificador(SolicitanteId, nameof(SolicitanteId));

        if (Paciente is null || Profissional is null || Unidade is null)
        {
            throw new InvalidOperationException("Paciente, profissional e unidade devem estar carregados.");
        }

        if (Paciente.UnidadeId != UnidadeId || Profissional.UnidadeId != UnidadeId)
        {
            throw new InvalidOperationException("Paciente, profissional e consulta devem pertencer à mesma unidade.");
        }

        if (InicioUtc.Kind != DateTimeKind.Utc || FimUtc.Kind != DateTimeKind.Utc || InicioUtc >= FimUtc)
        {
            throw new ArgumentException("InicioUtc e FimUtc devem estar em UTC, com início anterior ao fim.");
        }

        if (string.IsNullOrWhiteSpace(IdempotencyKey) || IdempotencyKey.Length > 120)
        {
            throw new ArgumentException("IdempotencyKey é obrigatório e deve ter até 120 caracteres.", nameof(IdempotencyKey));
        }

        if (!Enum.IsDefined(Status))
        {
            throw new ArgumentException("Status da consulta inválido.", nameof(Status));
        }
    }

    public void AlterarPeriodo(DateTime inicioUtc, DateTime fimUtc)
    {
        var inicioAnterior = InicioUtc;
        var fimAnterior = FimUtc;
        InicioUtc = inicioUtc;
        FimUtc = fimUtc;

        try
        {
            Validar();
        }
        catch
        {
            InicioUtc = inicioAnterior;
            FimUtc = fimAnterior;
            throw;
        }
    }

    public void Confirmar()
    {
        Validar();
        ValidarEstado(StatusConsulta.Agendada);
        Status = StatusConsulta.Confirmada;
    }

    public void Cancelar()
    {
        Validar();
        if (Status is StatusConsulta.Cancelada or StatusConsulta.Concluida or StatusConsulta.NaoCompareceu)
        {
            throw new InvalidOperationException("A consulta não pode ser cancelada neste estado.");
        }

        Status = StatusConsulta.Cancelada;
    }

    public void Concluir()
    {
        Validar();
        ValidarEstado(StatusConsulta.Confirmada);
        Status = StatusConsulta.Concluida;
    }

    public void RegistrarNaoComparecimento()
    {
        Validar();
        ValidarEstado(StatusConsulta.Confirmada);
        Status = StatusConsulta.NaoCompareceu;
    }

    private void ValidarEstado(StatusConsulta estadoEsperado)
    {
        if (Status != estadoEsperado)
        {
            throw new InvalidOperationException($"A transição exige o estado {estadoEsperado}.");
        }
    }

    private static void ValidarIdentificador(Guid valor, string nome)
    {
        if (valor == Guid.Empty)
        {
            throw new ArgumentException($"{nome} é obrigatório.", nome);
        }
    }
}
