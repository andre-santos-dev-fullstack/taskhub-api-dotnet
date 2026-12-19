using TaskHub.Application.Common.Results;
using TaskHub.Domain.Users;

namespace TaskHub.Application.Users;

/// <summary>Usuário como exposto pela API. Nunca inclui o hash da senha.</summary>
public sealed record UserResponse(
    Guid Id,
    string Name,
    string Email,
    UserRole Role,
    bool IsActive,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

/// <summary>
/// Mapeamento manual entidade → DTO. Com tipos tão diretos, um AutoMapper só trocaria código
/// explícito e verificado pelo compilador por convenção resolvida em tempo de execução.
/// </summary>
internal static class UserMappings
{
    public static UserResponse ToResponse(this User user) =>
        new(user.Id, user.Name, user.Email, user.Role, user.IsActive, user.CreatedAt, user.UpdatedAt);
}

internal static class UserErrors
{
    public static readonly Error EmailAlreadyInUse =
        Error.Conflict("user.email_in_use", "Já existe um usuário com este e-mail.");

    /// <summary>
    /// Mesma resposta para e-mail inexistente, senha errada e usuário inativo: diferenciá-los
    /// permitiria descobrir quais e-mails estão cadastrados.
    /// </summary>
    public static readonly Error InvalidCredentials =
        Error.Unauthorized("auth.invalid_credentials", "E-mail ou senha inválidos.");

    public static Error NotFound(Guid id) => Error.NotFound("user.not_found", $"Usuário {id} não encontrado.");
}
