using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SGHSS.Api.Autenticacao;
using SGHSS.Domain.Entidades;
using SGHSS.Domain.Enums;
using SGHSS.Infrastructure.Persistence;

namespace SGHSS.Api.Tests;

public sealed class TestesDeAutorizacaoContextual : IClassFixture<WebApplicationFactory<Program>>, IAsyncLifetime
{
    private const string CadeiaDeConexao =
        "Host=localhost;Port=55432;Database=sghss;Username=sghss;Password=sghss_dev_2026";

    private readonly WebApplicationFactory<Program> _fabrica;
    private Usuario _usuarioPaciente = null!;
    private Paciente _pacienteDoUsuario = null!;
    private Paciente _outroPacienteDaUnidade = null!;
    private Paciente _pacienteDeOutraUnidade = null!;
    private Usuario _usuarioProfissional = null!;
    private Usuario _usuarioAdministrador = null!;
    private Paciente _pacienteVinculado = null!;
    private Guid _consultaId;

    public TestesDeAutorizacaoContextual(WebApplicationFactory<Program> fabrica)
    {
        _fabrica = fabrica.WithWebHostBuilder(configuracao => configuracao
            .UseEnvironment("Testing")
            .UseSetting("ConnectionStrings:Postgres", CadeiaDeConexao)
            .UseSetting("AdministradorInicial:Email", "admin-autorizacao@vidaplus.local")
            .UseSetting("AdministradorInicial:Senha", "senha-admin-autorizacao"));
    }

    public async Task InitializeAsync()
    {
        using var escopo = _fabrica.Services.CreateScope();
        var contexto = escopo.ServiceProvider.GetRequiredService<ContextoSghss>();
        var unidade = new Unidade
        {
            Nome = $"Unidade autorização {Guid.NewGuid():N}",
            FusoHorario = "America/Sao_Paulo"
        };
        var outraUnidade = new Unidade
        {
            Nome = $"Outra unidade autorização {Guid.NewGuid():N}",
            FusoHorario = "America/Sao_Paulo"
        };

        _usuarioPaciente = CriarUsuario("paciente", PerfilUsuario.Paciente, unidade);
        _usuarioProfissional = CriarUsuario("profissional", PerfilUsuario.Profissional, unidade);
        _usuarioAdministrador = CriarUsuario("administrador", PerfilUsuario.Administrador, unidade);
        var usuarioOutroPaciente = CriarUsuario("outro-paciente", PerfilUsuario.Paciente, unidade);
        _pacienteDoUsuario = CriarPaciente(_usuarioPaciente, unidade, "Paciente autenticado");
        _outroPacienteDaUnidade = CriarPaciente(usuarioOutroPaciente, unidade, "Outro paciente");
        var usuarioDeOutraUnidade = CriarUsuario("outra-unidade", PerfilUsuario.Paciente, outraUnidade);
        _pacienteDeOutraUnidade = CriarPaciente(usuarioDeOutraUnidade, outraUnidade, "Paciente de outra unidade");
        _pacienteVinculado = _pacienteDoUsuario;
        var profissional = new Profissional
        {
            UsuarioId = _usuarioProfissional.Id,
            UnidadeId = unidade.Id,
            Nome = "Profissional autenticado",
            Registro = $"CRM{Guid.NewGuid():N}"[..20],
            Especialidade = "Clínica geral"
        };
        var consulta = Consulta.Criar(
            _pacienteVinculado,
            profissional,
            unidade,
            DateTime.UtcNow.AddDays(1),
            DateTime.UtcNow.AddDays(1).AddHours(1),
            $"autorizacao-{Guid.NewGuid():N}",
            _usuarioProfissional.Id);
        _consultaId = consulta.Id;

        contexto.AddRange(
            unidade,
            outraUnidade,
            _usuarioPaciente,
            _usuarioProfissional,
            _usuarioAdministrador,
            usuarioOutroPaciente,
            usuarioDeOutraUnidade,
            _pacienteDoUsuario,
            _outroPacienteDaUnidade,
            _pacienteDeOutraUnidade,
            profissional,
            consulta);
        await contexto.SaveChangesAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Paciente_persistido_pode_consultar_seu_cadastro_e_suas_consultas()
    {
        using var cliente = CriarCliente(_usuarioPaciente);

        var cadastro = await cliente.GetAsync($"/api/v1/pacientes/{_pacienteDoUsuario.Id}");
        var consultas = await cliente.GetFromJsonAsync<List<DadosDaConsulta>>("/api/v1/consultas");

        Assert.True(cadastro.StatusCode == HttpStatusCode.OK, await cadastro.Content.ReadAsStringAsync());
        Assert.NotNull(consultas);
        Assert.Contains(consultas!, x => x.Id == _consultaId);
    }

    [Fact]
    public async Task Paciente_persistido_nao_pode_consultar_cadastro_de_outro_paciente()
    {
        using var cliente = CriarCliente(_usuarioPaciente);

        var resposta = await cliente.GetAsync($"/api/v1/pacientes/{_outroPacienteDaUnidade.Id}");

        Assert.Equal(HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    [Fact]
    public async Task Usuario_de_uma_unidade_nao_recebe_cadastro_de_outra_unidade()
    {
        using var cliente = CriarCliente(_usuarioPaciente);

        var resposta = await cliente.GetAsync($"/api/v1/pacientes/{_pacienteDeOutraUnidade.Id}");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);
    }

    [Fact]
    public async Task Profissional_persistido_pode_consultar_paciente_vinculado_a_sua_agenda()
    {
        using var cliente = CriarCliente(_usuarioProfissional);

        var resposta = await cliente.GetAsync($"/api/v1/pacientes/{_pacienteVinculado.Id}");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    [Fact]
    public async Task Paciente_persistido_nao_pode_cadastrar_usuario()
    {
        using var cliente = CriarCliente(_usuarioPaciente);

        var resposta = await cliente.PostAsJsonAsync("/api/v1/usuarios", new
        {
            email = $"bloqueado-{Guid.NewGuid():N}@vidaplus.local",
            senha = "senha-segura",
            perfil = PerfilUsuario.Paciente
        });

        Assert.Equal(HttpStatusCode.Forbidden, resposta.StatusCode);
    }

    [Fact]
    public async Task Email_ja_cadastrado_deve_retornar_409_no_formato_comum()
    {
        using var cliente = CriarCliente(_usuarioAdministrador);

        var resposta = await cliente.PostAsJsonAsync("/api/v1/usuarios", new
        {
            email = _usuarioPaciente.Email,
            senha = "senha-segura",
            perfil = PerfilUsuario.Paciente
        });
        using var corpo = await System.Text.Json.JsonDocument.ParseAsync(await resposta.Content.ReadAsStreamAsync());

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);
        Assert.Equal(4, corpo.RootElement.EnumerateObject().Count());
        Assert.Equal("email_ja_cadastrado", corpo.RootElement.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(corpo.RootElement.GetProperty("message").GetString()));
        Assert.Equal(System.Text.Json.JsonValueKind.Null, corpo.RootElement.GetProperty("details").ValueKind);
        Assert.False(string.IsNullOrWhiteSpace(corpo.RootElement.GetProperty("traceId").GetString()));
    }

    [Fact]
    public async Task Credenciais_invalidas_devem_retornar_401_no_formato_comum()
    {
        using var cliente = _fabrica.CreateClient();

        var resposta = await cliente.PostAsJsonAsync("/api/v1/auth/login", new { email = "", senha = "" });
        using var corpo = await System.Text.Json.JsonDocument.ParseAsync(await resposta.Content.ReadAsStreamAsync());

        Assert.Equal(HttpStatusCode.Unauthorized, resposta.StatusCode);
        Assert.Equal(4, corpo.RootElement.EnumerateObject().Count());
        Assert.Equal("credenciais_invalidas", corpo.RootElement.GetProperty("code").GetString());
        Assert.False(string.IsNullOrWhiteSpace(corpo.RootElement.GetProperty("message").GetString()));
        Assert.Equal(System.Text.Json.JsonValueKind.Null, corpo.RootElement.GetProperty("details").ValueKind);
        Assert.False(string.IsNullOrWhiteSpace(corpo.RootElement.GetProperty("traceId").GetString()));
    }

    private HttpClient CriarCliente(Usuario usuario)
    {
        var token = _fabrica.Services.GetRequiredService<ServicoDeTokenJwt>().CriarToken(usuario).Token;
        var cliente = _fabrica.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return cliente;
    }

    private static Usuario CriarUsuario(string prefixo, PerfilUsuario perfil, Unidade unidade)
    {
        return new Usuario
        {
            Unidade = unidade,
            UnidadeId = unidade.Id,
            Email = $"{prefixo}-{Guid.NewGuid():N}@vidaplus.local",
            SenhaHash = "hash-de-teste",
            Perfil = perfil,
            Ativo = true
        };
    }

    private static Paciente CriarPaciente(Usuario usuario, Unidade unidade, string nome)
    {
        return new Paciente
        {
            UsuarioId = usuario.Id,
            Unidade = unidade,
            UnidadeId = unidade.Id,
            Nome = nome,
            Documento = Guid.NewGuid().ToString("N")[..20],
            DataNascimento = new DateOnly(1990, 1, 1)
        };
    }

    private sealed record DadosDaConsulta(
        Guid Id,
        Guid PacienteId,
        Guid ProfissionalId,
        Guid UnidadeId,
        DateTime InicioUtc,
        DateTime FimUtc,
        StatusConsulta Status);
}
