using System.Security.Claims;
using TaskHub.Application.Abstractions.Security;
using TaskHub.Domain.Users;
using TaskHub.Infrastructure.Security;

namespace TaskHub.Api.Security;

/// <summary>Usuário autenticado lido das claims do JWT da requisição atual.</summary>
internal sealed class HttpCurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public Guid UserId =>
        Guid.TryParse(Principal.FindFirstValue(TaskHubClaims.UserId), out var id)
            ? id
            : throw new InvalidOperationException("A requisição não possui um usuário autenticado.");

    public bool IsAdmin => Principal.IsInRole(nameof(UserRole.Admin));

    private ClaimsPrincipal Principal =>
        httpContextAccessor.HttpContext?.User
        ?? throw new InvalidOperationException("Não há requisição HTTP em andamento.");
}
