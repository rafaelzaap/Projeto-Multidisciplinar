using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SGHSS.Api.Autenticacao;
using SGHSS.Domain.Entidades;
using SGHSS.Domain.Enums;
using SGHSS.Infrastructure.Persistence;

namespace SGHSS.Api.Tests;

public sealed class TestesDeUsuariosEUnidades : IClassFixture<WebApplicationFactory<Program>>, IAsyncLifetime
{
    private const string CadeiaDeConexao =
        "Host=localhost;Port=55432;Database=sghss;Username=sghss;Password=sghss_dev_2026";

    private readonly WebApplicationFactory<Program> _fabrica;
    private Usuario _administrador = null!;
    private Usuario _usuarioOutraUnidade = null!;

    public TestesDeUsuariosEUnidades(WebApplicationFactory<Program> fabrica)
    {
        _fabrica = fabrica.WithWebHostBuilder(configuracao => configuracao
            .UseEnvironment("Testing")
            .UseSetting("ConnectionStrings:Postgres", CadeiaDeConexao)
            .UseSetting("AdministradorInicial:Email", "admin-etapa7@vidaplus.local")
            .UseSetting("AdministradorInicial:Senha", "senha-admin-etapa7"));
    }

    public async Task InitializeAsync()
    {
        using var escopo = _fabrica.Services.CreateScope();
        var contexto = escopo.ServiceProvider.GetRequiredService<ContextoSghss>();
        var unidade = CriarUnidade("Etapa 7");
        var outraUnidade = CriarUnidade("Etapa 7 outra");
        _administrador = CriarUsuario("administrador", PerfilUsuario.Administrador, unidade);
        _usuarioOutraUnidade = CriarUsuario("outra-unidade", PerfilUsuario.Paciente, outraUnidade);
        contexto.AddRange(unidade, outraUnidade, _administrador, _usuarioOutraUnidade);
        await contexto.SaveChangesAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Administrador_pode_criar_consultar_atualizar_e_desativar_usuario_sem_expor_hash()
    {
        using var cliente = CriarCliente(_administrador);
        var email = $"criado-{Guid.NewGuid():N}@vidaplus.local";

        var criado = await cliente.PostAsJsonAsync("/api/v1/usuarios", new
        {
            email,
            senha = "senha-inicial-123",
            perfil = PerfilUsuario.Paciente
        });
        Assert.Equal(HttpStatusCode.Created, criado.StatusCode);
        using var corpoCriado = await JsonDocument.ParseAsync(await criado.Content.ReadAsStreamAsync());
        var id = corpoCriado.RootElement.GetProperty("userId").GetGuid();
        Assert.DoesNotContain("senha", corpoCriado.RootElement.GetRawText(), StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("hash", corpoCriado.RootElement.GetRawText(), StringComparison.OrdinalIgnoreCase);
        Assert.Equal(_administrador.UnidadeId, corpoCriado.RootElement.GetProperty("unidadeId").GetGuid());

        var consulta = await cliente.GetAsync($"/api/v1/usuarios/{id}");
        Assert.Equal(HttpStatusCode.OK, consulta.StatusCode);
        Assert.DoesNotContain("hash", await consulta.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);

        var atualizado = await cliente.PutAsJsonAsync($"/api/v1/usuarios/{id}", new
        {
            email = $"atualizado-{Guid.NewGuid():N}@vidaplus.local",
            senha = "senha-atualizada-123",
            perfil = PerfilUsuario.Profissional
        });
        Assert.Equal(HttpStatusCode.OK, atualizado.StatusCode);
        Assert.DoesNotContain("hash", await atualizado.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);

        using var escopo = _fabrica.Services.CreateScope();
        var contexto = escopo.ServiceProvider.GetRequiredService<ContextoSghss>();
        var usuarioAtualizado = await contexto.Usuarios.SingleAsync(x => x.Id == id);
        using var clienteComTokenAnterior = CriarCliente(usuarioAtualizado);

        var desativado = await cliente.PatchAsync($"/api/v1/usuarios/{id}/desativar", null);
        Assert.Equal(HttpStatusCode.OK, desativado.StatusCode);

        var acessoComTokenAnterior = await clienteComTokenAnterior.GetAsync("/api/v1/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, acessoComTokenAnterior.StatusCode);

        var login = await cliente.PostAsJsonAsync("/api/v1/auth/login", new
        {
            email = JsonDocument.Parse(await atualizado.Content.ReadAsStringAsync()).RootElement.GetProperty("email").GetString(),
            senha = "senha-atualizada-123"
        });
        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
    }

    [Fact]
    public async Task Perfil_nao_administrador_nao_pode_criar_usuario_ou_unidade()
    {
        using var escopo = _fabrica.Services.CreateScope();
        var contexto = escopo.ServiceProvider.GetRequiredService<ContextoSghss>();
        var unidadePaciente = new Unidade
        {
            Nome = $"Unidade paciente {Guid.NewGuid():N}",
            FusoHorario = "America/Sao_Paulo"
        };
        var paciente = CriarUsuario("paciente", PerfilUsuario.Paciente, unidadePaciente);
        contexto.Add(unidadePaciente);
        contexto.Add(paciente);
        await contexto.SaveChangesAsync();

        using var cliente = CriarCliente(paciente);
        var usuario = await cliente.PostAsJsonAsync("/api/v1/usuarios", new
        {
            email = $"bloqueado-{Guid.NewGuid():N}@vidaplus.local",
            senha = "senha-segura-123",
            perfil = PerfilUsuario.Paciente
        });
        var unidade = await cliente.PostAsJsonAsync("/api/v1/unidades", new
        {
            nome = $"Unidade bloqueada {Guid.NewGuid():N}",
            fusoHorario = "America/Sao_Paulo"
        });

        Assert.Equal(HttpStatusCode.Forbidden, usuario.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, unidade.StatusCode);
    }

    [Fact]
    public async Task Administrador_nao_acessa_usuario_de_outra_unidade()
    {
        using var cliente = CriarCliente(_administrador);

        var consulta = await cliente.GetAsync($"/api/v1/usuarios/{_usuarioOutraUnidade.Id}");
        var atualizacao = await cliente.PutAsJsonAsync($"/api/v1/usuarios/{_usuarioOutraUnidade.Id}", new
        {
            email = $"tentativa-{Guid.NewGuid():N}@vidaplus.local",
            senha = "senha-segura-123",
            perfil = PerfilUsuario.Paciente
        });
        var desativacao = await cliente.PatchAsync($"/api/v1/usuarios/{_usuarioOutraUnidade.Id}/desativar", null);

        Assert.Equal(HttpStatusCode.NotFound, consulta.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, atualizacao.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, desativacao.StatusCode);
    }

    [Fact]
    public async Task Administrador_pode_criar_e_consultar_unidades()
    {
        using var cliente = CriarCliente(_administrador);
        var nome = $"Unidade nova {Guid.NewGuid():N}";

        var criada = await cliente.PostAsJsonAsync("/api/v1/unidades", new
        {
            nome,
            fusoHorario = "America/Sao_Paulo"
        });
        Assert.Equal(HttpStatusCode.Created, criada.StatusCode);
        var dados = await criada.Content.ReadFromJsonAsync<DadosDaUnidade>();

        var lista = await cliente.GetFromJsonAsync<List<DadosDaUnidade>>("/api/v1/unidades");
        var consulta = await cliente.GetAsync($"/api/v1/unidades/{dados!.Id}");

        Assert.Contains(lista!, x => x.Id == dados.Id);
        Assert.Equal(HttpStatusCode.OK, consulta.StatusCode);
    }

    private HttpClient CriarCliente(Usuario usuario)
    {
        var token = _fabrica.Services.GetRequiredService<ServicoDeTokenJwt>().CriarToken(usuario).Token;
        var cliente = _fabrica.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return cliente;
    }

    private static Unidade CriarUnidade(string prefixo) => new()
    {
        Nome = $"{prefixo} {Guid.NewGuid():N}",
        FusoHorario = "America/Sao_Paulo"
    };

    private static Usuario CriarUsuario(string prefixo, PerfilUsuario perfil, Unidade unidade)
    {
        var usuario = new Usuario
        {
            Unidade = unidade,
            UnidadeId = unidade.Id,
            Email = $"{prefixo}-{Guid.NewGuid():N}@vidaplus.local",
            SenhaHash = "hash-de-teste",
            Perfil = perfil,
            Ativo = true
        };
        unidade.Usuarios.Add(usuario);
        return usuario;
    }

    private sealed record DadosDaUnidade(Guid Id, string Nome, string FusoHorario, bool Ativa);
}
