namespace FasterNFaster.Api.Domain.Entities.Races;

public sealed class CompletedRace
{
    public Guid Id { get; private set; }
    public Guid LobbyId { get; private set; }
    public List<RaceParticipantResult> ParticipantResults { get; private set; } = [];
    public DateTimeOffset StartTime { get; private set; }
    public DateTimeOffset EndTime { get; private set; }

    public CompletedRace(Guid id, Guid lobbyId, List<RaceParticipantResult> participantResults, DateTimeOffset startTime, DateTimeOffset endTime)
    {
        Id = id;
        LobbyId = lobbyId;
        ParticipantResults = participantResults;
        StartTime = startTime;
        EndTime = endTime;
    }

    public CompletedRace(Guid id, Guid lobbyId, DateTimeOffset startTime, DateTimeOffset endTime)
    {
        Id = id;
        LobbyId = lobbyId;
        StartTime = startTime;
        EndTime = endTime;
    }
}
