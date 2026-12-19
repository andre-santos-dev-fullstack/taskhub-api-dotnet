namespace TaskHub.Application.Abstractions.Persistence;

/// <summary>
/// Unit of Work: confirma, numa única transação, todas as alterações feitas pelos repositórios
/// durante o caso de uso.
/// </summary>
/// <remarks>
/// O <c>DbContext</c> do EF Core já é uma unidade de trabalho: rastreia as mudanças e grava
/// tudo de uma vez, em transação, no <c>SaveChanges</c>. Esta interface não reimplementa nada
/// disso. Ela é implementada pelo próprio DbContext e existe só para que a Application dispare
/// o commit sem depender do EF Core (Dependency Inversion). Por isso os repositórios apenas
/// adicionam e alteram, e nunca chamam SaveChanges por conta própria.
/// </remarks>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
