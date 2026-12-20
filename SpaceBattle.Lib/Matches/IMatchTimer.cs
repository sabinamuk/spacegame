using SpaceBattle.Lib.Runtime;

namespace SpaceBattle.Lib.Matches;

public interface IMatchTimer
{
    void Schedule(string matchId, TimeSpan delay, ICommand command);

    void Cancel(string matchId);

    TimeSpan GetRemainingTime(string matchId) =>
        throw new NotSupportedException("This match timer does not expose remaining time.");
}

public sealed class MatchTimer : IMatchTimer
{
    private readonly IScheduler _scheduler;
    private readonly Dictionary<string, ICommand> _commands = new(StringComparer.Ordinal);

    public MatchTimer(IScheduler scheduler)
    {
        _scheduler = scheduler ?? throw new ArgumentNullException(nameof(scheduler));
    }

    public void Schedule(string matchId, TimeSpan delay, ICommand command)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(matchId);
        ArgumentNullException.ThrowIfNull(command);

        if (_commands.TryGetValue(matchId, out var existing))
            _scheduler.Cancel(existing);

        _commands[matchId] = command;
        _scheduler.Schedule(delay, command);
    }

    public void Cancel(string matchId)
    {
        if (_commands.Remove(matchId, out var command))
            _scheduler.Cancel(command);
    }

    public TimeSpan GetRemainingTime(string matchId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(matchId);

        if (!_commands.TryGetValue(matchId, out var command))
            throw new KeyNotFoundException($"Timer '{matchId}' is not scheduled.");

        if (_scheduler is not IScheduledTimeProvider timeProvider)
            throw new NotSupportedException("The scheduler does not expose remaining time.");

        return timeProvider.GetRemainingTime(command);
    }
}
