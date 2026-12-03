using FasterNFaster.Api.Domain.Entities.Races;
using FasterNFaster.Api.Domain.Entities.Races.Events;
using FasterNFaster.Api.Infrastructure.Races;

namespace FasterNFaster.UnitTests.Races;

public class RaceResultQueueTests
{
    private static RaceParticipantResult Result(int finishPosition) =>
        new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "nick", 80f, 95f, 1, 10, finishPosition, DateTimeOffset.UnixEpoch);

    [Fact]
    public async Task Enqueue_ThenDequeue_YieldsSameBatch()
    {
        var queue = new RaceResultQueue();
        var e = new RaceFinishedEvent(Guid.NewGuid(), Guid.NewGuid(), new List<RaceParticipantResult> { Result(1) }, DateTimeOffset.Now, DateTimeOffset.Now);

        queue.Enqueue(e);

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await foreach (var batch in queue.DequeueAllAsync(cts.Token))
        {
            Assert.Same(e, batch);
            return;
        }

        Assert.Fail("Queue yielded no batch");
    }

    [Fact]
    public async Task Dequeue_PreservesEnqueueOrder()
    {
        var queue = new RaceResultQueue();
        var e = new RaceFinishedEvent(Guid.NewGuid(), Guid.NewGuid(), new List<RaceParticipantResult> { Result(1) }, DateTimeOffset.Now, DateTimeOffset.Now);
        var e2 = new RaceFinishedEvent(Guid.NewGuid(), Guid.NewGuid(), new List<RaceParticipantResult> { Result(1) }, DateTimeOffset.Now, DateTimeOffset.Now);

        queue.Enqueue(e);
        queue.Enqueue(e2);

        var received = new List<RaceFinishedEvent>();
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await foreach (var batch in queue.DequeueAllAsync(cts.Token))
        {
            received.Add(batch);
            if (received.Count == 2) break;
        }

        Assert.Same(e, received[0]);
        Assert.Same(e2, received[1]);
    }
}
