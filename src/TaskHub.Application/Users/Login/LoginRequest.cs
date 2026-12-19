using FluentValidation;
using TaskHub.Application.Users.Register;
using TaskHub.Domain.Users;

namespace TaskHub.Application.Users.Login;

public sealed record LoginRequest(string Email, string Password);

/// <summary>Resposta do login: token de acesso e os dados do usuário autenticado.</summary>
/// <param name="AccessToken">JWT a ser enviado no cabeçalho <c>Authorization</c>.</param>
/// <param name="TokenType">Sempre <c>Bearer</c>.</param>
/// <param name="ExpiresAt">Expiração do token, em UTC.</param>
/// <param name="User">Usuário autenticado.</param>
public sealed record AuthResponse(string AccessToken, string TokenType, DateTimeOffset ExpiresAt, UserResponse User);

/// <summary>
/// Só exige presença e limites. Não repete as regras de força da senha do cadastro: se elas mudarem,
/// usuários antigos com senhas fora da regra nova ainda precisam conseguir entrar.
/// </summary>
public sealed class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().MaximumLength(User.EmailMaxLength);
        RuleFor(x => x.Password).NotEmpty().MaximumLength(RegisterUserRequestValidator.PasswordMaxLength);
    }
}
