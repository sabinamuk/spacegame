namespace SpaceBattle.Lib.Matches;

public sealed record MatchSnapshotDto(
    string MatchId,
    DateTimeOffset CreatedAt,
    MatchStateDto State)
{
    public MatchSnapshotDto Copy() => this with { State = State.Copy() };
}
