namespace SGHSS.Domain.Entidades;

public sealed class Paciente : EntidadeBase
{
    public Guid? UsuarioId { get; set; }
    public Guid UnidadeId { get; set; }
    public string Nome { get; set; } = string.Empty;
    private string _documento = string.Empty;
    public string Documento
    {
        get => _documento;
        set => _documento = SGHSS.Domain.NormalizacaoDeIdentificadores.NormalizarDocumento(value);
    }
    public DateOnly DataNascimento { get; set; }
    public Usuario? Usuario { get; set; }
    public Unidade? Unidade { get; set; }

    public void Validar()
    {
        ValidarDadosBase();
        ValidarIdentificador(UnidadeId, nameof(UnidadeId));
        ValidarTexto(Nome, 180, nameof(Nome));
        ValidarTexto(Documento, 30, nameof(Documento));

        if (DataNascimento == default || DataNascimento > DateOnly.FromDateTime(DateTime.UtcNow))
        {
            throw new ArgumentException("DataNascimento não pode estar no futuro.", nameof(DataNascimento));
        }
    }

    private static void ValidarIdentificador(Guid valor, string nome)
    {
        if (valor == Guid.Empty)
        {
            throw new ArgumentException($"{nome} é obrigatório.", nome);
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
