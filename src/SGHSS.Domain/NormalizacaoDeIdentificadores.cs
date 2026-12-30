namespace SGHSS.Domain;

public static class NormalizacaoDeIdentificadores
{
    public static string NormalizarEmail(string valor) => (valor ?? string.Empty).Trim().ToLowerInvariant();

    public static string NormalizarDocumento(string valor) => NormalizarAlfanumerico(valor);

    public static string NormalizarRegistro(string valor) => NormalizarAlfanumerico(valor);

    private static string NormalizarAlfanumerico(string valor)
    {
        return string.Concat((valor ?? string.Empty).Where(char.IsLetterOrDigit)).ToUpperInvariant();
    }
}
