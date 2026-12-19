using FluentValidation;
using TaskHub.Domain.Users;

namespace TaskHub.Application.Users.Register;

public sealed record RegisterUserRequest(string Name, string Email, string Password);

public sealed class RegisterUserRequestValidator : AbstractValidator<RegisterUserRequest>
{
    public const int PasswordMinLength = 8;

    // Acima disso o custo do PBKDF2 vira vetor de negação de serviço, sem ganho de segurança.
    public const int PasswordMaxLength = 128;

    public RegisterUserRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(User.NameMaxLength);

        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(User.EmailMaxLength);

        RuleFor(x => x.Password)
            .NotEmpty()
            .MinimumLength(PasswordMinLength)
            .MaximumLength(PasswordMaxLength)
            .Matches("[A-Z]").WithMessage("A senha deve conter ao menos uma letra maiúscula.")
            .Matches("[a-z]").WithMessage("A senha deve conter ao menos uma letra minúscula.")
            .Matches("[0-9]").WithMessage("A senha deve conter ao menos um dígito.");
    }
}
