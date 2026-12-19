using FluentValidation;
using TaskHub.Domain.Users;

namespace TaskHub.Application.Users.UpdateProfile;

public sealed record UpdateProfileRequest(string Name);

public sealed class UpdateProfileRequestValidator : AbstractValidator<UpdateProfileRequest>
{
    public UpdateProfileRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(User.NameMaxLength);
    }
}
