using Microsoft.AspNetCore.Identity;
using TaskHub.Application.Abstractions.Security;

namespace TaskHub.Infrastructure.Security;

/// <summary>
/// Adapter sobre o <see cref="PasswordHasher{TUser}"/> do ASP.NET Core Identity.
/// </summary>
/// <remarks>
/// Usa só o hasher do Identity, e não o Identity completo (UserManager, tabelas AspNetUsers): o
/// modelo de usuário é do domínio, e o que interessa reaproveitar é a criptografia já auditada.
/// O formato V3 usa PBKDF2-HMAC-SHA512 com salt aleatório e 100 mil iterações, e o próprio hash
/// guarda versão e parâmetros, então mudanças futuras de algoritmo continuam lendo hashes antigos.
/// </remarks>
internal sealed class IdentityPasswordHasher : IPasswordHasher
{
    // O hasher padrão não usa a instância do usuário; o parâmetro existe para implementações
    // customizadas. Um objeto qualquer satisfaz a assinatura sem acoplar o domínio ao Identity.
    private static readonly object AnyUser = new();

    private readonly PasswordHasher<object> _hasher = new();

    public string Hash(string password) => _hasher.HashPassword(AnyUser, password);

    /// <remarks>
    /// <see cref="PasswordVerificationResult.SuccessRehashNeeded"/> conta como sucesso: a senha
    /// está certa, apenas o hash foi gerado com parâmetros mais fracos. Regravar o hash nesse caso
    /// fica como evolução futura.
    /// </remarks>
    public bool Verify(string passwordHash, string providedPassword) =>
        _hasher.VerifyHashedPassword(AnyUser, passwordHash, providedPassword) != PasswordVerificationResult.Failed;
}
