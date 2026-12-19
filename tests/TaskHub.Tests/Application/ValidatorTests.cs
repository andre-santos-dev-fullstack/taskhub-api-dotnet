using TaskHub.Application.Common.Pagination;
using TaskHub.Application.Projects.List;
using TaskHub.Application.Tasks.ChangeStatus;
using TaskHub.Application.Users.Register;
using TaskHub.Domain.Tasks;

namespace TaskHub.Tests.Application;

public class ValidatorTests
{
    [Theory]
    [InlineData("Curta1")]          // menos de 8 caracteres
    [InlineData("semmaiuscula1")]
    [InlineData("SEMMINUSCULA1")]
    [InlineData("SemDigitoAqui")]
    public void RegisterUser_RejectsWeakPasswords(string password)
    {
        var result = new RegisterUserRequestValidator().Validate(new RegisterUserRequest("Ana", "ana@mail.com", password));

        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterUserRequest.Password));
    }

    [Fact]
    public void RegisterUser_AcceptsValidRequest()
    {
        var result = new RegisterUserRequestValidator().Validate(new RegisterUserRequest("Ana", "ana@mail.com", "SenhaForte1"));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void RegisterUser_RejectsInvalidEmail()
    {
        var result = new RegisterUserRequestValidator().Validate(new RegisterUserRequest("Ana", "nao-e-email", "SenhaForte1"));

        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterUserRequest.Email));
    }

    [Theory]
    [InlineData(0, 20)]
    [InlineData(1, 0)]
    [InlineData(1, Paging.MaxPageSize + 1)]
    public void ListProjects_RejectsInvalidPaging(int page, int pageSize)
    {
        var result = new ListProjectsQueryValidator().Validate(new ListProjectsQuery { Page = page, PageSize = pageSize });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void ChangeTaskStatus_RejectsValueOutsideEnum()
    {
        var result = new ChangeTaskStatusRequestValidator().Validate(new ChangeTaskStatusRequest((TaskItemStatus)99));

        Assert.False(result.IsValid);
    }
}
