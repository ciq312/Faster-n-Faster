using FasterNFaster.Api.Domain.Entities.Races.Events;
using FasterNFaster.Api.UseCases.Races.Ports;
using FasterNFaster.Api.UseCases.Races.RaceEndOrchestration;
using FasterNFaster.Api.UseCases.Races.RefreshPassage;
using FasterNFaster.Api.UseCases.Realtime.Ports;
using FasterNFaster.Api.UseCases.Shared;
using FasterNFaster.UnitTests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;
using Shouldly;

namespace FasterNFaster.UnitTests.Races;

public class RaceFinishedOrchestrationHandlerTests
{
    [Fact]
    public async Task Handle_EndsSessionAndKeepsLobby()
    {
        var (handler, context, _) = await Build();

        await handler.Handle(Notification(context), CancellationToken.None);

        (await context.ReadLobby(l => l.IsSessionActive)).ShouldBeFalse();
        context.LobbyExists.ShouldBeTrue();
    }

    [Fact]
    public async Task Handle_DeregistersLobbyFromRaceTick()
    {
        var (handler, context, _) = await Build();

        await handler.Handle(Notification(context), CancellationToken.None);

        context.Registry.GetRacingLobbies().ShouldBeEmpty();
    }

    [Fact]
    public async Task Handle_BroadcastsLobbyStateOnce_WhenNoOuterScope()
    {
        var (handler, context, broadcaster) = await Build();

        await handler.Handle(Notification(context), CancellationToken.None);

        var sent = broadcaster.Broadcasts.ShouldHaveSingleItem();
        sent.EventName.ShouldBe(nameof(IGameClient.LobbyState));
    }

    [Fact]
    public async Task Handle_DefersToOuterScope_WhenAlreadyOpen()
    {
        var (handler, context, broadcaster) = await Build();
        var scope = LobbyFactory.StateScope(context, broadcaster);

        await scope.Run(async () =>
        {
            await handler.Handle(Notification(context), CancellationToken.None);

            broadcaster.Broadcasts.ShouldBeEmpty();
        });

        broadcaster.Broadcasts.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task NextRaceAlreadyEnrolled_PassageKeptAndNoThrow()
    {
        var (finished, context, hostId) = await FinishedRace();
        var passageBefore = await context.ReadRace(r => r.Passage);
        var provider = new GatedPassageProvider();
        var handling = Record.ExceptionAsync(() => HandlerWith(context, provider)
            .Handle(new DomainEventNotification<RaceFinishedEvent>(finished), CancellationToken.None));
        await provider.WaitForRequest();

        await LobbyFactory.StartRace(context, hostId);
        provider.Complete("fresh words");
        var exception = await handling;

        exception.ShouldBeNull();
        (await context.ReadRace(r => r.Passage)).ShouldBe(passageBefore);
    }

    [Fact]
    public async Task FinishedRace_PassageReplacedForNextRace()
    {
        var (finished, context, _) = await FinishedRace();
        var handler = HandlerWith(context, new FakePassageProvider("fresh words"));

        await handler.Handle(new DomainEventNotification<RaceFinishedEvent>(finished), CancellationToken.None);

        (await context.ReadRace(r => r.Passage)).ShouldBe("fresh words");
    }

    [Fact]
    public async Task StartRaceDuringPostRaceRefresh_KeepsNextRaceRegistered()
    {
        var (finished, context, hostId) = await FinishedRace();
        var provider = new GatedPassageProvider();
        var handling = HandlerWith(context, provider)
            .Handle(new DomainEventNotification<RaceFinishedEvent>(finished), CancellationToken.None);
        await provider.WaitForRequest();

        await LobbyFactory.StartRace(context, hostId);
        provider.Complete("fresh words");
        await handling;

        context.Registry.GetRacingLobbies().ShouldContain(e => e.LobbyId == context.LobbyId);
    }

    [Fact]
    public async Task LobbyRemovedDuringPostRaceFetch_DoesNotThrow()
    {
        var (finished, context, _) = await FinishedRace();
        var provider = new GatedPassageProvider();
        var handling = Record.ExceptionAsync(() => HandlerWith(context, provider)
            .Handle(new DomainEventNotification<RaceFinishedEvent>(finished), CancellationToken.None));
        await provider.WaitForRequest();

        await context.Lobbies.Mutate(context.LobbyId, l =>
        {
            foreach (var id in l.GetPlayerIds().ToList()) l.Disconnect(id);
        });
        await LobbyFactory.Remover(context).TryRemove(context.LobbyId);
        provider.Complete("fresh words");

        (await handling).ShouldBeNull();
    }

    [Fact]
    public async Task CurrentRoundIsStillRacing_RejectsReplacement()
    {
        var (host, _, context) = await LobbyFactory.TwoUsersSetup();
        await LobbyFactory.StartRace(context, host.Id);
        await context.Races.Mutate(context.LobbyId, race => race.Start());
        var raceId = await context.ReadRace(race => race.Id);

        var successorId = await context.Races.TryReplaceFinished(context.LobbyId, raceId);

        successorId.ShouldBeNull();
        (await context.ReadRace(race => race.Id)).ShouldBe(raceId);
    }

    [Fact]
    public async Task ReplayedFinishWhileNextFinishIsPending_PreservesNextRound()
    {
        var (finished, context, hostId) = await FinishedRace();
        var handler = HandlerWith(context, new FakePassageProvider("next passage"));
        var notification = new DomainEventNotification<RaceFinishedEvent>(finished);
        await handler.Handle(notification, CancellationToken.None);
        await LobbyFactory.StartRace(context, hostId);
        await FinishEnrolledRound(context);
        var successorId = await context.ReadRace(r => r.Id);

        await handler.Handle(notification, CancellationToken.None);

        successorId.ShouldNotBe(finished.RaceId);
        (await context.ReadRace(r => r.Id)).ShouldBe(successorId);
        (await context.ReadRace(r => r.Participants.Count)).ShouldBe(2);
        (await context.ReadLobby(l => l.IsSessionActive)).ShouldBeTrue();
        context.Registry.GetRacingLobbies().ShouldHaveSingleItem().LobbyId.ShouldBe(context.LobbyId);
    }

    [Fact]
    public async Task PreviousRefreshCompletesAfterSuccessorFinishes_PreservesLatestPassage()
    {
        var (first, context, hostId) = await FinishedRace();
        var provider = new GatedPassageProvider();
        var oldRefresh = HandlerWith(context, provider)
            .Handle(new DomainEventNotification<RaceFinishedEvent>(first), CancellationToken.None);
        await provider.WaitForRequest();
        await LobbyFactory.StartRace(context, hostId);
        var second = await FinishEnrolledRound(context);

        await HandlerWith(context, new FakePassageProvider("latest passage"))
            .Handle(new DomainEventNotification<RaceFinishedEvent>(second), CancellationToken.None);
        provider.Complete("outdated passage");
        await oldRefresh;

        (await context.ReadRace(r => r.Passage)).ShouldBe("latest passage");
    }

    private static async Task<(RaceFinishedEvent Finished, LobbyTestContext Context, Guid HostId)> FinishedRace()
    {
        var (host, _, context) = await LobbyFactory.TwoUsersSetup();
        await LobbyFactory.StartRace(context, host.Id);
        return (await FinishEnrolledRound(context), context, host.Id);
    }

    private static async Task<RaceFinishedEvent> FinishEnrolledRound(LobbyTestContext context)
    {
        await context.Races.Mutate(context.LobbyId, race =>
        {
            race.Start();
            foreach (var playerId in race.Participants.Keys.ToArray())
                race.WithdrawParticipant(playerId);
        });
        return context.Dispatcher.Dispatched.OfType<RaceFinishedEvent>().Last();
    }

    private static RaceFinishedOrchestrationHandler HandlerWith(LobbyTestContext context, IPassageProvider provider) =>
        new(
            context.Lobbies,
            new PassageRefresher(context.Races, provider),
            context.Registry,
            LobbyFactory.StateScope(context, new FakeBroadcaster()),
            context.Races,
            NullLogger<RaceFinishedOrchestrationHandler>.Instance);

    private static DomainEventNotification<RaceFinishedEvent> Notification(LobbyTestContext context) =>
        new(context.Dispatcher.Dispatched.OfType<RaceFinishedEvent>().ShouldHaveSingleItem());

    private static async Task<(RaceFinishedOrchestrationHandler Handler, LobbyTestContext Context, FakeBroadcaster Broadcaster)> Build()
    {
        var (_, context, _) = await FinishedRace();
        var broadcaster = new FakeBroadcaster();
        var scope = LobbyFactory.StateScope(context, broadcaster);
        var handler = new RaceFinishedOrchestrationHandler(
            context.Lobbies, context.PassageRefresher, context.Registry, scope, context.Races, NullLogger<RaceFinishedOrchestrationHandler>.Instance);

        return (handler, context, broadcaster);
    }
}
