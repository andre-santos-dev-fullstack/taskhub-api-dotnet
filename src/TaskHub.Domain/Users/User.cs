using TaskHub.Domain.Common;
using TaskHub.Domain.Exceptions;

namespace TaskHub.Domain.Users;

/// <summary>Usuário do sistema.</summary>
/// <remarks>
/// O domínio guarda apenas o <see cref="PasswordHash"/>: gerar e verificar o hash é
/// responsabilidade da Infrastructure (hasher do ASP.NET Core Identity). Assim, a entidade nunca
/// vê a senha em texto puro.
/// </remarks>
public sealed class User : Entity
{
    public const int NameMaxLength = 150;

    /// <summary>Limite prático de um endereço de e-mail (RFC 5321).</summary>
    public const int EmailMaxLength = 254;

    public const int PasswordHashMaxLength = 512;

    private User()
    {
    }

    private User(string name, string email, string passwordHash, UserRole role, DateTimeOffset now)
        : base(now)
    {
        Name = name;
        Email = email;
        PasswordHash = passwordHash;
        Role = role;
        IsActive = true;
    }

    public string Name { get; private set; } = string.Empty;

    /// <summary>Sempre armazenado normalizado; veja <see cref="NormalizeEmail"/>.</summary>
    public string Email { get; private set; } = string.Empty;

    public string PasswordHash { get; private set; } = string.Empty;

    public UserRole Role { get; private set; }

    /// <summary>Usuário inativo não consegue autenticar.</summary>
    public bool IsActive { get; private set; }

    /// <summary>Cria um usuário ativo.</summary>
    /// <param name="name">Nome de exibição.</param>
    /// <param name="email">E-mail de login; é normalizado antes de ser gravado.</param>
    /// <param name="passwordHash">Hash já calculado; nunca a senha em texto puro.</param>
    /// <param name="role">Papel de autorização.</param>
    /// <param name="now">Instante atual, em UTC.</param>
    /// <exception cref="DomainValidationException">Nome, e-mail, hash ou papel inválidos.</exception>
    public static User Create(string name, string email, string passwordHash, UserRole role, DateTimeOffset now) =>
        new(
            Guard.Required(name, "Nome", NameMaxLength),
            ValidateEmail(email),
            Guard.Required(passwordHash, "Hash da senha", PasswordHashMaxLength),
            Guard.Defined(role, "Papel"),
            now);

    /// <summary>
    /// Atualiza os dados de perfil. O e-mail fica de fora de propósito: é a identidade de login,
    /// e trocá-lo exigiria checagem de unicidade e confirmação, fora do escopo desta versão.
    /// </summary>
    public void UpdateProfile(string name, DateTimeOffset now)
    {
        EnsureNotDeleted();
        Name = Guard.Required(name, "Nome", NameMaxLength);
        Touch(now);
    }

    /// <summary>
    /// Forma canônica do e-mail, usada tanto na gravação quanto na busca, para que
    /// "Ana@Mail.com" e "ana@mail.com" sejam o mesmo usuário.
    /// </summary>
    public static string NormalizeEmail(string email)
    {
        ArgumentNullException.ThrowIfNull(email);
#pragma warning disable CA1308 // E-mail em minúsculas é a convenção; não é usado em comparação de segurança.
        return email.Trim().ToLowerInvariant();
#pragma warning restore CA1308
    }

    // Checagem estrutural mínima. A validação de formato completa fica no FluentValidation;
    // aqui só se garante que nada sem um "@" entre duas partes vire identidade de login.
    private static string ValidateEmail(string? email)
    {
        var normalized = NormalizeEmail(Guard.Required(email, "E-mail", EmailMaxLength));
        var at = normalized.IndexOf('@', StringComparison.Ordinal);

        if (at <= 0 || at != normalized.LastIndexOf('@') || at == normalized.Length - 1)
        {
            throw new DomainValidationException("E-mail inválido.");
        }

        return normalized;
    }
}
