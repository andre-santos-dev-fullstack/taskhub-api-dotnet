namespace TaskHub.Application.Abstractions.Persistence;

/// <summary>
/// A gravação foi recusada por conflito com o estado atual do banco: outra requisição alterou o
/// mesmo registro (concorrência otimista) ou violou uma restrição de unicidade.
/// </summary>
/// <remarks>
/// A Infrastructure traduz as exceções do EF Core e do Npgsql para esta, então nenhuma camada
/// acima depende do provedor de banco. Ela não vira <c>Result</c>, porque não é uma regra que o caso
/// de uso consiga prever: é uma corrida entre requisições, e o middleware global da Api a responde
/// com 409.
/// </remarks>
public sealed class PersistenceConflictException : Exception
{
    public PersistenceConflictException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
