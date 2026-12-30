namespace SGHSS.Domain.Entidades;

public sealed class Auditoria : EntidadeBase
{
    public Guid? UsuarioId { get; set; }
    public Guid UnidadeId { get; set; }
    public Guid RecursoId { get; set; }
    public string Acao { get; set; } = string.Empty;
    public string Recurso { get; set; } = string.Empty;
    public string Resultado { get; set; } = string.Empty;
    public Usuario? Usuario { get; set; }
    public Unidade? Unidade { get; set; }
    public void Validar()
    {
        ValidarDadosBase();
        if (UnidadeId == Guid.Empty)
        {
            throw new ArgumentException("UnidadeId é obrigatório.", nameof(UnidadeId));
        }

        if (RecursoId == Guid.Empty)
        {
            throw new ArgumentException("RecursoId é obrigatório.", nameof(RecursoId));
        }

        ValidarTexto(Acao, 100, nameof(Acao));
        ValidarTexto(Recurso, 160, nameof(Recurso));
        ValidarTexto(Resultado, 40, nameof(Resultado));

        if (CriadoEmUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("CriadoEmUtc deve estar em UTC.", nameof(CriadoEmUtc));
        }
    }

    private static void ValidarTexto(string valor, int tamanhoMaximo, string nome)
    {
        if (string.IsNullOrWhiteSpace(valor) || valor.Length > tamanhoMaximo)
        {
            throw new ArgumentException($"{nome} é obrigatório e deve ter até {tamanhoMaximo} caracteres.", nome);
        }
    }
}
