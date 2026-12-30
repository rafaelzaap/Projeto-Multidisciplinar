namespace SGHSS.Domain.Entidades;

public abstract class EntidadeBase
{
    protected EntidadeBase()
    {
        Id = Guid.NewGuid();
        CriadoEmUtc = DateTime.UtcNow;
        AtualizadoEmUtc = CriadoEmUtc;
    }

    public Guid Id { get; private set; }
    public DateTime CriadoEmUtc { get; private set; }
    public DateTime AtualizadoEmUtc { get; private set; }

    public void MarcarComoAtualizada(DateTime agoraUtc)
    {
        AtualizadoEmUtc = agoraUtc.Kind == DateTimeKind.Utc
            ? agoraUtc
            : agoraUtc.ToUniversalTime();
    }

    protected void ValidarDadosBase()
    {
        if (Id == Guid.Empty)
        {
            throw new InvalidOperationException("Id da entidade é obrigatório.");
        }

        if (CriadoEmUtc.Kind != DateTimeKind.Utc || AtualizadoEmUtc.Kind != DateTimeKind.Utc)
        {
            throw new InvalidOperationException("As datas da entidade devem estar em UTC.");
        }
    }
}
