using TaskHub.Infrastructure.Persistence.Repositories;

namespace TaskHub.Tests.Infrastructure;

public class QueryableExtensionsTests
{
    [Theory]
    [InlineData("tarefa", "%tarefa%")]
    [InlineData("  tarefa  ", "%tarefa%")]
    [InlineData("100%", @"%100\%%")]
    [InlineData("a_b", @"%a\_b%")]
    [InlineData(@"c:\temp", @"%c:\\temp%")]
    public void ContainsPattern_EscapesLikeWildcards(string search, string expected)
    {
        Assert.Equal(expected, QueryableExtensions.ContainsPattern(search));
    }
}
