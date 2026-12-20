namespace SpaceBattle.Lib.Matches;

public interface IMatchSnapshot
{
    MatchSnapshotDto Save(MatchStateDto state);

    MatchSnapshotDto? LoadLatest(string matchId);
}
