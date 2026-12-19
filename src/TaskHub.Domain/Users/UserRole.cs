namespace TaskHub.Domain.Users;

/// <summary>Papéis de autorização. <see cref="User"/> é o valor padrão de todo cadastro.</summary>
public enum UserRole
{
    User = 0,
    Admin = 1,
}
