using SpaceBattle.Lib.CodeGeneration;
using SpaceBattle.Lib.Server;

namespace SpaceBattle.Tests.CodeGeneration;

public class ServerAdapterContractTests
{
    public interface IExtendedServer : IServerInfo { }
    public interface IServerEvents { event Action Started; }
    public interface IWorkerIndex { int this[int index] { get; } }

    [Theory]
    [InlineData(typeof(string))]
    [InlineData(typeof(IEnumerable<string>))]
    [InlineData(typeof(IExtendedServer))]
    [InlineData(typeof(IServerEvents))]
    [InlineData(typeof(IWorkerIndex))]
    public void Unsupported_server_contract_is_rejected_before_caching(Type contract)
    {
        var cache = new AdapterTypeCache();
        var generator = new AdapterGenerator(cache);
        Assert.Throws<ArgumentException>(() => generator.GetOrCreate(contract));
        Assert.False(cache.TryGet(contract, out _));
    }

    [Fact]
    public void Server_info_adapter_is_reused_by_type()
    {
        var cache = new AdapterTypeCache();
        var generator = new AdapterGenerator(cache);
        var first = generator.Create<IServerInfo>(new Dictionary<string, object>());
        var second = generator.Create<IServerInfo>(new Dictionary<string, object>());
        Assert.True(cache.TryGet(typeof(IServerInfo), out var type));
        Assert.Equal(type, first.GetType());
        Assert.Equal(type, second.GetType());
    }
}
