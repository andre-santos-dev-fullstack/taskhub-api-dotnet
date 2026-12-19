using FluentValidation;
using TaskHub.Application.Abstractions.Persistence;
using TaskHub.Application.Abstractions.Security;
using TaskHub.Application.Common.Results;
using TaskHub.Application.Common.Validation;
using TaskHub.Domain.Users;

namespace TaskHub.Application.Users.Login;

/// <summary>Autentica por e-mail e senha e emite um token de acesso.</summary>
public sealed class LoginHandler(
    IUserRepository users,
    IPasswordHasher passwordHasher,
    IAccessTokenProvider tokenProvider,
    IValidator<LoginRequest> validator)
{
    public const string BearerTokenType = "Bearer";

    public async Task<Result<AuthResponse>> HandleAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        if (await validator.ValidateToErrorAsync(request, cancellationToken) is { } validationError)
        {
            return validationError;
        }

        var user = await users.GetByEmailAsync(User.NormalizeEmail(request.Email), cancellationToken);

        // Usuário inexistente, inativo ou senha errada recebem a mesma falha (veja InvalidCredentials).
        if (user is null || !user.IsActive || !passwordHasher.Verify(user.PasswordHash, request.Password))
        {
            return UserErrors.InvalidCredentials;
        }

        var token = tokenProvider.Create(user);

        return new AuthResponse(token.Value, BearerTokenType, token.ExpiresAt, user.ToResponse());
    }
}
