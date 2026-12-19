using TaskHub.Api.Controllers;
using TaskHub.Application.Common.Results;

namespace TaskHub.Tests.Api;

public class ErrorStatusCodeTests
{
    [Theory]
    [InlineData(ErrorType.Validation, 400)]
    [InlineData(ErrorType.Unauthorized, 401)]
    [InlineData(ErrorType.Forbidden, 403)]
    [InlineData(ErrorType.NotFound, 404)]
    [InlineData(ErrorType.Conflict, 409)]
    public void EachErrorType_MapsToItsHttpStatus(ErrorType type, int expectedStatus)
    {
        Assert.Equal(expectedStatus, ApiControllerBase.StatusCodeFor(type));
    }

    [Fact]
    public void EveryErrorType_HasAnExplicitMapping()
    {
        // Um ErrorType novo sem mapeamento cairia no 500 padrão; este teste obriga a decidir.
        foreach (var type in Enum.GetValues<ErrorType>())
        {
            Assert.NotEqual(500, ApiControllerBase.StatusCodeFor(type));
        }
    }
}
