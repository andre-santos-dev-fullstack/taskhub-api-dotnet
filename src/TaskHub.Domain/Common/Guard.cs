using TaskHub.Domain.Exceptions;

namespace TaskHub.Domain.Common;

/// <summary>
/// Validações de invariantes reaproveitadas pelas entidades.
/// </summary>
/// <remarks>
/// A validação de formato da entrada HTTP é feita antes, com FluentValidation, na Application.
/// Estas checagens são a última linha de defesa: garantem que nenhuma entidade exista em
/// estado inválido, venha a chamada de onde vier.
/// </remarks>
internal static class Guard
{
    /// <summary>Exige texto preenchido e dentro do limite; devolve o valor sem espaços nas pontas.</summary>
    public static string Required(string? value, string field, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainValidationException($"{field} é obrigatório.");
        }

        return MaxLength(value.Trim(), field, maxLength);
    }

    /// <summary>Texto opcional: vazio vira <c>null</c>; preenchido respeita o limite.</summary>
    public static string? Optional(string? value, string field, int maxLength) =>
        string.IsNullOrWhiteSpace(value) ? null : MaxLength(value.Trim(), field, maxLength);

    public static Guid NotEmpty(Guid value, string field) =>
        value == Guid.Empty ? throw new DomainValidationException($"{field} é obrigatório.") : value;

    /// <summary>Impede valores numéricos fora do enum, como <c>(TaskPriority)99</c>.</summary>
    public static TEnum Defined<TEnum>(TEnum value, string field)
        where TEnum : struct, Enum =>
        Enum.IsDefined(value) ? value : throw new DomainValidationException($"{field} possui valor inválido: {value}.");

    /// <summary>
    /// Instantes do domínio são sempre UTC. O Npgsql só grava <c>timestamptz</c> com offset zero,
    /// então um horário local aqui é erro de programação, não de entrada do usuário.
    /// </summary>
    public static void Utc(DateTimeOffset value, string parameterName)
    {
        if (value.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("O instante deve estar em UTC.", parameterName);
        }
    }

    private static string MaxLength(string value, string field, int maxLength) =>
        value.Length > maxLength
            ? throw new DomainValidationException($"{field} deve ter no máximo {maxLength} caracteres.")
            : value;
}
