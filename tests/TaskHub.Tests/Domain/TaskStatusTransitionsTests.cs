using TaskHub.Domain.Tasks;

namespace TaskHub.Tests.Domain;

public class TaskStatusTransitionsTests
{
    private static readonly HashSet<(TaskItemStatus From, TaskItemStatus To)> Expected =
    [
        (TaskItemStatus.Todo, TaskItemStatus.InProgress),
        (TaskItemStatus.Todo, TaskItemStatus.Cancelled),
        (TaskItemStatus.InProgress, TaskItemStatus.Todo),
        (TaskItemStatus.InProgress, TaskItemStatus.Done),
        (TaskItemStatus.InProgress, TaskItemStatus.Cancelled),
        (TaskItemStatus.Done, TaskItemStatus.InProgress),
        (TaskItemStatus.Cancelled, TaskItemStatus.Todo),
    ];

    /// <summary>Todos os pares possíveis: a matriz inteira fica coberta, não só os casos felizes.</summary>
    public static TheoryData<TaskItemStatus, TaskItemStatus> AllPairs()
    {
        var data = new TheoryData<TaskItemStatus, TaskItemStatus>();

        foreach (var from in Enum.GetValues<TaskItemStatus>())
        {
            foreach (var to in Enum.GetValues<TaskItemStatus>())
            {
                data.Add(from, to);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(AllPairs))]
    public void CanTransition_MatchesTheDocumentedStateMachine(TaskItemStatus from, TaskItemStatus to)
    {
        Assert.Equal(Expected.Contains((from, to)), TaskStatusTransitions.CanTransition(from, to));
    }

    [Fact]
    public void AllowedFrom_ListsTargets()
    {
        Assert.Equal(
            [TaskItemStatus.Todo, TaskItemStatus.Done, TaskItemStatus.Cancelled],
            TaskStatusTransitions.AllowedFrom(TaskItemStatus.InProgress).Order());
    }
}
