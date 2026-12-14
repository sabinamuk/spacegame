using SpaceBattle.Lib.Runtime;
using SpaceBattle.Lib.Server;

namespace SpaceBattle.Lib.Matches;

public interface IMatchServerAllocator
{
    string? Allocate(IMatch match);

    void Release(string matchId);
}

public sealed class ServerPoolMatchAllocator : IMatchServerAllocator
{
    private readonly ServerPool _pool;
    private readonly Func<IMatch, MatchSlot> _slotFactory;

    public ServerPoolMatchAllocator(ServerPool pool, Func<IMatch, MatchSlot> slotFactory)
    {
        _pool = pool ?? throw new ArgumentNullException(nameof(pool));
        _slotFactory = slotFactory ?? throw new ArgumentNullException(nameof(slotFactory));
    }

    public string? Allocate(IMatch match) => _pool.TryAllocate(_slotFactory(match));

    public void Release(string matchId)
    {
        _pool.Release(matchId);
    }
}
