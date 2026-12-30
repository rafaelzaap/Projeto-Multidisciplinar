using SGHSS.Domain.Enums;
using SGHSS.Domain;

namespace SGHSS.Domain.Entidades;

public sealed class Usuario : EntidadeBase
{
    public Guid UnidadeId { get; set; }
    private string _email = string.Empty;
    public string Email
    {
        get => _email;
        set => _email = NormalizacaoDeIdentificadores.NormalizarEmail(value);
    }
    public string SenhaHash { get; set; } = string.Empty;
    public PerfilUsuario Perfil { get; set; }
    public bool Ativo { get; set; } = true;
    public Unidade? Unidade { get; set; }

    public void Validar()
    {
        ValidarDadosBase();
        if (UnidadeId == Guid.Empty)
        {
            throw new ArgumentException("UnidadeId é obrigatório.", nameof(UnidadeId));
        }

        if (string.IsNullOrWhiteSpace(Email) || Email.Length > 180 || !Email.Contains('@'))
        {
            throw new ArgumentException("Email deve ser válido e ter até 180 caracteres.", nameof(Email));
        }

        if (string.IsNullOrWhiteSpace(SenhaHash))
        {
            throw new ArgumentException("SenhaHash é obrigatório.", nameof(SenhaHash));
        }

        if (!Enum.IsDefined(Perfil))
        {
            throw new ArgumentException("Perfil de usuário inválido.", nameof(Perfil));
        }
    }
}
