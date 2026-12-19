using TaskHub.Application.Abstractions.Security;

namespace TaskHub.Tests.Application;

/// <summary>Relógio parado: torna determinísticos os instantes gravados pelos casos de uso.</summary>
internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}

internal sealed class FakeCurrentUser(Guid userId, bool isAdmin = false) : ICurrentUser
{
    public Guid UserId { get; } = userId;

    public bool IsAdmin { get; } = isAdmin;
}
