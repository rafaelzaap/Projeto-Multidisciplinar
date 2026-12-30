namespace SGHSS.Api.Autenticacao;

public sealed class ConfiguracaoJwt
{
    public const string Secao = "Jwt";

    public string Chave { get; set; } = string.Empty;
    public string Emissor { get; set; } = string.Empty;
    public string Audiencia { get; set; } = string.Empty;
    public int DuracaoEmMinutos { get; set; } = 60;
}
