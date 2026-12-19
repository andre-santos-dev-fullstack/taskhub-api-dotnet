using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace TaskHub.Infrastructure.Security;

/// <summary>
/// Configuração do JWT, lida da seção <c>Jwt</c>.
/// </summary>
/// <remarks>
/// A chave de assinatura nunca fica no repositório: vem de variável de ambiente
/// (<c>Jwt__SigningKey</c>) ou de user-secrets em desenvolvimento. A validação roda na
/// inicialização, então uma chave ausente ou fraca impede a API de subir, em vez de falhar no
/// primeiro login.
/// </remarks>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    /// <summary>HMAC-SHA256 exige chave de pelo menos 256 bits.</summary>
    public const int MinSigningKeyBytes = 32;

    public string Issuer { get; init; } = string.Empty;

    public string Audience { get; init; } = string.Empty;

    public string SigningKey { get; init; } = string.Empty;

    public int ExpirationMinutes { get; init; } = 60;

    /// <summary>
    /// Chave simétrica usada tanto para assinar (Infrastructure) quanto para validar (middleware
    /// JwtBearer da Api): a mesma origem nos dois lados evita divergência de codificação.
    /// </summary>
    public SymmetricSecurityKey CreateSigningKey() => new(SigningKeyBytes);

    private byte[] SigningKeyBytes => Encoding.UTF8.GetBytes(SigningKey);

    internal bool IsValid(out string error)
    {
        error = this switch
        {
            { Issuer.Length: 0 } => "Jwt:Issuer não configurado.",
            { Audience.Length: 0 } => "Jwt:Audience não configurado.",
            _ when SigningKeyBytes.Length < MinSigningKeyBytes =>
                $"Jwt:SigningKey precisa ter ao menos {MinSigningKeyBytes} bytes.",
            { ExpirationMinutes: < 1 or > 1440 } => "Jwt:ExpirationMinutes deve estar entre 1 e 1440.",
            _ => string.Empty,
        };

        return error.Length == 0;
    }
}

internal sealed class JwtOptionsValidator : IValidateOptions<JwtOptions>
{
    public ValidateOptionsResult Validate(string? name, JwtOptions options) =>
        options.IsValid(out var error)
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(error);
}

/// <summary>Nomes das claims emitidas no token; a Api lê os mesmos nomes ao validar.</summary>
public static class TaskHubClaims
{
    /// <summary>Identificador do usuário (claim registrada <c>sub</c>).</summary>
    public const string UserId = "sub";

    public const string Email = "email";

    public const string Name = "name";

    /// <summary>Papel de autorização; a Api configura <c>RoleClaimType</c> com este nome.</summary>
    public const string Role = "role";
}
