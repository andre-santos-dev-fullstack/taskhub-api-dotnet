using TaskHub.Domain.Users;

namespace TaskHub.Application.Abstractions.Persistence;

/// <summary>Acesso aos usuários.</summary>
/// <remarks>
/// Repository Pattern com interfaces específicas por agregado, e não um <c>IRepository&lt;T&gt;</c>
/// genérico: cada interface declara só as operações que os casos de uso realmente usam
/// (Interface Segregation). Registros excluídos logicamente nunca são devolvidos.
/// </remarks>
public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <param name="normalizedEmail">E-mail já normalizado por <see cref="User.NormalizeEmail"/>.</param>
    /// <param name="cancellationToken">Token de cancelamento.</param>
    Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken);

    /// <param name="normalizedEmail">E-mail já normalizado por <see cref="User.NormalizeEmail"/>.</param>
    /// <param name="cancellationToken">Token de cancelamento.</param>
    Task<bool> EmailExistsAsync(string normalizedEmail, CancellationToken cancellationToken);

    void Add(User user);
}
