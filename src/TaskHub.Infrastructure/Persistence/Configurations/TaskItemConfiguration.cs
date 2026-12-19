using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskHub.Domain.Projects;
using TaskHub.Domain.Tasks;

namespace TaskHub.Infrastructure.Persistence.Configurations;

internal sealed class TaskItemConfiguration : IEntityTypeConfiguration<TaskItem>
{
    // A entidade se chama TaskItem só por causa da colisão com System.Threading.Tasks.Task;
    // no banco o nome natural é "tasks".
    private const string Table = "tasks";

    public void Configure(EntityTypeBuilder<TaskItem> builder)
    {
        builder.ConfigureEntityBase(Table);

        builder.Property(t => t.ProjectId).IsRequired();
        builder.Property(t => t.Title).HasMaxLength(TaskItem.TitleMaxLength).IsRequired();
        builder.Property(t => t.Description).HasMaxLength(TaskItem.DescriptionMaxLength);
        builder.Property(t => t.DueDate).HasColumnType(EntityConfigurationExtensions.TimestampType);
        builder.HasEnumAsText(t => t.Priority, Table, "priority");
        builder.HasEnumAsText(t => t.Status, Table, "status");

        builder.HasNotBlankCheck(Table, "title");

        builder.HasOne<Project>()
            .WithMany()
            .HasForeignKey(t => t.ProjectId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_tasks_project_id");

        // Listagem padrão (tarefas do projeto, mais recentes primeiro) e filtro por status.
        builder.HasIndex(t => new { t.ProjectId, t.CreatedAt })
            .HasFilter(EntityConfigurationExtensions.NotDeletedFilter)
            .HasDatabaseName("ix_tasks_project_id_created_at");

        builder.HasIndex(t => new { t.ProjectId, t.Status })
            .HasFilter(EntityConfigurationExtensions.NotDeletedFilter)
            .HasDatabaseName("ix_tasks_project_id_status");

        // Filtro "vence até" e ordenação por prazo; tarefas sem prazo ficam fora do índice.
        builder.HasIndex(t => new { t.ProjectId, t.DueDate })
            .HasFilter("deleted_at IS NULL AND due_date IS NOT NULL")
            .HasDatabaseName("ix_tasks_project_id_due_date");
    }
}
