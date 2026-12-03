using FasterNFaster.Api.Domain.Entities.Races;
using FasterNFaster.Api.Domain.Entities.Races.Events;
using FasterNFaster.Api.UseCases.Lobbies.Ports;
using FasterNFaster.Api.UseCases.Races.Ports;
using FasterNFaster.Api.UseCases.Races.RefreshPassage;
using FasterNFaster.Api.UseCases.Realtime.LobbyStateBroadcast;
using FasterNFaster.Api.UseCases.Shared;
using MediatR;

namespace FasterNFaster.Api.UseCases.Races.RaceEndOrchestration;

public class RaceFinishedOrchestrationHandler(
    ILobbyStore lobbies,
    PassageRefresher passageRefresher,
    IRaceTickRegistry registry,
    ILobbyStateScope lobbyStateScope,
    IRaceStore races,
    ILogger<RaceFinishedOrchestrationHandler> logger) : INotificationHandler<DomainEventNotification<RaceFinishedEvent>>
{
    public Task Handle(DomainEventNotification<RaceFinishedEvent> notification, CancellationToken cancellationToken) =>
        lobbyStateScope.Run(async () =>
        {
            var e = notification.Event;

            var nextRaceId = await races.TryReplaceFinished(e.LobbyId, e.RaceId);
            if (nextRaceId is null) return;

            logger.LogInformation("Race {RaceId} finished in lobby {LobbyId} {TelemetryOperation}", e.RaceId, e.LobbyId, TelemetryOperations.RaceFinished);

            registry.DeregisterLobby(e.LobbyId);
            if (!await lobbies.TryMutate(e.LobbyId, l => l.EndSession())) return;

            await passageRefresher.RefreshForNextRace(e.LobbyId, nextRaceId.Value);
        });
}
