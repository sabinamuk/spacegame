using SpaceBattle.Lib.Matches;

namespace SpaceBattle.Lib.Server;

public sealed record MigrationStarted(string MatchId, string SourceId) : IEvent;
public sealed record MatchPaused(string MatchId) : IEvent;
public sealed record TargetServerAllocated(string MatchId, string TargetId) : IEvent;
public sealed record MatchRestored(string MatchId, string TargetId) : IEvent;
public sealed record MatchResumed(string MatchId, string TargetId) : IEvent;
public sealed record MigrationFinished(string MatchId, string SourceId, string TargetId) : IEvent;
public sealed record MigrationFailed(string MatchId, string Reason) : IEvent;

public interface IMigrationContext
{
    string MatchId { get; }
    string SourceId { get; }
    string TargetId { get; }
    IServerMatchMigrator Migrator { get; }
    bool Committed { get; }
    void Detach();
    void ReserveTarget();
    void Commit();
    void Release();
}

public sealed class BeginMigrationCommand(IMigrationContext context) : ICommand
{
    private bool _started;

    public void Execute()
    {
        if (_started)
            throw new InvalidOperationException("Migration has already started.");
        _started = true;

        try
        {
            context.Migrator.Publish(new MigrationStarted(context.MatchId, context.SourceId));
            new MacroCommand([
                new PauseMatchCommand(context),
                new AllocateTargetServerCommand(context),
                new RestoreMatchCommand(context),
                new ResumeMatchCommand(context),
                new FinishMigrationCommand(context)
            ]).Execute();
        }
        // Subscribers cannot roll back ownership after the slot has moved.
        catch (Exception error) when (!context.Committed)
        {
            new FailMigrationCommand(context, new CancellationReason(error.Message)).Execute();
        }
    }
}

public sealed class PauseMatchCommand(IMigrationContext context) : ICommand
{
    public void Execute()
    {
        context.Detach();
        context.Migrator.Pause(context.MatchId);
        context.Migrator.Publish(new MatchPaused(context.MatchId));
    }
}

public sealed class AllocateTargetServerCommand(IMigrationContext context) : ICommand
{
    public void Execute()
    {
        context.ReserveTarget();
        context.Migrator.Publish(new TargetServerAllocated(context.MatchId, context.TargetId));
    }
}

public sealed class RestoreMatchCommand(IMigrationContext context) : ICommand
{
    public void Execute()
    {
        context.Migrator.Migrate(context.MatchId, context.SourceId, context.TargetId);
        context.Migrator.Publish(new MatchRestored(context.MatchId, context.TargetId));
    }
}

public sealed class ResumeMatchCommand(IMigrationContext context) : ICommand
{
    public void Execute()
    {
        context.Migrator.Resume(context.MatchId, context.TargetId);
        context.Commit();
        context.Migrator.Publish(new MatchServerChanged(context.MatchId, context.TargetId));
        context.Migrator.Publish(new MatchResumed(context.MatchId, context.TargetId));
    }
}

public sealed class FinishMigrationCommand(IMigrationContext context) : ICommand
{
    public void Execute() =>
        context.Migrator.Publish(new MigrationFinished(context.MatchId, context.SourceId, context.TargetId));
}

public sealed class FailMigrationCommand(IMigrationContext context, ICancellationReason reason) : ICommand
{
    public void Execute()
    {
        context.Release();
        try
        {
            context.Migrator.Publish(new MigrationFailed(context.MatchId, reason.Value));
        }
        finally
        {
            context.Migrator.Abort(context.MatchId, reason.Value);
        }
    }
}
