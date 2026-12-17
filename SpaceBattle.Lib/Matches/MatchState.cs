namespace SpaceBattle.Lib.Matches;

public enum MatchState
{
    Created,
    ConsentRequested,
    Ready,
    Allocated,
    Started,
    Finished,
    Cancelled
}

public static class MatchStateMachine
{
    private static readonly IReadOnlyDictionary<MatchState, MatchState[]> Transitions =
        new Dictionary<MatchState, MatchState[]>
        {
            [MatchState.Created] = new[] { MatchState.ConsentRequested, MatchState.Cancelled },
            [MatchState.ConsentRequested] = new[] { MatchState.Ready, MatchState.Cancelled },
            [MatchState.Ready] = new[] { MatchState.Allocated, MatchState.Cancelled },
            [MatchState.Allocated] = new[] { MatchState.Started, MatchState.Cancelled },
            [MatchState.Started] = new[] { MatchState.Finished },
            [MatchState.Finished] = Array.Empty<MatchState>(),
            [MatchState.Cancelled] = Array.Empty<MatchState>()
        };

    public static void EnsureTransition(MatchState from, MatchState to)
    {
        if (!Transitions[from].Contains(to))
            throw new InvalidOperationException($"Match cannot move from {from} to {to}.");
    }
}
