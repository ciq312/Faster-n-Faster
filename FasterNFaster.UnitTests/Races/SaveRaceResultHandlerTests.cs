using FasterNFaster.Api.Domain.Entities.Races;
using FasterNFaster.Api.Domain.Entities.Races.Events;
using FasterNFaster.Api.UseCases.Races.Ports;
using FasterNFaster.Api.UseCases.Races.SaveRaceResults;
using FasterNFaster.Api.UseCases.Shared;
using Moq;

namespace FasterNFaster.UnitTests.Races;

public class SaveRaceResultHandlerTests
{
    [Fact]
    public async Task Handle_EnqueuesEventResults()
    {
        var queue = new Mock<IRaceResultQueue>();
        var handler = new SaveRaceResultHandler(queue.Object);
        var results = new List<RaceParticipantResult>
        {
            new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "nick", 80f, 95f, 1, 10, 1, DateTimeOffset.UnixEpoch)
        };

        var e = new RaceFinishedEvent(Guid.NewGuid(), Guid.NewGuid(), results, DateTimeOffset.Now, DateTimeOffset.Now);

        queue.Setup(q => q.Enqueue(e));

        await handler.Handle(new DomainEventNotification<RaceFinishedEvent>(e), CancellationToken.None);

        queue.Verify(q => q.Enqueue(e), Times.Once);
    }

    [Fact]
    public async Task Handle_SavesRaceInRepo()
    {
        var queue = new Mock<IRaceResultQueue>();
        var handler = new SaveRaceResultHandler(queue.Object);
        var results = new List<RaceParticipantResult>
        {
            new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "nick", 80f, 95f, 1, 10, 1, DateTimeOffset.UnixEpoch)
        };

        var e = new RaceFinishedEvent(Guid.NewGuid(), Guid.NewGuid(), results, DateTimeOffset.Now, DateTimeOffset.Now);

        await handler.Handle(new DomainEventNotification<RaceFinishedEvent>(e), CancellationToken.None);

        queue.Verify(q => q.Enqueue(e), Times.Once);
    }
}
