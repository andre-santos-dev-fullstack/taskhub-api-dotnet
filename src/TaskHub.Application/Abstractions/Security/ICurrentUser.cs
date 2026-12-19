namespace TaskHub.Application.Abstractions.Security;

/// <summary>Usuário autenticado na requisição atual.</summary>
/// <remarks>
/// A Api implementa lendo as claims do JWT. Os casos de uso dependem desta abstração e não de
/// <c>HttpContext</c>, então não conhecem HTTP e são testados com um substituto simples.
/// </remarks>
public interface ICurrentUser
{
    /// <exception cref="InvalidOperationException">Não há usuário autenticado.</exception>
    Guid UserId { get; }

    bool IsAdmin { get; }
}
