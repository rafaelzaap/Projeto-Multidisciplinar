using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using SGHSS.Api.Erros;
using SGHSS.Infrastructure.Persistence;

namespace SGHSS.Api.Autenticacao;

public static class ConfiguracaoDaAutenticacao
{
    public static IServiceCollection AdicionarAutenticacaoJwt(this IServiceCollection servicos, IConfiguration configuracao)
    {
        var opcoes = configuracao.GetSection(ConfiguracaoJwt.Secao).Get<ConfiguracaoJwt>()
            ?? throw new InvalidOperationException("A seção Jwt não foi configurada.");
        if (Encoding.UTF8.GetByteCount(opcoes.Chave) < 32)
        {
            throw new InvalidOperationException("Jwt:Chave deve possuir ao menos 32 bytes.");
        }

        if (opcoes.DuracaoEmMinutos <= 0)
        {
            throw new InvalidOperationException("Jwt:DuracaoEmMinutos deve ser maior que zero.");
        }

        servicos.Configure<ConfiguracaoJwt>(configuracao.GetSection(ConfiguracaoJwt.Secao));
        servicos.AddScoped<ServicoDeAutenticacao>();
        servicos.AddScoped<ServicoDeAutorizacaoContextual>();
        servicos.AddSingleton<ServicoDeTokenJwt>();
        servicos.AddRateLimiter(opcoesRateLimitador =>
        {
            opcoesRateLimitador.AddPolicy("login", contexto =>
                RateLimitPartition.GetFixedWindowLimiter(
                    contexto.Connection.RemoteIpAddress?.ToString() ?? "desconhecido",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 10,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    }));
            opcoesRateLimitador.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        });
        servicos.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(opcoesBearer =>
            {
                opcoesBearer.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(opcoes.Chave)),
                    ValidateIssuer = true,
                    ValidIssuer = opcoes.Emissor,
                    ValidateAudience = true,
                    ValidAudience = opcoes.Audiencia,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero
                };
                opcoesBearer.Events = new JwtBearerEvents
                {
                    OnTokenValidated = async contexto =>
                    {
                        var contextoSghss = contexto.HttpContext.RequestServices.GetService<ContextoSghss>();
                        if (contextoSghss is null)
                        {
                            return;
                        }

                        var userId = contexto.Principal?.FindFirst("UserId")?.Value;
                        var unidadeId = contexto.Principal?.FindFirst("UnidadeId")?.Value;
                        var perfil = contexto.Principal?.FindFirst("Perfil")?.Value;
                        if (!Guid.TryParse(userId, out var id) || !Guid.TryParse(unidadeId, out var unidade) ||
                            !Enum.TryParse<SGHSS.Domain.Enums.PerfilUsuario>(perfil, out var perfilEnum) ||
                            !await contextoSghss.Usuarios.AnyAsync(x => x.Id == id && x.UnidadeId == unidade && x.Ativo && x.Perfil == perfilEnum))
                        {
                            contexto.Fail("O usuário do token não está ativo ou não corresponde aos seus claims.");
                        }
                    },
                    OnChallenge = async contexto =>
                    {
                        contexto.HandleResponse();
                        var codigo = contexto.HttpContext.Request.Headers.Authorization.Count == 0
                            ? "token_ausente"
                            : contexto.AuthenticateFailure is SecurityTokenExpiredException
                                ? "token_expirado"
                                : "token_invalido";
                        var mensagem = codigo switch
                        {
                            "token_ausente" => "Token de autenticação ausente.",
                            "token_expirado" => "O token de autenticação expirou.",
                            _ => "Token de autenticação inválido."
                        };
                        await RespostaDeErro.EscreverAsync(contexto.HttpContext, StatusCodes.Status401Unauthorized, codigo, mensagem);
                    }
                };
            });
        servicos.AddAuthorization(PoliticasDeAutorizacao.AdicionarPoliticas);
        return servicos;
    }
}
