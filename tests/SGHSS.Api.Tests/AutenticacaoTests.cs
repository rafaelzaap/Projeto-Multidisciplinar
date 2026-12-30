using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using SGHSS.Api.Autenticacao;
using SGHSS.Domain.Entidades;
using SGHSS.Domain.Enums;

namespace SGHSS.Api.Tests;

public sealed class TestesDeAutenticacao : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _fabrica;

    public TestesDeAutenticacao(WebApplicationFactory<Program> fabrica)
    {
        _fabrica = fabrica.WithWebHostBuilder(configuracao => configuracao
            .UseEnvironment("Testing"));
    }

    [Fact]
    public async Task UsuarioAutenticado_deve_ser_identificado_pelos_claims()
    {
        using var cliente = _fabrica.CreateClient();
        var usuario = new Usuario
        {
            UnidadeId = Guid.NewGuid(),
            Email = "profissional@vidaplus.local",
            Perfil = PerfilUsuario.Profissional,
            SenhaHash = "hash-nao-usado"
        };
        var servico = _fabrica.Services.GetRequiredService<ServicoDeTokenJwt>();
        var token = servico.CriarToken(usuario).Token;
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var resposta = await cliente.GetFromJsonAsync<ClaimsDaResposta>("/api/v1/auth/me");

        Assert.Equal(usuario.Id.ToString(), resposta!.UserId);
        Assert.Equal(nameof(PerfilUsuario.Profissional), resposta.Perfil);
        Assert.Equal(usuario.UnidadeId.ToString(), resposta.UnidadeId);
    }

    [Fact]
    public async Task Token_ausente_deve_retornar_401_com_codigo()
    {
        using var cliente = _fabrica.CreateClient();

        var resposta = await cliente.GetAsync("/api/v1/auth/me");
        var corpo = await resposta.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
        Assert.Contains("token_ausente", corpo);
    }

    [Fact]
    public async Task Token_invalido_deve_retornar_401_com_codigo()
    {
        using var cliente = _fabrica.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "token-invalido");

        var resposta = await cliente.GetAsync("/api/v1/auth/me");
        var corpo = await resposta.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
        Assert.Contains("token_invalido", corpo);
    }

    [Fact]
    public async Task Token_expirado_deve_retornar_401_com_codigo()
    {
        using var cliente = _fabrica.CreateClient();
        var opcoes = _fabrica.Services.GetRequiredService<IOptions<ConfiguracaoJwt>>().Value;
        var chave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(opcoes.Chave));
        var token = new JwtSecurityToken(
            issuer: opcoes.Emissor,
            audience: opcoes.Audiencia,
            claims: new[] { new Claim("UserId", Guid.NewGuid().ToString()) },
            expires: DateTime.UtcNow.AddMinutes(-1),
            signingCredentials: new SigningCredentials(chave, SecurityAlgorithms.HmacSha256));
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", new JwtSecurityTokenHandler().WriteToken(token));

        var resposta = await cliente.GetAsync("/api/v1/auth/me");
        var corpo = await resposta.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
        Assert.Contains("token_expirado", corpo);
    }

    [Fact]
    public async Task Paciente_nao_deve_cadastrar_usuario_e_deve_receber_403()
    {
        using var cliente = _fabrica.CreateClient();
        var usuario = new Usuario
        {
            UnidadeId = Guid.NewGuid(),
            Email = "paciente@vidaplus.local",
            Perfil = PerfilUsuario.Paciente,
            SenhaHash = "hash-nao-usado"
        };
        var servico = _fabrica.Services.GetRequiredService<ServicoDeTokenJwt>();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", servico.CriarToken(usuario).Token);

        var resposta = await cliente.PostAsJsonAsync("/api/v1/usuarios", new
        {
            email = "novo@vidaplus.local",
            senha = "senha-segura",
            perfil = PerfilUsuario.Paciente
        });

        Assert.Equal(HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    private sealed record ClaimsDaResposta(string UserId, string Perfil, string UnidadeId);
}
