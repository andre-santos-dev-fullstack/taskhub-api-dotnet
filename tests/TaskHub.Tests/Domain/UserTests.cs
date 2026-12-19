using TaskHub.Domain.Exceptions;
using TaskHub.Domain.Users;
using static TaskHub.Tests.Domain.DomainTestData;

namespace TaskHub.Tests.Domain;

public class UserTests
{
    private const string Hash = "hash-gerado-pela-infrastructure";

    [Fact]
    public void Create_NormalizesEmailAndStartsActive()
    {
        var user = User.Create("  Ana Souza ", "  Ana@Mail.COM ", Hash, UserRole.User, Now);

        Assert.Equal("Ana Souza", user.Name);
        Assert.Equal("ana@mail.com", user.Email);
        Assert.True(user.IsActive);
        Assert.Equal(UserRole.User, user.Role);
        Assert.Equal(Now, user.CreatedAt);
        Assert.Equal(Now, user.UpdatedAt);
        Assert.Null(user.DeletedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("sem-arroba")]
    [InlineData("@dominio.com")]
    [InlineData("ana@")]
    [InlineData("ana@x@y.com")]
    public void Create_WithInvalidEmail_Throws(string email)
    {
        Assert.Throws<DomainValidationException>(() => User.Create("Ana", email, Hash, UserRole.User, Now));
    }

    [Fact]
    public void Create_WithNameAboveLimit_Throws()
    {
        var name = new string('a', User.NameMaxLength + 1);

        Assert.Throws<DomainValidationException>(() => User.Create(name, "ana@mail.com", Hash, UserRole.User, Now));
    }

    [Fact]
    public void Create_WithUndefinedRole_Throws()
    {
        Assert.Throws<DomainValidationException>(() => User.Create("Ana", "ana@mail.com", Hash, (UserRole)99, Now));
    }

    [Fact]
    public void Create_WithoutPasswordHash_Throws()
    {
        Assert.Throws<DomainValidationException>(() => User.Create("Ana", "ana@mail.com", " ", UserRole.User, Now));
    }

    [Fact]
    public void UpdateProfile_ChangesNameAndUpdatedAt()
    {
        var user = User.Create("Ana", "ana@mail.com", Hash, UserRole.User, Now);
        var later = Now.AddHours(1);

        user.UpdateProfile("Ana Lima", later);

        Assert.Equal("Ana Lima", user.Name);
        Assert.Equal(later, user.UpdatedAt);
        Assert.Equal(Now, user.CreatedAt);
    }

    [Fact]
    public void UpdateProfile_WhenDeleted_Throws()
    {
        var user = User.Create("Ana", "ana@mail.com", Hash, UserRole.User, Now);
        user.Delete(Now);

        Assert.Throws<EntityDeletedException>(() => user.UpdateProfile("Outro", Now));
    }
}
