using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SGHSS.Api.Autenticacao;
using SGHSS.Api.Erros;
using SGHSS.Domain.Entidades;
using SGHSS.Domain.Enums;

namespace SGHSS.Api.Tests;

public sealed class TestesDosErrosDaApi : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _fabrica;

    public TestesDosErrosDaApi(WebApplicationFactory<Program> fabrica)
    {
        _fabrica = fabrica.WithWebHostBuilder(configuracao => configuracao.UseEnvironment("Testing"));
    }

    [Fact]
    public async Task Corpo_invalido_deve_retornar_400_no_formato_comum()
    {
        using var cliente = _fabrica.CreateClient();
        using var conteudo = new StringContent("{", Encoding.UTF8, "application/json");

        var resposta = await cliente.PostAsync("/api/v1/auth/login", conteudo);

        await ConferirErroAsync(resposta, HttpStatusCode.BadRequest, "requisicao_invalida");
    }

    [Fact]
    public async Task Token_ausente_deve_retornar_401_no_formato_comum()
    {
        using var cliente = _fabrica.CreateClient();

        var resposta = await cliente.GetAsync("/api/v1/auth/me");

        await ConferirErroAsync(resposta, HttpStatusCode.Unauthorized, "token_ausente");
    }

    [Fact]
    public async Task Falha_interna_deve_retornar_500_sem_expor_detalhes()
    {
        using var cliente = _fabrica.CreateClient();

        var resposta = await cliente.PostAsJsonAsync("/api/v1/auth/login", new { email = "", senha = "" });

        await ConferirErroAsync(resposta, HttpStatusCode.InternalServerError, "erro_interno");
    }

    [Fact]
    public async Task Perfil_sem_permissao_deve_retornar_403_no_formato_comum()
    {
        using var cliente = _fabrica.CreateClient();
        var usuario = new Usuario
        {
            UnidadeId = Guid.NewGuid(),
            Email = "paciente@vidaplus.local",
            Perfil = PerfilUsuario.Paciente,
            SenhaHash = "hash-nao-usado"
        };
        var token = _fabrica.Services.GetRequiredService<ServicoDeTokenJwt>().CriarToken(usuario).Token;
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var resposta = await cliente.PostAsJsonAsync("/api/v1/usuarios", new
        {
            email = "novo@vidaplus.local",
            senha = "senha-segura",
            perfil = PerfilUsuario.Paciente
        });

        await ConferirErroAsync(resposta, HttpStatusCode.Forbidden, "acesso_negado");
    }

    [Fact]
    public async Task Rota_inexistente_deve_retornar_404_no_formato_comum()
    {
        using var cliente = _fabrica.CreateClient();

        var resposta = await cliente.GetAsync("/rota-inexistente");

        await ConferirErroAsync(resposta, HttpStatusCode.NotFound, "nao_encontrado");
    }

    [Theory]
    [InlineData(409, "conflito")]
    [InlineData(422, "regra_de_negocio_invalida")]
    [InlineData(500, "erro_interno")]
    public async Task Demais_status_devem_ter_o_mesmo_formato(int status, string codigo)
    {
        var contexto = new DefaultHttpContext();
        contexto.RequestServices = _fabrica.Services;
        contexto.Response.Body = new MemoryStream();

        await RespostaDeErro.EscreverAsync(contexto, status);

        contexto.Response.Body.Position = 0;
        using var corpo = await JsonDocument.ParseAsync(contexto.Response.Body);
        Assert.Equal(status, contexto.Response.StatusCode);
        ConferirCorpo(corpo.RootElement, codigo, contexto.TraceIdentifier);
    }

    [Fact]
    public void Excecoes_devem_ter_status_previstos_sem_expor_mensagem_interna()
    {
        Assert.Equal(422, RespostaDeErro.Classificar(new ArgumentException("dado sensível")).Status);
        Assert.Equal(500, RespostaDeErro.Classificar(new InvalidOperationException("dado sensível")).Status);
    }

    [Theory]
    [InlineData("ex_consultas_profissional_periodo")]
    [InlineData("ex_consultas_paciente_periodo")]
    public void Violacao_de_agenda_deve_ser_classificada_como_conflito(string nomeDaRestricao)
    {
        var postgres = new PostgresException(
            "violação de exclusão",
            "ERROR",
            "ERROR",
            PostgresErrorCodes.ExclusionViolation,
            null!, null!, 0, 0, null!, null!, null!, null!, null!, null!,
            nomeDaRestricao, null!, null!, null!);

        var resultado = RespostaDeErro.Classificar(new DbUpdateException("conflito de agenda", postgres));

        Assert.Equal(StatusCodes.Status409Conflict, resultado.Status);
        Assert.Equal("consulta_conflitante", resultado.Codigo);
        Assert.Equal("Já existe uma consulta para esse horário.", resultado.Mensagem);
    }

    private static async Task ConferirErroAsync(HttpResponseMessage resposta, HttpStatusCode status, string codigo)
    {
        Assert.Equal(status, resposta.StatusCode);
        Assert.Equal("application/json", resposta.Content.Headers.ContentType?.MediaType);
        using var corpo = await JsonDocument.ParseAsync(await resposta.Content.ReadAsStreamAsync());
        ConferirCorpo(corpo.RootElement, codigo);
    }

    private static void ConferirCorpo(JsonElement corpo, string codigo, string? traceId = null)
    {
        Assert.Equal(4, corpo.EnumerateObject().Count());
        Assert.Equal(codigo, corpo.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(corpo.GetProperty("message").GetString()));
        Assert.Equal(JsonValueKind.Null, corpo.GetProperty("details").ValueKind);
        Assert.False(string.IsNullOrWhiteSpace(corpo.GetProperty("traceId").GetString()));
        if (traceId is not null)
        {
            Assert.Equal(traceId, corpo.GetProperty("traceId").GetString());
        }
    }
}
