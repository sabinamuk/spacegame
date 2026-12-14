namespace SpaceBattle.Lib.Matches;

public sealed class CreateMatchCommand : ICommand
{
    private readonly IMatch _match;
    private readonly IMatchContext _context;

    public CreateMatchCommand(IMatch match, IMatchContext context)
    {
        _match = match ?? throw new ArgumentNullException(nameof(match));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Execute()
    {
        if (_match.State != MatchState.Created)
            throw new InvalidOperationException($"Match '{_match.Id}' is already {_match.State}.");

        var players = _match.Players;

        if (players is null || players.Length < _context.Rules.MinPlayers || players.Length > _context.Rules.MaxPlayers)
            throw new InvalidOperationException(
                $"Match '{_match.Id}' must have from {_context.Rules.MinPlayers} to {_context.Rules.MaxPlayers} players.");

        _context.Store.Register(_match);
        _context.Events.Publish(new MatchCreated(_match.Id, players));
    }
}

public sealed class RequestMatchConsentCommand : ICommand
{
    private readonly IMatch _match;
    private readonly IMatchContext _context;

    public RequestMatchConsentCommand(IMatch match, IMatchContext context)
    {
        _match = match ?? throw new ArgumentNullException(nameof(match));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Execute()
    {
        MatchStateMachine.EnsureTransition(_match.State, MatchState.ConsentRequested);
        _match.State = MatchState.ConsentRequested;
        _context.Events.Publish(new MatchConsentRequested(_match.Id));

        var timeout = _context.Factory.Create("Commands.TimeoutConsentCommand", _match, _context);
        _context.Timer.Schedule(_match.Id, _context.Rules.ConsentTimeout, timeout);
    }
}

public sealed class AcceptMatchCommand : ICommand
{
    private readonly IMatch _match;
    private readonly IMatchPlayer _player;
    private readonly IMatchContext _context;

    public AcceptMatchCommand(IMatch match, IMatchPlayer player, IMatchContext context)
    {
        _match = match ?? throw new ArgumentNullException(nameof(match));
        _player = player ?? throw new ArgumentNullException(nameof(player));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Execute()
    {
        if (_match.State != MatchState.ConsentRequested)
            throw new InvalidOperationException($"Match '{_match.Id}' is not waiting for consent.");

        if (!_context.Store.ContainsPlayer(_match.Id, _player.PlayerId))
            throw new InvalidOperationException($"Player '{_player.PlayerId}' is not part of match '{_match.Id}'.");

        if (_player.Accepted)
            return;

        _player.Accepted = true;
        _context.Events.Publish(new PlayerAcceptedMatch(_match.Id, _player.PlayerId));
    }
}

public sealed class CheckPlayersReadyCommand : ICommand
{
    private readonly IMatch _match;
    private readonly IMatchContext _context;

    public CheckPlayersReadyCommand(IMatch match, IMatchContext context)
    {
        _match = match ?? throw new ArgumentNullException(nameof(match));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Execute()
    {
        if (_match.State != MatchState.ConsentRequested)
            throw new InvalidOperationException($"Match '{_match.Id}' is not waiting for consent.");

        var players = _context.Store.GetPlayers(_match.Id);

        if (!players.All(player => player.Accepted))
            return;

        MatchStateMachine.EnsureTransition(_match.State, MatchState.Ready);
        _match.State = MatchState.Ready;
        _context.Events.Publish(new PlayersReady(_match.Id));
    }
}

public sealed class AllocateServerCommand : ICommand
{
    private readonly IMatch _match;
    private readonly IMatchContext _context;

    public AllocateServerCommand(IMatch match, IMatchContext context)
    {
        _match = match ?? throw new ArgumentNullException(nameof(match));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Execute()
    {
        MatchStateMachine.EnsureTransition(_match.State, MatchState.Allocated);

        var serverId = _context.Allocator.Allocate(_match);

        if (serverId is null)
        {
            var reason = new CancellationReason("No free server");
            _context.Factory.Create("Commands.CancelMatchCommand", _match, reason, _context).Execute();
            return;
        }

        _match.ServerId = serverId;
        _match.State = MatchState.Allocated;
        _context.Events.Publish(new ServerAllocated(_match.Id, serverId));
    }
}

public sealed class StartMatchCommand : ICommand
{
    private readonly IMatch _match;
    private readonly IMatchContext _context;

    public StartMatchCommand(IMatch match, IMatchContext context)
    {
        _match = match ?? throw new ArgumentNullException(nameof(match));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Execute()
    {
        MatchStateMachine.EnsureTransition(_match.State, MatchState.Started);
        _match.State = MatchState.Started;
        _context.Events.Publish(new MatchStarted(_match.Id));
    }
}

public sealed class CancelMatchCommand : ICommand
{
    private readonly IMatch _match;
    private readonly ICancellationReason _reason;
    private readonly IMatchContext _context;

    public CancelMatchCommand(IMatch match, ICancellationReason reason, IMatchContext context)
    {
        _match = match ?? throw new ArgumentNullException(nameof(match));
        _reason = reason ?? throw new ArgumentNullException(nameof(reason));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Execute()
    {
        if (_match.State == MatchState.Cancelled)
            return;

        MatchStateMachine.EnsureTransition(_match.State, MatchState.Cancelled);
        _match.CancellationReason = _reason.Value;
        _match.State = MatchState.Cancelled;
        _context.Events.Publish(new MatchCancelled(_match.Id, _reason.Value));
    }
}

public sealed class TimeoutConsentCommand : ICommand
{
    private readonly IMatch _match;
    private readonly IMatchContext _context;

    public TimeoutConsentCommand(IMatch match, IMatchContext context)
    {
        _match = match ?? throw new ArgumentNullException(nameof(match));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Execute()
    {
        if (_match.State != MatchState.ConsentRequested)
            return;

        _context.Events.Publish(new ConsentTimedOut(_match.Id));
    }
}
