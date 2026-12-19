using Microsoft.EntityFrameworkCore;
using TaskHub.Application.Common.Pagination;

namespace TaskHub.Infrastructure.Persistence.Repositories;

internal static class QueryableExtensions
{
    /// <summary>Executa a contagem e a página no banco; só a página é materializada.</summary>
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IQueryable<T> query,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<T>(items, page, pageSize, totalCount);
    }

    /// <summary>
    /// Padrão de ILIKE para "contém", com <c>%</c>, <c>_</c> e <c>\</c> da busca escapados: sem isso,
    /// buscar por "100%" casaria com qualquer texto iniciado por "100".
    /// </summary>
    public static string ContainsPattern(string search)
    {
        var escaped = search.Trim()
            .Replace(@"\", @"\\", StringComparison.Ordinal)
            .Replace("%", @"\%", StringComparison.Ordinal)
            .Replace("_", @"\_", StringComparison.Ordinal);

        return $"%{escaped}%";
    }

    public const string LikeEscapeCharacter = @"\";
}
