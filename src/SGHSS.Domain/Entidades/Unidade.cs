namespace SGHSS.Domain.Entidades;

public sealed class Unidade : EntidadeBase
{
    public string Nome { get; set; } = string.Empty;
    public string FusoHorario { get; set; } = string.Empty;
    public bool Ativa { get; set; } = true;
    public ICollection<Usuario> Usuarios { get; } = new List<Usuario>();
    public ICollection<Paciente> Pacientes { get; } = new List<Paciente>();
    public ICollection<Profissional> Profissionais { get; } = new List<Profissional>();
    public ICollection<Consulta> Consultas { get; } = new List<Consulta>();

    public void Validar()
    {
        ValidarDadosBase();
        ValidarTexto(Nome, 160, nameof(Nome));
        ValidarTexto(FusoHorario, 80, nameof(FusoHorario));
    }

    private static void ValidarTexto(string valor, int tamanhoMaximo, string nome)
    {
        if (string.IsNullOrWhiteSpace(valor) || valor.Length > tamanhoMaximo)
        {
            throw new ArgumentException($"{nome} é obrigatório e deve ter até {tamanhoMaximo} caracteres.", nome);
        }
    }
}
