using SGHSS.Application;
using SGHSS.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AdicionarAplicacao();
builder.Services.AdicionarInfraestrutura(builder.Configuration);

var app = builder.Build();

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
