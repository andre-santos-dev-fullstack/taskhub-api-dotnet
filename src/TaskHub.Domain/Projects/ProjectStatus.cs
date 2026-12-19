namespace TaskHub.Domain.Projects;

public enum ProjectStatus
{
    Active = 0,

    /// <summary>Projeto encerrado: continua consultável, mas não recebe novas tarefas.</summary>
    Archived = 1,
}
