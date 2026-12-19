namespace TaskHub.Application.Common.Pagination;

/// <summary>Uma página de resultados, com os dados necessários para o cliente navegar.</summary>
/// <typeparam name="T">Tipo dos itens.</typeparam>
public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => TotalCount == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);

    public bool HasNextPage => Page < TotalPages;

    /// <summary>Converte os itens mantendo os metadados de paginação (entidade → DTO).</summary>
    public PagedResult<TOut> Map<TOut>(Func<T, TOut> map) =>
        new(Items.Select(map).ToList(), Page, PageSize, TotalCount);
}

/// <summary>Limites de paginação compartilhados pelas consultas.</summary>
public static class Paging
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 20;

    /// <summary>Teto que protege o banco de páginas arbitrariamente grandes.</summary>
    public const int MaxPageSize = 100;
}

public enum SortDirection
{
    Asc,
    Desc,
}
