using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace SGHSS.Api.Erros;

public static class RespostaDeErro
{
    public static IResult Criar(HttpContext contexto, int status, string? codigo = null, string? mensagem = null, object? detalhes = null)
    {
        var (codigoPadrao, mensagemPadrao) = ObterPadrao(status);
        return Results.Json(new
        {
            code = codigo ?? codigoPadrao,
            message = mensagem ?? mensagemPadrao,
            details = detalhes,
            traceId = contexto.TraceIdentifier
        }, statusCode: status);
    }

    public static Task EscreverAsync(HttpContext contexto, int status, string? codigo = null, string? mensagem = null)
        => Criar(contexto, status, codigo, mensagem).ExecuteAsync(contexto);

    public static (int Status, string? Codigo, string? Mensagem) Classificar(Exception erro)
    {
        if (erro is DbUpdateException { InnerException: PostgresException postgres } &&
            postgres.SqlState == PostgresErrorCodes.ExclusionViolation &&
            postgres.ConstraintName is "ex_consultas_profissional_periodo" or "ex_consultas_paciente_periodo")
        {
            return (StatusCodes.Status409Conflict, "consulta_conflitante", "Já existe uma consulta para esse horário.");
        }

        return erro switch
        {
            BadHttpRequestException requisicao => (requisicao.StatusCode, null, null),
            UnauthorizedAccessException => (StatusCodes.Status401Unauthorized, null, null),
            ArgumentException => (StatusCodes.Status422UnprocessableEntity, null, null),
            _ => (StatusCodes.Status500InternalServerError, null, null)
        };
    }

    private static (string Codigo, string Mensagem) ObterPadrao(int status) => status switch
    {
        StatusCodes.Status400BadRequest => ("requisicao_invalida", "A requisição é inválida."),
        StatusCodes.Status401Unauthorized => ("nao_autenticado", "Autenticação necessária."),
        StatusCodes.Status403Forbidden => ("acesso_negado", "Você não tem permissão para esta operação."),
        StatusCodes.Status404NotFound => ("nao_encontrado", "Recurso não encontrado."),
        StatusCodes.Status409Conflict => ("conflito", "A operação está em conflito com o estado atual."),
        StatusCodes.Status422UnprocessableEntity => ("regra_de_negocio_invalida", "A operação viola uma regra de negócio."),
        StatusCodes.Status500InternalServerError => ("erro_interno", "Ocorreu um erro interno."),
        StatusCodes.Status429TooManyRequests => ("limite_de_requisicoes", "Limite de requisições excedido."),
        _ => ("erro_http", "Não foi possível concluir a requisição.")
    };
}
