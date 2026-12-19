using FluentValidation;
using TaskHub.Application.Abstractions.Persistence;
using TaskHub.Application.Abstractions.Security;
using TaskHub.Application.Common.Results;
using TaskHub.Application.Common.Validation;

namespace TaskHub.Application.Users.UpdateProfile;

/// <summary>Atualiza o perfil do próprio usuário autenticado.</summary>
public sealed class UpdateProfileHandler(
    IUserRepository users,
    ICurrentUser currentUser,
    IUnitOfWork unitOfWork,
    IValidator<UpdateProfileRequest> validator,
    TimeProvider clock)
{
    public async Task<Result<UserResponse>> HandleAsync(UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        if (await validator.ValidateToErrorAsync(request, cancellationToken) is { } validationError)
        {
            return validationError;
        }

        var user = await users.GetByIdAsync(currentUser.UserId, cancellationToken);

        if (user is null)
        {
            return UserErrors.NotFound(currentUser.UserId);
        }

        var updated = DomainOperation.Run(() => user.UpdateProfile(request.Name, clock.GetUtcNow()));

        if (updated.IsFailure)
        {
            return updated.Error;
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return user.ToResponse();
    }
}
