namespace SpaceBattle.Lib.Server;

public interface IServerTransport
{
    RoutingResult Send(string nodeId, string matchId, ICommand command);
}

public sealed class InProcessTransport(ServerPool pool) : IServerTransport
{
    public RoutingResult Send(string nodeId, string matchId, ICommand command) =>
        pool.DeliverLocal(nodeId, matchId, command);
}

internal sealed class ForwardCommand(IServerTransport transport, string nodeId, string matchId, ICommand command) : ICommand
{
    public RoutingResult Result { get; private set; }

    public void Execute()
    {
        var result = transport.Send(nodeId, matchId, command);
        Result = result == RoutingResult.Accepted ? RoutingResult.Forwarded : result;
    }
}

public sealed class MessageRouter(string localNode, ServerPool pool, IServerTransport transport)
{
    public RoutingResult Route(string matchId, ICommand command)
    {
        var host = pool.FindHost(matchId);
        if (host is null)
            return RoutingResult.MatchNotFound;
        if (host == localNode)
            return pool.DeliverLocal(localNode, matchId, command);

        var forward = new ForwardCommand(transport, host, matchId, command);
        forward.Execute();
        return forward.Result;
    }
}
