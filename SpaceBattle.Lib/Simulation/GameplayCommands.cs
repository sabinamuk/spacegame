using SpaceBattle.Lib.Matches;
using SpaceBattle.Lib.Values;

namespace SpaceBattle.Lib.Simulation;

public sealed class PrepareGameFieldCommand : ICommand
{
    private readonly IMatch _match;
    private readonly IGameplayContext _context;

    public PrepareGameFieldCommand(IMatch match, IGameplayContext context)
    {
        _match = match ?? throw new ArgumentNullException(nameof(match));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Execute()
    {
        if (_match.State != MatchState.Started)
            throw new InvalidOperationException($"Field can only be prepared for a started match, got {_match.State}.");

        _context.Gameplay.Prepare(_match, _context.Rules);
        _context.Events.Publish(new FieldPrepared(_match.Id));
    }
}

public sealed class CaptureTerritoryCommand : ICommand
{
    private readonly IMatch _match;
    private readonly ITerritory _territory;
    private readonly IAccount _account;
    private readonly IGameplayContext _context;

    public CaptureTerritoryCommand(IMatch match, ITerritory territory, IAccount account, IGameplayContext context)
    {
        _match = match ?? throw new ArgumentNullException(nameof(match));
        _territory = territory ?? throw new ArgumentNullException(nameof(territory));
        _account = account ?? throw new ArgumentNullException(nameof(account));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Execute()
    {
        if (_match.State != MatchState.Started)
            throw new InvalidOperationException($"Territory can only be captured in a started match, got {_match.State}.");

        if (!ReferenceEquals(_context.Gameplay.GetAccount(_match.Id, _account.PlayerId), _account))
            throw new InvalidOperationException($"Account '{_account.PlayerId}' does not belong to match '{_match.Id}'.");

        if (!ReferenceEquals(_context.Gameplay.GetTerritory(_match.Id, _territory.Id), _territory))
            throw new InvalidOperationException($"Territory '{_territory.Id}' does not belong to match '{_match.Id}'.");

        if (_territory.OwnerId == _account.PlayerId)
            return;

        var previousOwner = _territory.OwnerId;
        _territory.OwnerId = _account.PlayerId;
        _context.Events.Publish(new TerritoryCaptured(_match.Id, _territory.Id, _account.PlayerId));

        if (previousOwner.Length > 0)
            _context.Events.Publish(new TerritoryLost(_match.Id, _territory.Id, previousOwner));
    }
}

public sealed class ChangeIncomeSourceOwnerCommand : ICommand
{
    private readonly IMatch _match;
    private readonly IIncomeSource _source;
    private readonly IAccount _account;
    private readonly IGameplayContext _context;

    public ChangeIncomeSourceOwnerCommand(
        IMatch match,
        IIncomeSource source,
        IAccount account,
        IGameplayContext context)
    {
        _match = match ?? throw new ArgumentNullException(nameof(match));
        _source = source ?? throw new ArgumentNullException(nameof(source));
        _account = account ?? throw new ArgumentNullException(nameof(account));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Execute()
    {
        if (_match.State != MatchState.Started)
            throw new InvalidOperationException($"Income source can only change owner in a started match, got {_match.State}.");

        if (!ReferenceEquals(_context.Gameplay.GetAccount(_match.Id, _account.PlayerId), _account))
            throw new InvalidOperationException($"Account '{_account.PlayerId}' does not belong to match '{_match.Id}'.");

        if (!ReferenceEquals(_context.Gameplay.GetIncomeSource(_match.Id, _source.Id), _source))
            throw new InvalidOperationException($"Income source '{_source.Id}' does not belong to match '{_match.Id}'.");

        _source.OwnerId = _account.PlayerId;
        _context.Events.Publish(new IncomeSourceOwnerChanged(_match.Id, _source.Id, _account.PlayerId));
    }
}

public sealed class ProduceIncomeCommand : ICommand
{
    private readonly IMatch _match;
    private readonly IGameplayContext _context;

    public ProduceIncomeCommand(IMatch match, IGameplayContext context)
    {
        _match = match ?? throw new ArgumentNullException(nameof(match));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Execute()
    {
        if (_match.State != MatchState.Started)
            return;

        foreach (var source in _context.Gameplay.GetIncomeSources(_match.Id))
        {
            _context.Events.Publish(new IncomeProduced(_match.Id, source.Id, source.OwnerId, source.Amount));
        }

        var next = _context.Factory.Create("Commands.ProduceIncomeCommand", _match, _context);
        _context.Timer.Schedule(GameplayTimerKeys.Income(_match.Id), _context.Rules.IncomeInterval, next);
    }
}

public sealed class AccreditIncomeCommand : ICommand
{
    private readonly IMatch _match;
    private readonly IAccount _account;
    private readonly IIncomeSource _source;
    private readonly IGameplayContext _context;

    public AccreditIncomeCommand(IMatch match, IAccount account, IIncomeSource source, IGameplayContext context)
    {
        _match = match ?? throw new ArgumentNullException(nameof(match));
        _account = account ?? throw new ArgumentNullException(nameof(account));
        _source = source ?? throw new ArgumentNullException(nameof(source));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Execute()
    {
        if (_match.State != MatchState.Started)
            return;

        _account.Balance = _account.Balance + new Money(_source.Amount);
        _context.Events.Publish(new IncomeAccredited(_match.Id, _account.PlayerId, _source.Amount));
    }
}

public sealed class ExpireMatchTimeCommand : ICommand
{
    private readonly IMatch _match;
    private readonly IGameplayContext _context;

    public ExpireMatchTimeCommand(IMatch match, IGameplayContext context)
    {
        _match = match ?? throw new ArgumentNullException(nameof(match));
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    public void Execute()
    {
        if (_match.State != MatchState.Started)
            return;

        _context.Events.Publish(new MatchTimeExpired(_match.Id));
    }
}
