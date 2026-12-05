using SpaceBattle.Lib;
using SpaceBattle.Lib.Commands;

namespace SpaceBattle.Tests.Runtime;

public sealed class ManualTimeProvider : TimeProvider
{
    private long _timestamp;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override long GetTimestamp() => _timestamp;

    public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch.AddTicks(_timestamp);

    public void Advance(TimeSpan delta) => _timestamp += delta.Ticks;
}

public sealed class ActionCommand : ICommand
{
    private readonly Action _action;

    public ActionCommand(Action action) => _action = action;

    public void Execute() => _action();
}

public sealed class ThrowingCommand : ICommand
{
    public void Execute() => throw new InvalidOperationException("boom");
}

public sealed class RecordingErrorHandler : ICommandErrorHandler
{
    public List<(ICommand Command, Exception Error)> Errors { get; } = new();

    public void Handle(ICommand command, Exception error) => Errors.Add((command, error));
}
