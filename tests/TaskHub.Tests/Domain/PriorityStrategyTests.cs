using TaskHub.Domain.Tasks;
using TaskHub.Domain.Tasks.Prioritization;
using static TaskHub.Tests.Domain.DomainTestData;

namespace TaskHub.Tests.Domain;

public class PriorityStrategyTests
{
    // Prazo informado em horas a partir de Now; null = tarefa sem prazo.
    [Theory]
    [InlineData(null, 10)]
    [InlineData(1.0, 10)]
    [InlineData(-1.0, 20)]
    public void Low_IgnoresProximityAndBumpsOnlyWhenOverdue(double? hoursUntilDue, int expected)
    {
        Assert.Equal(expected, new LowPriorityStrategy().CalculateUrgencyScore(DueIn(hoursUntilDue), Now));
    }

    [Theory]
    [InlineData(null, 20)]
    [InlineData(240.0, 20)]  // 10 dias: fora da janela
    [InlineData(168.0, 20)]  // exatamente 7 dias: início da janela
    [InlineData(72.0, 28)]   // 3 dias: 4 dias consumidos x 2
    [InlineData(12.0, 32)]   // menos de 1 dia: 6 dias consumidos x 2
    [InlineData(-1.0, 50)]
    public void Medium_GrowsLinearlyInTheLastWeek(double? hoursUntilDue, int expected)
    {
        Assert.Equal(expected, new MediumPriorityStrategy().CalculateUrgencyScore(DueIn(hoursUntilDue), Now));
    }

    [Theory]
    [InlineData(null, 40)]
    [InlineData(240.0, 40)]
    [InlineData(168.0, 60)]
    [InlineData(72.0, 60)]
    [InlineData(48.0, 80)]
    [InlineData(1.0, 80)]
    [InlineData(-1.0, 100)]
    public void High_EscalatesInSteps(double? hoursUntilDue, int expected)
    {
        Assert.Equal(expected, new HighPriorityStrategy().CalculateUrgencyScore(DueIn(hoursUntilDue), Now));
    }

    [Fact]
    public void Factory_ResolvesAStrategyForEveryPriority()
    {
        var factory = new PriorityStrategyFactory(AllStrategies());

        foreach (var priority in Enum.GetValues<TaskPriority>())
        {
            Assert.Equal(priority, factory.GetStrategy(priority).Priority);
        }
    }

    [Fact]
    public void Factory_WithAPriorityLeftUncovered_FailsAtConstruction()
    {
        IPriorityStrategy[] incomplete = [new LowPriorityStrategy(), new MediumPriorityStrategy()];

        var exception = Assert.Throws<InvalidOperationException>(() => new PriorityStrategyFactory(incomplete));

        Assert.Contains(nameof(TaskPriority.High), exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Factory_WithDuplicatedPriority_FailsAtConstruction()
    {
        IPriorityStrategy[] duplicated = [.. AllStrategies(), new HighPriorityStrategy()];

        Assert.Throws<InvalidOperationException>(() => new PriorityStrategyFactory(duplicated));
    }

    [Fact]
    public void Calculator_DelegatesToTheTaskPriorityStrategy()
    {
        var calculator = new TaskUrgencyCalculator(new PriorityStrategyFactory(AllStrategies()));
        var task = NewTask(priority: TaskPriority.High, dueDate: Now.AddHours(10));

        Assert.Equal(80, calculator.Calculate(task, Now));
    }

    [Theory]
    [InlineData(TaskItemStatus.Done)]
    [InlineData(TaskItemStatus.Cancelled)]
    public void Calculator_ClosedTaskHasNoUrgency(TaskItemStatus closedStatus)
    {
        var calculator = new TaskUrgencyCalculator(new PriorityStrategyFactory(AllStrategies()));

        Assert.Equal(0, calculator.Calculate(TaskWithStatus(closedStatus), Now));
    }

    [Fact]
    public void Strategies_RankOverdueMediumAboveHighWithoutDueDate()
    {
        var factory = new PriorityStrategyFactory(AllStrategies());

        var overdueMedium = factory.GetStrategy(TaskPriority.Medium).CalculateUrgencyScore(Now.AddHours(-1), Now);
        var highWithoutDueDate = factory.GetStrategy(TaskPriority.High).CalculateUrgencyScore(null, Now);

        Assert.True(overdueMedium > highWithoutDueDate);
    }

    private static DateTimeOffset? DueIn(double? hours) => hours is null ? null : Now.AddHours(hours.Value);
}
