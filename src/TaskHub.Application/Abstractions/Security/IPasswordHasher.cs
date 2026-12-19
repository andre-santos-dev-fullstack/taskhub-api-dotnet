namespace TaskHub.Application.Abstractions.Security;

/// <summary>Hash e verificação de senhas.</summary>
/// <remarks>
/// Separada de <see cref="IAccessTokenProvider"/> de propósito (Interface Segregation): o cadastro
/// só precisa de hash, a emissão de token só precisa do usuário, e cada um evolui sozinho.
/// A implementação usa o <c>PasswordHasher</c> do ASP.NET Core Identity (PBKDF2 com salt).
/// </remarks>
public interface IPasswordHasher
{
    string Hash(string password);

    /// <summary>Confere a senha informada contra o hash armazenado.</summary>
    bool Verify(string passwordHash, string providedPassword);
}
