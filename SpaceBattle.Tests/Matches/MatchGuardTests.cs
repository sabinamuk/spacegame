using SpaceBattle.Lib.Matches;

namespace SpaceBattle.Tests.Matches;

public class MatchGuardTests
{
    [Fact]
    public void Accept_before_consent_throws()
    {
        var feature = new MatchFeature();
        var match = MatchFactory.Create("m1", "p1", "p2");

        Assert.Throws<InvalidOperationException>(
            () => feature.Commands.Create("Commands.AcceptMatchCommand", match, MatchFactory.Player("p1"), feature.Context).Execute());
    }

    [Fact]
    public void Accept_from_unknown_player_throws()
    {
        var feature = new MatchFeature();
        var match = feature.CreateMatch("m1", "p1", "p2");

        Assert.Throws<InvalidOperationException>(
            () => feature.Commands.Create("Commands.AcceptMatchCommand", match, MatchFactory.Player("p9"), feature.Context).Execute());
    }

    [Fact]
    public void Check_ready_before_consent_throws()
    {
        var feature = new MatchFeature();
        var match = MatchFactory.Create("m1", "p1", "p2");

        Assert.Throws<InvalidOperationException>(
            () => feature.Commands.Create("Commands.CheckPlayersReadyCommand", match, feature.Context).Execute());
    }

    [Fact]
    public void Start_without_allocation_throws()
    {
        var feature = new MatchFeature();
        var match = MatchFactory.Create("m1", "p1", "p2");

        Assert.Throws<InvalidOperationException>(
            () => feature.Commands.Create("Commands.StartMatchCommand", match, feature.Context).Execute());
    }

    [Fact]
    public void Cancel_after_start_throws()
    {
        var feature = new MatchFeature();
        var match = feature.CreateMatch("m1", "p1", "p2");
        feature.Accept(match, "p1");
        feature.Accept(match, "p2");

        Assert.Throws<InvalidOperationException>(
            () => feature.Commands.Create("Commands.CancelMatchCommand", match, new CancellationReason("late"), feature.Context).Execute());
    }

    [Fact]
    public void State_machine_accepts_legal_and_rejects_illegal_transitions()
    {
        MatchStateMachine.EnsureTransition(MatchState.Created, MatchState.ConsentRequested);

        Assert.Throws<InvalidOperationException>(
            () => MatchStateMachine.EnsureTransition(MatchState.Started, MatchState.Cancelled));
    }
}
