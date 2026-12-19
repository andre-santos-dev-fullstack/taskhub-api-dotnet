using NSubstitute;
using TaskHub.Application.Abstractions.Persistence;
using TaskHub.Application.Abstractions.Security;
using TaskHub.Application.Common.Results;
using TaskHub.Application.Users.GetCurrentUser;
using TaskHub.Application.Users.Login;
using TaskHub.Application.Users.Register;
using TaskHub.Application.Users.UpdateProfile;
using TaskHub.Domain.Users;
using static TaskHub.Tests.Domain.DomainTestData;

namespace TaskHub.Tests.Application;

public class UserHandlersTests
{
    private const string Password = "SenhaForte1";
    private const string StoredHash = "hash-armazenado";

    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IPasswordHasher _hasher = Substitute.For<IPasswordHasher>();
    private readonly IAccessTokenProvider _tokens = Substitute.For<IAccessTokenProvider>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly FixedTimeProvider _clock = new(Now);

    [Fact]
    public async Task Register_HashesPasswordAndPersistsAsRegularUser()
    {
        _hasher.Hash(Password).Returns(StoredHash);

        var result = await Register().HandleAsync(new RegisterUserRequest("Ana", "Ana@Mail.com", Password), default);

        Assert.True(result.IsSuccess);
        Assert.Equal("ana@mail.com", result.Value.Email);
        Assert.Equal(UserRole.User, result.Value.Role);
        _users.Received(1).Add(Arg.Is<User>(u => u.PasswordHash == StoredHash));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Register_WithEmailInUse_ReturnsConflictWithoutSaving()
    {
        _users.EmailExistsAsync("ana@mail.com", Arg.Any<CancellationToken>()).Returns(true);

        var result = await Register().HandleAsync(new RegisterUserRequest("Ana", "ana@mail.com", Password), default);

        Assert.Equal(ErrorType.Conflict, result.Error?.Type);
        Assert.Equal("user.email_in_use", result.Error?.Code);
        _users.DidNotReceive().Add(Arg.Any<User>());
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Register_WithInvalidInput_ReturnsFieldErrorsWithoutTouchingRepository()
    {
        var result = await Register().HandleAsync(new RegisterUserRequest("", "invalido", "123"), default);

        Assert.Equal(ErrorType.Validation, result.Error?.Type);
        Assert.Contains("Name", result.Error!.FieldErrors.Keys);
        Assert.Contains("Email", result.Error.FieldErrors.Keys);
        Assert.Contains("Password", result.Error.FieldErrors.Keys);
        await _users.DidNotReceive().EmailExistsAsync(Arg.Any<string>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Login_WithValidCredentials_ReturnsBearerToken()
    {
        var user = ExistingUser();
        _users.GetByEmailAsync("ana@mail.com", Arg.Any<CancellationToken>()).Returns(user);
        _hasher.Verify(StoredHash, Password).Returns(true);
        _tokens.Create(user).Returns(new AccessToken("jwt", Now.AddHours(1)));

        var result = await Login().HandleAsync(new LoginRequest(" ANA@mail.com ", Password), default);

        Assert.True(result.IsSuccess);
        Assert.Equal("jwt", result.Value.AccessToken);
        Assert.Equal("Bearer", result.Value.TokenType);
        Assert.Equal(user.Id, result.Value.User.Id);
    }

    [Fact]
    public async Task Login_WithWrongPassword_ReturnsInvalidCredentials()
    {
        _users.GetByEmailAsync("ana@mail.com", Arg.Any<CancellationToken>()).Returns(ExistingUser());
        _hasher.Verify(StoredHash, Arg.Any<string>()).Returns(false);

        var result = await Login().HandleAsync(new LoginRequest("ana@mail.com", "Errada123"), default);

        AssertInvalidCredentials(result);
    }

    [Fact]
    public async Task Login_WithUnknownEmail_ReturnsTheSameFailureAsWrongPassword()
    {
        var result = await Login().HandleAsync(new LoginRequest("ninguem@mail.com", Password), default);

        AssertInvalidCredentials(result);
        _tokens.DidNotReceive().Create(Arg.Any<User>());
    }

    [Fact]
    public async Task GetCurrentUser_WhenUserNoLongerExists_ReturnsNotFound()
    {
        var handler = new GetCurrentUserHandler(_users, new FakeCurrentUser(Guid.NewGuid()));

        var result = await handler.HandleAsync(default);

        Assert.Equal(ErrorType.NotFound, result.Error?.Type);
    }

    [Fact]
    public async Task UpdateProfile_ChangesNameAndSaves()
    {
        var user = ExistingUser();
        _users.GetByIdAsync(user.Id, Arg.Any<CancellationToken>()).Returns(user);
        var handler = new UpdateProfileHandler(
            _users, new FakeCurrentUser(user.Id), _unitOfWork, new UpdateProfileRequestValidator(), _clock);

        var result = await handler.HandleAsync(new UpdateProfileRequest("Ana Lima"), default);

        Assert.Equal("Ana Lima", result.Value.Name);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    private static User ExistingUser() => User.Create("Ana", "ana@mail.com", StoredHash, UserRole.User, Now);

    private static void AssertInvalidCredentials(Result<AuthResponse> result)
    {
        Assert.Equal(ErrorType.Unauthorized, result.Error?.Type);
        Assert.Equal("auth.invalid_credentials", result.Error?.Code);
    }

    private RegisterUserHandler Register() =>
        new(_users, _hasher, _unitOfWork, new RegisterUserRequestValidator(), _clock);

    private LoginHandler Login() => new(_users, _hasher, _tokens, new LoginRequestValidator());
}
