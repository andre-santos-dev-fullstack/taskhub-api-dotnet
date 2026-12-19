using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskHub.Domain.Users;

namespace TaskHub.Infrastructure.Persistence.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    private const string Table = "users";

    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ConfigureEntityBase(Table);

        builder.Property(u => u.Name).HasMaxLength(User.NameMaxLength).IsRequired();
        builder.Property(u => u.Email).HasMaxLength(User.EmailMaxLength).IsRequired();
        builder.Property(u => u.PasswordHash).HasMaxLength(User.PasswordHashMaxLength).IsRequired();
        builder.Property(u => u.IsActive).IsRequired();
        builder.HasEnumAsText(u => u.Role, Table, "role");

        builder.HasNotBlankCheck(Table, "name");

        // E-mail único apenas entre usuários não excluídos: quem teve a conta excluída pode se
        // cadastrar de novo com o mesmo e-mail. É também a garantia final contra dois cadastros
        // simultâneos, que a checagem prévia do caso de uso não consegue impedir sozinha.
        builder.HasIndex(u => u.Email)
            .IsUnique()
            .HasFilter(EntityConfigurationExtensions.NotDeletedFilter)
            .HasDatabaseName("ux_users_email");
    }
}
