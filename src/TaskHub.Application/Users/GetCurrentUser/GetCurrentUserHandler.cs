using TaskHub.Application.Abstractions.Persistence;
using TaskHub.Application.Abstractions.Security;
using TaskHub.Application.Common.Results;

namespace TaskHub.Application.Users.GetCurrentUser;

/// <summary>Devolve os dados do usuário dono do token.</summary>
/// <remarks>
/// Lê do banco em vez de montar a resposta a partir das claims: um token ainda válido pode
/// pertencer a um usuário excluído ou alterado depois da emissão.
/// </remarks>
public sealed class GetCurrentUserHandler(IUserRepository users, ICurrentUser currentUser)
{
    public async Task<Result<UserResponse>> HandleAsync(CancellationToken cancellationToken)
    {
        var user = await users.GetByIdAsync(currentUser.UserId, cancellationToken);

        return user is null ? UserErrors.NotFound(currentUser.UserId) : user.ToResponse();
    }
}
