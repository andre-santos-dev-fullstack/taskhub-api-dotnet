using TaskHub.Domain.Users;

namespace TaskHub.Application.Abstractions.Security;

/// <summary>Token de acesso emitido para um usuário.</summary>
/// <param name="Value">Token serializado (JWT).</param>
/// <param name="ExpiresAt">Instante de expiração, em UTC.</param>
public sealed record AccessToken(string Value, DateTimeOffset ExpiresAt);

/// <summary>Emite tokens de acesso.</summary>
/// <remarks>
/// A Application não sabe que o token é um JWT: emissor, audiência, chave e validade são detalhes
/// da Infrastructure. Trocar de formato de token não afeta nenhum caso de uso.
/// </remarks>
public interface IAccessTokenProvider
{
    AccessToken Create(User user);
}
