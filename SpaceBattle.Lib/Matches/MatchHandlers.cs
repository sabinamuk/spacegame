namespace SpaceBattle.Lib.Matches;

public sealed class MatchCreatedHandler : IEventHandler
{
    private readonly IMatchContext _context;

    public MatchCreatedHandler(IMatchContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Handle(IEvent domainEvent)
    {
        var match = _context.Store.GetMatch(domainEvent.MatchId);
        _context.Factory.Create("Commands.RequestMatchConsentCommand", match, _context).Execute();
    }
}

public sealed class PlayerAcceptedHandler : IEventHandler
{
    private readonly IMatchContext _context;

    public PlayerAcceptedHandler(IMatchContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Handle(IEvent domainEvent)
    {
        var match = _context.Store.GetMatch(domainEvent.MatchId);
        _context.Factory.Create("Commands.CheckPlayersReadyCommand", match, _context).Execute();
    }
}

public sealed class PlayersReadyHandler : IEventHandler
{
    private readonly IMatchContext _context;

    public PlayersReadyHandler(IMatchContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Handle(IEvent domainEvent)
    {
        _context.Timer.Cancel(domainEvent.MatchId);

        var match = _context.Store.GetMatch(domainEvent.MatchId);
        _context.Factory.Create("Commands.AllocateServerCommand", match, _context).Execute();
    }
}

public sealed class ServerAllocatedHandler : IEventHandler
{
    private readonly IMatchContext _context;

    public ServerAllocatedHandler(IMatchContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Handle(IEvent domainEvent)
    {
        var match = _context.Store.GetMatch(domainEvent.MatchId);
        _context.Factory.Create("Commands.StartMatchCommand", match, _context).Execute();
    }
}

public sealed class ConsentTimedOutHandler : IEventHandler
{
    private readonly IMatchContext _context;

    public ConsentTimedOutHandler(IMatchContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Handle(IEvent domainEvent)
    {
        var match = _context.Store.GetMatch(domainEvent.MatchId);
        var reason = new CancellationReason("Consent timeout");
        _context.Factory.Create("Commands.CancelMatchCommand", match, reason, _context).Execute();
    }
}

public sealed class MatchCancelledHandler : IEventHandler
{
    private readonly IMatchContext _context;

    public MatchCancelledHandler(IMatchContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Handle(IEvent domainEvent)
    {
        _context.Allocator.Release(domainEvent.MatchId);
        _context.Timer.Cancel(domainEvent.MatchId);
    }
}

public sealed class MatchStatusProjection : IEventHandler
{
    private readonly IMatchContext _context;

    public MatchStatusProjection(IMatchContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Handle(IEvent domainEvent)
    {
        var match = _context.Store.GetMatch(domainEvent.MatchId);
        var status = _context.Store.GetStatus(domainEvent.MatchId);

        status.State = match.State;
        status.AcceptedCount = _context.Store.GetPlayers(domainEvent.MatchId).Count(player => player.Accepted);
        status.ServerId = match.ServerId;
        status.CancellationReason = match.CancellationReason;
    }
}
