using Moq;
using SpaceBattle.Lib;
using Ioc = App.Ioc;

namespace SpaceBattle.Tests;

public class ShootCommandStandardRegistrationTests
{
    private readonly GameObjectRepository _repository = new();
    private readonly Game _game = new();

    public ShootCommandStandardRegistrationTests()
    {
        new App.Scopes.InitCommand().Execute();
        new App.Scopes.ClearCurrentScopeCommand().Execute();
        var scope = Ioc.Resolve<object>("IoC.Scope.Create");
        Ioc.Resolve<App.ICommand>("IoC.Scope.Current.Set", scope).Execute();

        new RegisterIoCDependencyActionsStart().Execute();
        new RegisterIoCDependencyMoveCommand().Execute();
        new RegisterIoCDependencyMovingObjectAdapter().Execute();

        Ioc.Resolve<App.ICommand>("IoC.Register", "Torpedo.NewId",
            (object[] _) => (object)"torpedo1").Execute();

        _repository.Set("ship1", new Dictionary<string, object>
        {
            ["position"] = new Vector(5, 3),
            ["velocity"] = new Vector(1, 0)
        });
    }

    private IDictionary<string, object> MakeOrder() => new Dictionary<string, object>
    {
        ["gameObjectId"] = "ship1",
        ["repository"] = _repository,
        ["queue"] = _game
    };

    [Fact]
    public void StandardMoveRegistration_MovesTorpedoAfterGameUpdate()
    {
        Ioc.Resolve<App.ICommand>("IoC.Register", "Specs.Move",
            (object[] _) => (object)new List<string> { "Commands.Move" }).Execute();

        new ShootCommand(MakeOrder()).Execute();

        Assert.Equal(2, _repository.Count);
        Assert.Equal(new Vector(5, 3), _repository.Get("torpedo1")["position"]);

        _game.Update();

        Assert.Equal(new Vector(6, 3), _repository.Get("torpedo1")["position"]);
    }

    [Fact]
    public void FailedStart_LeavesOnlyShipInRepository()
    {
        Assert.ThrowsAny<Exception>(() => new ShootCommand(MakeOrder()).Execute());

        Assert.Equal(1, _repository.Count);
        Assert.Throws<KeyNotFoundException>(() => _repository.Get("torpedo1"));
    }

    [Fact]
    public void FailedQueueReceive_LeavesOnlyShipInRepository()
    {
        Ioc.Resolve<App.ICommand>("IoC.Register", "Specs.Move",
            (object[] _) => (object)new List<string> { "Commands.Move" }).Execute();
        var queue = new Mock<ICommandReceiver>();
        queue.Setup(q => q.Receive(It.IsAny<ICommand>())).Throws(new InvalidOperationException("queue is full"));
        var order = new Dictionary<string, object>
        {
            ["gameObjectId"] = "ship1",
            ["repository"] = _repository,
            ["queue"] = queue.Object
        };

        Assert.Throws<InvalidOperationException>(() => new ShootCommand(order).Execute());

        Assert.Equal(1, _repository.Count);
    }
}
