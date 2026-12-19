using FluentValidation;
using TaskHub.Application.Abstractions.Persistence;
using TaskHub.Application.Abstractions.Security;
using TaskHub.Application.Common.Results;
using TaskHub.Application.Common.Validation;
using TaskHub.Domain.Users;

namespace TaskHub.Application.Users.Register;

/// <summary>Cadastra um novo usuário com o papel <see cref="UserRole.User"/>.</summary>
/// <remarks>
/// O papel não vem da requisição: permitir que o cliente escolha o próprio papel seria escalada de
/// privilégio. Um Admin é criado por seed ou por processo administrativo, fora desta API.
/// </remarks>
public sealed class RegisterUserHandler(
    IUserRepository users,
    IPasswordHasher passwordHasher,
    IUnitOfWork unitOfWork,
    IValidator<RegisterUserRequest> validator,
    TimeProvider clock)
{
    public async Task<Result<UserResponse>> HandleAsync(RegisterUserRequest request, CancellationToken cancellationToken)
    {
        if (await validator.ValidateToErrorAsync(request, cancellationToken) is { } validationError)
        {
            return validationError;
        }

        // Checagem antecipada para devolver uma mensagem clara. Dois cadastros simultâneos com o
        // mesmo e-mail ainda podem passar daqui; quem garante a unicidade é o índice único no banco.
        if (await users.EmailExistsAsync(User.NormalizeEmail(request.Email), cancellationToken))
        {
            return UserErrors.EmailAlreadyInUse;
        }

        var created = DomainOperation.Run(() => User.Create(
            request.Name,
            request.Email,
            passwordHasher.Hash(request.Password),
            UserRole.User,
            clock.GetUtcNow()));

        if (created.IsFailure)
        {
            return created.Error;
        }

        users.Add(created.Value);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return created.Value.ToResponse();
    }
}
