using System.Diagnostics.Metrics;
using FasterNFaster.Api.Domain.Entities.Races;
using FasterNFaster.Api.Domain.Entities.Races.Events;
using FasterNFaster.Api.Infrastructure.Races;
using FasterNFaster.Api.UseCases.Races.Ports;
using FasterNFaster.Api.UseCases.Shared;
using FasterNFaster.Api.UseCases.Users.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Shouldly;

namespace FasterNFaster.UnitTests.Races;

public class RaceResultProcessorTests
{
    [Theory]
    [InlineData(true, "persisted")]
    [InlineData(false, "failed")]
    public async Task QueuedResults_RecordOnePersistenceBatchOutcome(bool persisted, string expectedOutcome)
    {
        var measurement = new TaskCompletionSource<(long Count, string? Outcome)>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, current) =>
        {
            if (instrument.Meter.Name == RacePerformanceMetrics.MeterName && instrument.Name == "race.result.batches")
                current.EnableMeasurementEvents(instrument);
        };
        listener.SetMeasurementEventCallback<long>((_, count, tags, _) =>
        {
            if (count != 0)
                measurement.TrySetResult((count, (string?)tags[0].Value));
        });
        listener.Start();
        var e = new RaceFinishedEvent(Guid.NewGuid(), Guid.NewGuid(), [], DateTimeOffset.Now, DateTimeOffset.Now);

        var profileService = new Mock<IUserProfileService>();
        profileService.Setup(service => service.ProcessRaceResultsAsync(e.Results))
            .Returns(persisted ? Task.CompletedTask : Task.FromException(new InvalidOperationException()));

        var raceRepo = new Mock<IRaceRepository>();
        raceRepo.Setup(r => r.Add(It.Is<CompletedRace>(r => r.Id == e.RaceId && r.LobbyId == e.LobbyId && r.ParticipantResults == e.Results && r.StartTime == e.StartedAt && r.EndTime == e.EndedAt)));

        var uow = new Mock<IUnitOfWork>();

        uow.Setup(u => u.SaveChangesAsync());

        var services = new ServiceCollection();

        services.AddScoped(_ => profileService.Object);
        services.AddScoped(_ => raceRepo.Object);
        services.AddScoped(_ => uow.Object);

        using var provider = services.BuildServiceProvider();

        var queue = new RaceResultQueue();
        using var processor = new RaceResultProcessor(
            queue,
            provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<RaceResultProcessor>.Instance);

        queue.Enqueue(e);

        await processor.StartAsync(CancellationToken.None);
        var recorded = await measurement.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await processor.StopAsync(CancellationToken.None);

        profileService.Verify(service => service.ProcessRaceResultsAsync(e.Results), Times.Once());
        recorded.Count.ShouldBe(1);
        recorded.Outcome.ShouldBe(expectedOutcome);
    }

    [Theory]
    [MemberData(nameof(DataSource))]
    public async Task Execute_ShouldSaveRaceInRepo(params RaceParticipantResult[] results)
    {
        var e = new RaceFinishedEvent(Guid.NewGuid(), Guid.NewGuid(), [.. results], DateTimeOffset.Now, DateTimeOffset.Now);

        var profileService = new Mock<IUserProfileService>();

        var saveCalled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var raceRepo = new Mock<IRaceRepository>();

        raceRepo.Setup(r => r.Add(It.Is<CompletedRace>(r => r.Id == e.RaceId && r.LobbyId == e.LobbyId && r.ParticipantResults.SequenceEqual(e.Results) && r.StartTime == e.StartedAt && r.EndTime == e.EndedAt)));

        var uow = new Mock<IUnitOfWork>();

        uow.Setup(u => u.SaveChangesAsync())
            .Callback(() => saveCalled.TrySetResult())
            .Returns(Task.CompletedTask);

        var services = new ServiceCollection();

        services.AddScoped(_ => profileService.Object);
        services.AddScoped(_ => raceRepo.Object);
        services.AddScoped(_ => uow.Object);

        using var provider = services.BuildServiceProvider();

        var queue = new RaceResultQueue();
        using var processor = new RaceResultProcessor(
            queue,
            provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<RaceResultProcessor>.Instance);

        queue.Enqueue(e);

        await processor.StartAsync(CancellationToken.None);
        await saveCalled.Task.WaitAsync(TimeSpan.FromSeconds(5));
        await processor.StopAsync(CancellationToken.None);

        raceRepo.Verify(r => r.Add(It.Is<CompletedRace>(r => r.Id == e.RaceId && r.LobbyId == e.LobbyId && r.ParticipantResults.SequenceEqual(e.Results) && r.StartTime == e.StartedAt && r.EndTime == e.EndedAt)), Times.Once);
        uow.Verify(u => u.SaveChangesAsync(), Times.Once);
    }
    public static IEnumerable<object[]> DataSource =>
[
        [],
        [new RaceParticipantResult(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Test", 80, 20, 5, 50, 1, DateTimeOffset.Now)]
];
}
