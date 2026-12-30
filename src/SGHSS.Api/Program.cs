using SGHSS.Application;
using SGHSS.Infrastructure;
using SGHSS.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AdicionarAplicacao();
builder.Services.AdicionarInfraestrutura(builder.Configuration);

var app = builder.Build();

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

public partial class Program;
