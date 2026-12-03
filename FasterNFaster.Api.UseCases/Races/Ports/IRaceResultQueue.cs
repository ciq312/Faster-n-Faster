using FasterNFaster.Api.Domain.Entities.Races.Events;

namespace FasterNFaster.Api.UseCases.Races.Ports;

public interface IRaceResultQueue
{
    void Enqueue(RaceFinishedEvent @event);

    IAsyncEnumerable<RaceFinishedEvent> DequeueAllAsync(CancellationToken cancellationToken);
}
