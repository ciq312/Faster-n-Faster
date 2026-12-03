using System.Threading.Channels;
using FasterNFaster.Api.Domain.Entities.Races.Events;
using FasterNFaster.Api.UseCases.Races.Ports;

namespace FasterNFaster.Api.Infrastructure.Races;

public class RaceResultQueue : IRaceResultQueue
{
    private readonly Channel<RaceFinishedEvent> channel =
        Channel.CreateUnbounded<RaceFinishedEvent>(new UnboundedChannelOptions
        {
            SingleReader = true
        });

    public IAsyncEnumerable<RaceFinishedEvent> DequeueAllAsync(CancellationToken cancellationToken) => channel.Reader.ReadAllAsync(cancellationToken);

    public void Enqueue(RaceFinishedEvent @event) => channel.Writer.TryWrite(@event);

}
