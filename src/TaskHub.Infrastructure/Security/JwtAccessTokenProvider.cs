using System.Security.Claims;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using TaskHub.Application.Abstractions.Security;
using TaskHub.Domain.Users;

namespace TaskHub.Infrastructure.Security;

/// <summary>Emite JWT assinados com HMAC-SHA256.</summary>
/// <remarks>
/// Usa <see cref="JsonWebTokenHandler"/>, o handler atual do Microsoft.IdentityModel e o mesmo
/// que o middleware JwtBearer usa para validar. O token carrega só o necessário para autorizar
/// (id, e-mail, nome e papel); nada sensível, já que o conteúdo de um JWT é apenas codificado,
/// não cifrado.
/// </remarks>
internal sealed class JwtAccessTokenProvider(IOptions<JwtOptions> options, TimeProvider clock) : IAccessTokenProvider
{
    private readonly JsonWebTokenHandler _handler = new();

    public AccessToken Create(User user)
    {
        ArgumentNullException.ThrowIfNull(user);

        var jwt = options.Value;
        var now = clock.GetUtcNow();
        var expiresAt = now.AddMinutes(jwt.ExpirationMinutes);

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            Subject = new ClaimsIdentity(
            [
                new Claim(TaskHubClaims.UserId, user.Id.ToString()),
                new Claim(TaskHubClaims.Email, user.Email),
                new Claim(TaskHubClaims.Name, user.Name),
                new Claim(TaskHubClaims.Role, user.Role.ToString()),

                // Id único do token: permite rastrear ou, no futuro, revogar um token específico.
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            ]),
            SigningCredentials = new SigningCredentials(jwt.CreateSigningKey(), SecurityAlgorithms.HmacSha256),
        };

        return new AccessToken(_handler.CreateToken(descriptor), expiresAt);
    }
}
