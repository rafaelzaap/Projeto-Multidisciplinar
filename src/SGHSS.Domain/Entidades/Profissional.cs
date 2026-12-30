namespace SGHSS.Domain.Entidades;

public sealed class Profissional : EntidadeBase
{
    public Guid UsuarioId { get; set; }
    public Guid UnidadeId { get; set; }
    public string Nome { get; set; } = string.Empty;
    private string _registro = string.Empty;
    public string Registro
    {
        get => _registro;
        set => _registro = SGHSS.Domain.NormalizacaoDeIdentificadores.NormalizarRegistro(value);
    }
    public string Especialidade { get; set; } = string.Empty;
    public Usuario? Usuario { get; set; }
    public Unidade? Unidade { get; set; }

    public void Validar()
    {
        ValidarDadosBase();
        ValidarIdentificador(UsuarioId, nameof(UsuarioId));
        ValidarIdentificador(UnidadeId, nameof(UnidadeId));
        ValidarTexto(Nome, 180, nameof(Nome));
        ValidarTexto(Registro, 60, nameof(Registro));
        ValidarTexto(Especialidade, 120, nameof(Especialidade));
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
