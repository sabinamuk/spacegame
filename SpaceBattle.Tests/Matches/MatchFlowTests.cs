using SpaceBattle.Lib.Matches;

namespace SpaceBattle.Tests.Matches;

public class MatchFlowTests
{
    [Fact]
    public void Create_requests_consent_and_schedules_timeout()
    {
        var feature = new MatchFeature();

        var match = feature.CreateMatch("m1", "p1", "p2");

        Assert.Equal(MatchState.ConsentRequested, match.State);
        Assert.Equal(1, feature.Scheduler.Pending);
        Assert.Equal(2, feature.Context.Store.GetPlayers("m1").Count);

        var status = feature.Store.GetStatus("m1");
        Assert.Equal(MatchState.ConsentRequested, status.State);
        Assert.Equal(0, status.AcceptedCount);
        Assert.Equal(string.Empty, status.ServerId);
        Assert.Equal(string.Empty, status.CancellationReason);
    }

    [Fact]
    public void Both_players_accept_and_match_starts()
    {
        var feature = new MatchFeature();
        var match = feature.CreateMatch("m1", "p1", "p2");

        feature.Accept(match, "p1");
        Assert.Equal(MatchState.ConsentRequested, match.State);
        Assert.Equal(1, feature.Store.GetStatus("m1").AcceptedCount);
        Assert.Equal(1, feature.Scheduler.Pending);

        feature.Accept(match, "p2");

        Assert.Equal(MatchState.Started, match.State);
        Assert.Equal("server-1", match.ServerId);
        Assert.Equal(0, feature.Scheduler.Pending);
        Assert.Equal(1, feature.Allocator.Allocations);
        Assert.Empty(feature.Allocator.Released);

        var status = feature.Store.GetStatus("m1");
        Assert.Equal(MatchState.Started, status.State);
        Assert.Equal(2, status.AcceptedCount);
        Assert.Equal("server-1", status.ServerId);
    }

    [Fact]
    public void Repeated_accept_is_idempotent()
    {
        var feature = new MatchFeature();
        var match = feature.CreateMatch("m1", "p1", "p2");

        feature.Accept(match, "p1");
        feature.Accept(match, "p1");

        Assert.Equal(1, feature.Store.GetStatus("m1").AcceptedCount);
        Assert.Equal(MatchState.ConsentRequested, match.State);
    }

    [Fact]
    public void Timeout_cancels_match()
    {
        var feature = new MatchFeature();
        var match = feature.CreateMatch("m1", "p1", "p2");

        feature.Scheduler.Advance(TimeSpan.FromSeconds(20));

        Assert.Equal(MatchState.Cancelled, match.State);
        Assert.Equal("Consent timeout", match.CancellationReason);
        Assert.Equal(0, feature.Scheduler.Pending);
        Assert.Equal(new[] { "m1" }, feature.Allocator.Released);
        Assert.Equal(MatchState.Cancelled, feature.Store.GetStatus("m1").State);
        Assert.Equal("Consent timeout", feature.Store.GetStatus("m1").CancellationReason);
    }

    [Fact]
    public void Timeout_after_consent_is_ignored()
    {
        var feature = new MatchFeature();
        var match = feature.CreateMatch("m1", "p1", "p2");
        feature.Accept(match, "p1");
        feature.Accept(match, "p2");
        feature.Scheduler.Advance(TimeSpan.FromSeconds(20));

        feature.Commands.Create("Commands.TimeoutConsentCommand", match, feature.Context).Execute();

        Assert.Equal(MatchState.Started, match.State);
        Assert.Empty(feature.Allocator.Released);
    }

    [Fact]
    public void No_free_server_cancels_match()
    {
        var feature = new MatchFeature();
        feature.Allocator.ServerId = null;
        var match = feature.CreateMatch("m1", "p1", "p2");

        feature.Accept(match, "p1");
        feature.Accept(match, "p2");

        Assert.Equal(MatchState.Cancelled, match.State);
        Assert.Equal("No free server", match.CancellationReason);
        Assert.Equal(0, feature.Scheduler.Pending);
        Assert.Equal(new[] { "m1" }, feature.Allocator.Released);
        Assert.Equal("No free server", feature.Store.GetStatus("m1").CancellationReason);
    }

    [Fact]
    public void Cancel_is_idempotent_and_releases_once()
    {
        var feature = new MatchFeature();
        var match = feature.CreateMatch("m1", "p1", "p2");
        var reason = new CancellationReason("player left");

        feature.Commands.Create("Commands.CancelMatchCommand", match, reason, feature.Context).Execute();
        feature.Commands.Create("Commands.CancelMatchCommand", match, reason, feature.Context).Execute();

        Assert.Equal(MatchState.Cancelled, match.State);
        Assert.Equal("player left", match.CancellationReason);
        Assert.Equal(new[] { "m1" }, feature.Allocator.Released);
        Assert.Equal(0, feature.Scheduler.Pending);
    }

    [Fact]
    public void Create_with_too_few_players_throws()
    {
        var feature = new MatchFeature();
        var match = MatchFactory.Create("m1", "p1");

        Assert.Throws<InvalidOperationException>(
            () => feature.Commands.Create("Commands.CreateMatchCommand", match, feature.Context).Execute());
    }

    [Fact]
    public void Create_with_too_many_players_throws()
    {
        var feature = new MatchFeature();
        var match = MatchFactory.Create("m1", "p1", "p2", "p3", "p4", "p5", "p6", "p7", "p8", "p9");

        Assert.Throws<InvalidOperationException>(
            () => feature.Commands.Create("Commands.CreateMatchCommand", match, feature.Context).Execute());
    }

    [Fact]
    public void Create_when_match_is_not_created_throws()
    {
        var feature = new MatchFeature();
        var match = feature.CreateMatch("m1", "p1", "p2");

        Assert.Throws<InvalidOperationException>(
            () => feature.Commands.Create("Commands.CreateMatchCommand", match, feature.Context).Execute());
    }

    [Fact]
    public void Create_duplicate_match_id_throws()
    {
        var feature = new MatchFeature();
        feature.CreateMatch("m1", "p1", "p2");
        var duplicate = MatchFactory.Create("m1", "p1", "p2");

        Assert.Throws<InvalidOperationException>(
            () => feature.Commands.Create("Commands.CreateMatchCommand", duplicate, feature.Context).Execute());
    }
}
