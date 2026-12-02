namespace FasterNFaster.Api.Domain.Entities.Races;

public sealed class CompletedRace
{
    public Guid Id { get; private set; }
    public Guid LobbyId { get; private set; }
    public List<RaceParticipantResult> ParticipantResults { get; private set; } = [];
    public DateTimeOffset StartTime { get; private set; }
    public DateTimeOffset EndTime { get; private set; }
}
