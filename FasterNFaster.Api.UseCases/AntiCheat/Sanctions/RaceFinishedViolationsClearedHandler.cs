using FasterNFaster.Api.Domain.Entities.Races.Events;
using FasterNFaster.Api.UseCases.AntiCheat.Ports;
using FasterNFaster.Api.UseCases.Shared;
using MediatR;

namespace FasterNFaster.Api.UseCases.AntiCheat.Sanctions;

public class RaceFinishedViolationsClearedHandler(IStrikeRegistry strikes)
    : INotificationHandler<DomainEventNotification<RaceFinishedEvent>>
{
    public Task Handle(DomainEventNotification<RaceFinishedEvent> notification, CancellationToken cancellationToken)
    {
        strikes.ClearRace(notification.Event.LobbyId);
        return Task.CompletedTask;
    }
}
