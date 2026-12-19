using TaskHub.Application.Common.Results;

namespace TaskHub.Tests.Application;

public class ResultTests
{
    private static readonly Error SomeError = Error.NotFound("thing.not_found", "Não encontrado.");

    [Fact]
    public void ImplicitValue_IsSuccess()
    {
        Result<int> result = 42;

        Assert.True(result.IsSuccess);
        Assert.Null(result.Error);
        Assert.Equal(42, result.Value);
    }

    [Fact]
    public void ImplicitError_IsFailure()
    {
        Result<int> result = SomeError;

        Assert.True(result.IsFailure);
        Assert.Equal(SomeError, result.Error);
    }

    [Fact]
    public void Value_OnFailure_Throws()
    {
        Result<int> result = SomeError;

        Assert.Throws<InvalidOperationException>(() => result.Value);
    }

    [Fact]
    public void ValidationError_CarriesFieldErrors()
    {
        var error = Error.Validation(new Dictionary<string, string[]> { ["Name"] = ["Obrigatório."] });

        Assert.Equal(ErrorType.Validation, error.Type);
        Assert.Equal(["Obrigatório."], error.FieldErrors["Name"]);
    }
}
