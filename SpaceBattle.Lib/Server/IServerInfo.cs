namespace SpaceBattle.Lib.Server;

public interface IServerInfo
{
    string Id { get; set; }

    int Capacity { get; set; }

    int ActiveMatches { get; set; }
}
