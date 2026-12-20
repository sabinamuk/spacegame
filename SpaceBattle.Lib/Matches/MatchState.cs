namespace SpaceBattle.Lib.Matches;

public enum MatchState
{
    Created,
    ConsentRequested,
    Ready,
    Allocated,
    Started,
    Finished,
    Cancelled,
    Aborted
}

public static class MatchStateMachine
{
    private static readonly IReadOnlyDictionary<MatchState, MatchState[]> Transitions =
        new Dictionary<MatchState, MatchState[]>
        {
            [MatchState.Created] = new[] { MatchState.ConsentRequested, MatchState.Cancelled, MatchState.Aborted },
            [MatchState.ConsentRequested] = new[] { MatchState.Ready, MatchState.Cancelled, MatchState.Aborted },
            [MatchState.Ready] = new[] { MatchState.Allocated, MatchState.Cancelled, MatchState.Aborted },
            [MatchState.Allocated] = new[] { MatchState.Started, MatchState.Cancelled, MatchState.Aborted },
            [MatchState.Started] = new[] { MatchState.Finished, MatchState.Aborted },
            [MatchState.Finished] = Array.Empty<MatchState>(),
            [MatchState.Cancelled] = Array.Empty<MatchState>(),
            [MatchState.Aborted] = Array.Empty<MatchState>()
        };

    public static void EnsureTransition(MatchState from, MatchState to)
    {
        if (!Transitions[from].Contains(to))
            throw new InvalidOperationException($"Match cannot move from {from} to {to}.");
    }
}
