namespace SpaceBattle.Lib.Matches;

public interface IMatch
{
    string Id { get; set; }

    MatchState State { get; set; }

    string[] Players { get; set; }

    string? ServerId { get; set; }

    string? CancellationReason { get; set; }
}

public interface IMatchPlayer
{
    string PlayerId { get; set; }

    bool Accepted { get; set; }
}

public interface IMatchStatusView
{
    string MatchId { get; set; }

    MatchState State { get; set; }

    int AcceptedCount { get; set; }

    string? ServerId { get; set; }

    string? CancellationReason { get; set; }
}
