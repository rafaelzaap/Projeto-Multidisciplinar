using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;

namespace SGHSS.Api.Tests;

public sealed class TestesDoEndpointDeSaude : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _clienteHttp;

    public TestesDoEndpointDeSaude(WebApplicationFactory<Program> fabrica)
    {
        _clienteHttp = fabrica.CreateClient();
    }

    [Fact]
    public async Task VerificarSaude_deve_retornar_codigoOk()
    {
        var resposta = await _clienteHttp.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }
}
