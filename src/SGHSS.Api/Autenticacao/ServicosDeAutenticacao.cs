using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using System.Net.Mail;
using SGHSS.Domain.Entidades;
using SGHSS.Domain.Enums;
using SGHSS.Infrastructure.Persistence;

namespace SGHSS.Api.Autenticacao;

public sealed record DadosDeLogin(string Email, string Senha);

public sealed record DadosDeCadastroDeUsuario(
    string Email,
    string Senha,
    PerfilUsuario Perfil);

public sealed record DadosDeAtualizacaoDeUsuario(
    string Email,
    string? Senha,
    PerfilUsuario Perfil);

public sealed record ResultadoDoLogin(
    string Token,
    string TipoToken,
    DateTime ExpiraEmUtc,
    Guid UserId,
    PerfilUsuario Perfil,
    Guid UnidadeId);

public sealed class ServicoDeTokenJwt(IOptions<ConfiguracaoJwt> opcoes)
{
    private readonly ConfiguracaoJwt _configuracao = opcoes.Value;

    public ResultadoDoLogin CriarToken(Usuario usuario)
    {
        var agoraUtc = DateTime.UtcNow;
        var expiraEmUtc = agoraUtc.AddMinutes(_configuracao.DuracaoEmMinutos);
        var chave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuracao.Chave));
        var credenciais = new SigningCredentials(chave, SecurityAlgorithms.HmacSha256);
        var perfil = usuario.Perfil.ToString();
        var reivindicacoes = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new Claim("UserId", usuario.Id.ToString()),
            new Claim("Perfil", perfil),
            new Claim(ClaimTypes.Role, perfil),
            new Claim("UnidadeId", usuario.UnidadeId.ToString())
        };

        var token = new JwtSecurityToken(
            issuer: _configuracao.Emissor,
            audience: _configuracao.Audiencia,
            claims: reivindicacoes,
            notBefore: agoraUtc,
            expires: expiraEmUtc,
            signingCredentials: credenciais);

        return new ResultadoDoLogin(
            new JwtSecurityTokenHandler().WriteToken(token),
            "Bearer",
            expiraEmUtc,
            usuario.Id,
            usuario.Perfil,
            usuario.UnidadeId);
    }
}

public sealed class ServicoDeAutenticacao(
    ContextoSghss contexto,
    IPasswordHasher<Usuario> hasher,
    ServicoDeTokenJwt servicoDeToken)
{
    public async Task<(Usuario? Usuario, string? Erro)> ValidarLoginAsync(
        DadosDeLogin dados,
        CancellationToken cancelamento)
    {
        if (string.IsNullOrWhiteSpace(dados.Email) || string.IsNullOrWhiteSpace(dados.Senha))
        {
            return (null, "credenciais_invalidas");
        }

        var email = SGHSS.Domain.NormalizacaoDeIdentificadores.NormalizarEmail(dados.Email);
        var usuario = await contexto.Usuarios.SingleOrDefaultAsync(x => x.Email == email, cancelamento);
        if (usuario is null)
        {
            return (null, "credenciais_invalidas");
        }

        if (!usuario.Ativo)
        {
            return (null, "usuario_inativo");
        }

        var resultado = hasher.VerifyHashedPassword(usuario, usuario.SenhaHash, dados.Senha);
        return resultado == PasswordVerificationResult.Failed
            ? (null, "credenciais_invalidas")
            : (usuario, null);
    }

    public async Task<(Usuario? Usuario, string? Erro)> CadastrarAsync(
        DadosDeCadastroDeUsuario dados,
        Guid unidadeId,
        CancellationToken cancelamento)
    {
        if (string.IsNullOrWhiteSpace(dados.Email) || string.IsNullOrWhiteSpace(dados.Senha))
        {
            return (null, "email_e_senha_sao_obrigatorios");
        }

        if (!MailAddress.TryCreate(dados.Email.Trim(), out var endereco) ||
            !string.Equals(endereco.Address, dados.Email.Trim(), StringComparison.OrdinalIgnoreCase) ||
            dados.Senha.Length < 8)
        {
            return (null, "email_ou_senha_invalidos");
        }

        if (!Enum.IsDefined(dados.Perfil))
        {
            return (null, "perfil_invalido");
        }

        var email = SGHSS.Domain.NormalizacaoDeIdentificadores.NormalizarEmail(dados.Email);
        if (await contexto.Usuarios.AnyAsync(x => x.Email == email, cancelamento))
        {
            return (null, "email_ja_cadastrado");
        }

        if (!await contexto.Unidades.AnyAsync(x => x.Id == unidadeId && x.Ativa, cancelamento))
        {
            return (null, "unidade_invalida");
        }

        var usuario = new Usuario
        {
            UnidadeId = unidadeId,
            Email = email,
            Perfil = dados.Perfil,
            Ativo = true
        };
        usuario.SenhaHash = hasher.HashPassword(usuario, dados.Senha);
        usuario.Validar();
        contexto.Usuarios.Add(usuario);
        try
        {
            await contexto.SaveChangesAsync(cancelamento);
        }
        catch (DbUpdateException erro) when (erro.InnerException is PostgresException postgres &&
                                             postgres.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return (null, "email_ja_cadastrado");
        }

        return (usuario, null);
    }

    public async Task<(Usuario? Usuario, string? Erro)> AtualizarAsync(
        Guid id,
        DadosDeAtualizacaoDeUsuario dados,
        Guid unidadeId,
        CancellationToken cancelamento)
    {
        var emailInformado = dados.Email?.Trim() ?? string.Empty;
        if (!MailAddress.TryCreate(emailInformado, out var endereco) ||
            !string.Equals(endereco.Address, emailInformado, StringComparison.OrdinalIgnoreCase) ||
            !Enum.IsDefined(dados.Perfil))
        {
            return (null, "dados_invalidos");
        }

        if (dados.Senha is not null &&
            (string.IsNullOrWhiteSpace(dados.Senha) || dados.Senha.Length < 8))
        {
            return (null, "senha_invalida");
        }

        var usuario = await contexto.Usuarios
            .SingleOrDefaultAsync(x => x.Id == id && x.UnidadeId == unidadeId, cancelamento);
        if (usuario is null)
        {
            return (null, "usuario_nao_encontrado");
        }

        var email = SGHSS.Domain.NormalizacaoDeIdentificadores.NormalizarEmail(emailInformado);
        if (await contexto.Usuarios.AnyAsync(x => x.Email == email && x.Id != id, cancelamento))
        {
            return (null, "email_ja_cadastrado");
        }

        usuario.Email = email;
        usuario.Perfil = dados.Perfil;
        if (!string.IsNullOrWhiteSpace(dados.Senha))
        {
            usuario.SenhaHash = hasher.HashPassword(usuario, dados.Senha);
        }

        usuario.MarcarComoAtualizada(DateTime.UtcNow);
        try
        {
            await contexto.SaveChangesAsync(cancelamento);
        }
        catch (DbUpdateException erro) when (erro.InnerException is PostgresException postgres &&
                                             postgres.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return (null, "email_ja_cadastrado");
        }

        return (usuario, null);
    }

    public async Task<(Usuario? Usuario, string? Erro)> DesativarAsync(
        Guid id,
        Guid unidadeId,
        CancellationToken cancelamento)
    {
        var usuario = await contexto.Usuarios
            .SingleOrDefaultAsync(x => x.Id == id && x.UnidadeId == unidadeId, cancelamento);
        if (usuario is null)
        {
            return (null, "usuario_nao_encontrado");
        }

        usuario.Ativo = false;
        usuario.MarcarComoAtualizada(DateTime.UtcNow);
        await contexto.SaveChangesAsync(cancelamento);
        return (usuario, null);
    }

    public ResultadoDoLogin GerarToken(Usuario usuario) => servicoDeToken.CriarToken(usuario);
}
