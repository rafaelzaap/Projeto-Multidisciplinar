using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using SGHSS.Api.Autenticacao;
using SGHSS.Api.Erros;
using SGHSS.Application;
using SGHSS.Domain.Entidades;
using SGHSS.Infrastructure;
using SGHSS.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AdicionarAplicacao();
builder.Services.AdicionarInfraestrutura(builder.Configuration);
builder.Services.AddSingleton<IPasswordHasher<Usuario>, PasswordHasher<Usuario>>();
builder.Services.AdicionarAutenticacaoJwt(builder.Configuration);
builder.Services.AddScoped<ServicoDeUnidades>();

var app = builder.Build();

app.UseExceptionHandler(tratador => tratador.Run(async contexto =>
{
    var erro = contexto.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>()?.Error;
    var (status, codigo, mensagem) = RespostaDeErro.Classificar(erro ?? new Exception());
    await RespostaDeErro.EscreverAsync(contexto, status, codigo, mensagem);
}));
app.UseStatusCodePages(contexto => RespostaDeErro.EscreverAsync(contexto.HttpContext, contexto.HttpContext.Response.StatusCode));

if (!string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("Postgres")))
{
    await InicializadorDoBanco.InicializarAsync(app.Services, app.Configuration);
}
else if (!app.Environment.IsEnvironment("Testing"))
{
    throw new InvalidOperationException("ConnectionStrings:Postgres não foi configurada.");
}

app.MapGet("/health", ObterSaude);

app.MapGet("/api/v1", ObterVersaoDaApi);
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

var grupoAutenticacao = app.MapGroup("/api/v1/auth");
grupoAutenticacao.MapPost("/login", FazerLoginAsync).AllowAnonymous().RequireRateLimiting("login");
grupoAutenticacao.MapGet("/me", ObterUsuarioAutenticado)
    .RequireAuthorization(PoliticasDeAutorizacao.Autenticado);

app.MapPost("/api/v1/usuarios", CadastrarUsuarioAsync)
    .RequireAuthorization(PoliticasDeAutorizacao.Administrador);
app.MapGet("/api/v1/usuarios/{id:guid}", ObterUsuarioAsync)
    .RequireAuthorization(PoliticasDeAutorizacao.AcessoPorPerfil);
app.MapPut("/api/v1/usuarios/{id:guid}", AtualizarUsuarioAsync)
    .RequireAuthorization(PoliticasDeAutorizacao.Administrador);
app.MapPatch("/api/v1/usuarios/{id:guid}/desativar", DesativarUsuarioAsync)
    .RequireAuthorization(PoliticasDeAutorizacao.Administrador);
app.MapPost("/api/v1/unidades", CadastrarUnidadeAsync)
    .RequireAuthorization(PoliticasDeAutorizacao.Administrador);
app.MapGet("/api/v1/unidades", ListarUnidadesAsync)
    .RequireAuthorization(PoliticasDeAutorizacao.Administrador);
app.MapGet("/api/v1/unidades/{id:guid}", ObterUnidadeAsync)
    .RequireAuthorization(PoliticasDeAutorizacao.Administrador);
app.MapGet("/api/v1/pacientes/{id:guid}", ObterPacienteAsync)
    .RequireAuthorization(PoliticasDeAutorizacao.AcessoPorPerfil);
app.MapGet("/api/v1/consultas", ListarConsultasAsync)
    .RequireAuthorization(PoliticasDeAutorizacao.AcessoPorPerfil);
app.MapGet("/api/v1/consultas/{id:guid}", ObterConsultaAsync)
    .RequireAuthorization(PoliticasDeAutorizacao.AcessoPorPerfil);

app.Run();

static IResult ObterSaude() => Results.Ok(new
{
    status = "ok",
    service = "sghss-api"
});

static IResult ObterVersaoDaApi() => Results.Ok(new
{
    name = "SGHSS VidaPlus API",
    version = "v1"
});

static async Task<IResult> FazerLoginAsync(DadosDeLogin dados, ServicoDeAutenticacao servico, HttpContext contexto, CancellationToken cancelamento)
{
    var validacao = await servico.ValidarLoginAsync(dados, cancelamento);
    if (validacao.Usuario is null || validacao.Erro is not null)
    {
        return RespostaDeErro.Criar(contexto, StatusCodes.Status401Unauthorized, validacao.Erro, ObterMensagemDeLogin(validacao.Erro));
    }

    var token = servico.GerarToken(validacao.Usuario);
    return Results.Ok(new
    {
        token = token.Token,
        tipoToken = token.TipoToken,
        expiraEmUtc = token.ExpiraEmUtc,
        usuario = new { userId = token.UserId, perfil = token.Perfil.ToString(), unidadeId = token.UnidadeId }
    });
}

static IResult ObterUsuarioAutenticado(ClaimsPrincipal usuario) => Results.Ok(new
{
    userId = usuario.FindFirstValue("UserId"),
    perfil = usuario.FindFirstValue("Perfil"),
    unidadeId = usuario.FindFirstValue("UnidadeId")
});

static async Task<IResult> ObterUsuarioAsync(
    Guid id,
    ClaimsPrincipal ator,
    ServicoDeAutorizacaoContextual servico,
    CancellationToken cancelamento)
{
    var resultado = await servico.ObterUsuarioAsync(id, ator, cancelamento);
    return resultado.Resultado switch
    {
        ResultadoDaAutorizacao.Permitido => Results.Ok(resultado.Dados),
        ResultadoDaAutorizacao.Negado => Results.Forbid(),
        ResultadoDaAutorizacao.IdentidadeInvalida => Results.Unauthorized(),
        _ => Results.NotFound()
    };
}

static async Task<IResult> ObterPacienteAsync(
    Guid id,
    ClaimsPrincipal ator,
    ServicoDeAutorizacaoContextual servico,
    CancellationToken cancelamento)
{
    var resultado = await servico.ObterPacienteAsync(id, ator, cancelamento);
    return resultado.Resultado switch
    {
        ResultadoDaAutorizacao.Permitido => Results.Ok(resultado.Dados),
        ResultadoDaAutorizacao.Negado => Results.Forbid(),
        ResultadoDaAutorizacao.IdentidadeInvalida => Results.Unauthorized(),
        _ => Results.NotFound()
    };
}

static async Task<IResult> ObterConsultaAsync(
    Guid id,
    ClaimsPrincipal ator,
    ServicoDeAutorizacaoContextual servico,
    CancellationToken cancelamento)
{
    var resultado = await servico.ObterConsultaAsync(id, ator, cancelamento);
    return resultado.Resultado switch
    {
        ResultadoDaAutorizacao.Permitido => Results.Ok(resultado.Dados),
        ResultadoDaAutorizacao.Negado => Results.Forbid(),
        ResultadoDaAutorizacao.IdentidadeInvalida => Results.Unauthorized(),
        _ => Results.NotFound()
    };
}

static async Task<IResult> ListarConsultasAsync(
    ClaimsPrincipal ator,
    ServicoDeAutorizacaoContextual servico,
    CancellationToken cancelamento)
{
    try
    {
        return Results.Ok(await servico.ListarConsultasAsync(ator, cancelamento));
    }
    catch (UnauthorizedAccessException)
    {
        return Results.Unauthorized();
    }
}

static async Task<IResult> CadastrarUsuarioAsync(
    DadosDeCadastroDeUsuario dados,
    ClaimsPrincipal administrador,
    ServicoDeAutenticacao servico,
    HttpContext contexto,
    CancellationToken cancelamento)
{
    if (!Guid.TryParse(administrador.FindFirstValue("UnidadeId"), out var unidadeId))
    {
        return RespostaDeErro.Criar(contexto, StatusCodes.Status401Unauthorized, "unidade_do_token_invalida");
    }

    var cadastro = await servico.CadastrarAsync(dados, unidadeId, cancelamento);
    if (cadastro.Usuario is null)
    {
        var status = cadastro.Erro == "email_ja_cadastrado" ? StatusCodes.Status409Conflict : StatusCodes.Status400BadRequest;
        return RespostaDeErro.Criar(contexto, status, cadastro.Erro, ObterMensagemDeCadastro(cadastro.Erro));
    }

    return Results.Created($"/api/v1/usuarios/{cadastro.Usuario.Id}", new
    {
        userId = cadastro.Usuario.Id,
        email = cadastro.Usuario.Email,
        perfil = cadastro.Usuario.Perfil.ToString(),
        unidadeId = cadastro.Usuario.UnidadeId,
        ativo = cadastro.Usuario.Ativo
    });
}

static async Task<IResult> AtualizarUsuarioAsync(
    Guid id,
    DadosDeAtualizacaoDeUsuario dados,
    ClaimsPrincipal administrador,
    ServicoDeAutenticacao servico,
    HttpContext contexto,
    CancellationToken cancelamento)
{
    if (!Guid.TryParse(administrador.FindFirstValue("UnidadeId"), out var unidadeId))
    {
        return RespostaDeErro.Criar(contexto, StatusCodes.Status401Unauthorized, "unidade_do_token_invalida");
    }

    var atualizacao = await servico.AtualizarAsync(id, dados, unidadeId, cancelamento);
    if (atualizacao.Usuario is null)
    {
        var status = atualizacao.Erro switch
        {
            "usuario_nao_encontrado" => StatusCodes.Status404NotFound,
            "email_ja_cadastrado" => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest
        };
        return RespostaDeErro.Criar(contexto, status, atualizacao.Erro, ObterMensagemDeAtualizacao(atualizacao.Erro));
    }

    return Results.Ok(ConverterUsuario(atualizacao.Usuario));
}

static async Task<IResult> DesativarUsuarioAsync(
    Guid id,
    ClaimsPrincipal administrador,
    ServicoDeAutenticacao servico,
    HttpContext contexto,
    CancellationToken cancelamento)
{
    if (!Guid.TryParse(administrador.FindFirstValue("UnidadeId"), out var unidadeId))
    {
        return RespostaDeErro.Criar(contexto, StatusCodes.Status401Unauthorized, "unidade_do_token_invalida");
    }

    var desativacao = await servico.DesativarAsync(id, unidadeId, cancelamento);
    return desativacao.Usuario is null
        ? RespostaDeErro.Criar(contexto, StatusCodes.Status404NotFound, desativacao.Erro, "Usuário não encontrado.")
        : Results.Ok(ConverterUsuario(desativacao.Usuario));
}

static async Task<IResult> CadastrarUnidadeAsync(
    DadosDeCadastroDeUnidade dados,
    ClaimsPrincipal administrador,
    ServicoDeUnidades servico,
    HttpContext contexto,
    CancellationToken cancelamento)
{
    var cadastro = await servico.CadastrarAsync(dados, administrador, cancelamento);
    if (cadastro.Unidade is null)
    {
        var status = cadastro.Erro == "acesso_negado"
            ? StatusCodes.Status403Forbidden
            : StatusCodes.Status409Conflict;
        return RespostaDeErro.Criar(contexto, status, cadastro.Erro, ObterMensagemDeUnidade(cadastro.Erro));
    }

    return Results.Created($"/api/v1/unidades/{cadastro.Unidade.Id}", cadastro.Unidade);
}

static async Task<IResult> ListarUnidadesAsync(
    ClaimsPrincipal administrador,
    ServicoDeUnidades servico,
    CancellationToken cancelamento)
{
    try
    {
        return Results.Ok(await servico.ListarAsync(administrador, cancelamento));
    }
    catch (UnauthorizedAccessException)
    {
        return Results.Unauthorized();
    }
}

static async Task<IResult> ObterUnidadeAsync(
    Guid id,
    ClaimsPrincipal administrador,
    ServicoDeUnidades servico,
    CancellationToken cancelamento)
{
    try
    {
        var unidade = await servico.ObterAsync(id, administrador, cancelamento);
        return unidade is null ? Results.NotFound() : Results.Ok(unidade);
    }
    catch (UnauthorizedAccessException)
    {
        return Results.Unauthorized();
    }
}

static object ConverterUsuario(Usuario usuario) => new
{
    userId = usuario.Id,
    email = usuario.Email,
    perfil = usuario.Perfil.ToString(),
    unidadeId = usuario.UnidadeId,
    ativo = usuario.Ativo
};

static string ObterMensagemDeLogin(string? codigo) => codigo switch
{
    "usuario_inativo" => "O usuário está inativo.",
    _ => "E-mail ou senha inválidos."
};

static string ObterMensagemDeCadastro(string? codigo) => codigo switch
{
    "email_ja_cadastrado" => "O e-mail já está cadastrado.",
    "email_e_senha_sao_obrigatorios" => "E-mail e senha são obrigatórios.",
    "email_ou_senha_invalidos" => "E-mail ou senha inválidos.",
    "perfil_invalido" => "O perfil informado é inválido.",
    "unidade_invalida" => "A unidade informada é inválida.",
    _ => "Não foi possível cadastrar o usuário."
};

static string ObterMensagemDeAtualizacao(string? codigo) => codigo switch
{
    "usuario_nao_encontrado" => "Usuário não encontrado.",
    "email_ja_cadastrado" => "O e-mail já está cadastrado.",
    "senha_invalida" => "A senha deve possuir ao menos 8 caracteres.",
    "dados_invalidos" => "Os dados do usuário são inválidos.",
    _ => "Não foi possível atualizar o usuário."
};

static string ObterMensagemDeUnidade(string? codigo) => codigo switch
{
    "unidade_ja_cadastrada" => "A unidade já está cadastrada.",
    "acesso_negado" => "Você não tem permissão para criar unidades.",
    _ => "Não foi possível cadastrar a unidade."
};

public partial class Program;
