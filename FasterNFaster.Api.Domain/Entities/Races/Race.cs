using FasterNFaster.Api.Domain.Entities.Keys;
using FasterNFaster.Api.Domain.Entities.Lobbies.Events;
using FasterNFaster.Api.Domain.Entities.Races.Events;
using FasterNFaster.Api.Domain.Exceptions.Races;

namespace FasterNFaster.Api.Domain.Entities.Races;

public record struct ParticipantSnapshot(Guid PlayerId, int Index, double Wpm);

public sealed class Race : AggregateRoot<Guid>
{
    public Guid LobbyId { get; }
    public DateTimeOffset StartTime { get; private set; }
    public DateTimeOffset EndTime { get; private set; }
    public bool IsStarted { get; private set; }
    public bool IsFinished { get; private set; } = false;
    public int WordCount { get; }
    public string Passage { get; private set; }

    private readonly Dictionary<Guid, RaceParticipant> participants = new();
    public IReadOnlyDictionary<Guid, RaceParticipant> Participants => participants;

    private readonly TimeProvider timeProvider;
    private int nextFinishPosition = 1;

    public Race(Guid lobbyId, int wordCount, string passage, TimeProvider timeProvider)
    {
        if (wordCount <= 0)
            throw new ArgumentException("Word count must be greater than 0.");
        ArgumentException.ThrowIfNullOrEmpty(passage);

        Id = Guid.NewGuid();
        LobbyId = lobbyId;
        WordCount = wordCount;
        Passage = passage;
        this.timeProvider = timeProvider;
    }

    public Race(Race race, TimeProvider timeProvider)
        : this(race.LobbyId, race.WordCount, race.Passage, timeProvider)
    {
    }

    public void AddParticipant(RaceParticipant participant)
    {
        if (IsFinished) throw new InvalidOperationException("Cannot add participants to a finished race.");
        if (IsStarted) throw new InvalidOperationException("Cannot add participants to a started race.");
        participants[participant.Id] = participant;
    }

    public void AddParticipants(IEnumerable<RaceParticipant> newParticipants)
    {
        foreach (var participant in newParticipants)
            AddParticipant(participant);
    }

    public void Start()
    {
        if (IsFinished) throw new InvalidOperationException("Race is already finished");
        if (IsStarted) throw new InvalidOperationException("Race already started.");

        StartTime = timeProvider.GetUtcNow();
        IsStarted = true;
        foreach (var participant in participants.Values)
        {
            participant.Start(raceId: Id);
        }
    }

    public List<ParticipantSnapshot> GetSnapshot() =>
        [.. Participants.Values
            .Where(p => !p.IsFinished)
            .Select(p => new ParticipantSnapshot(p.Id, p.LastValidIndex, p.GetWPM()))];

    public void ProcessUpdate(Guid playerId, Keystroke[] keystrokes)
    {
        if (!IsStarted) return;

        var racer = Participants.GetValueOrDefault(playerId) ?? throw new PlayerNotInRaceException(playerId);
        if (racer.IsFinished) return;

        var outcome = racer.UpdateProgress(keystrokes, Passage);
        HandleOutcome(racer, outcome);
    }

    public IEnumerable<RaceParticipantResult> GetRaceResults() =>
        participants.Values
            .Where(p => p.Result != null)
            .Select(p => p.Result!);

    public void WithdrawParticipant(Guid playerId)
    {
        var participant = participants.GetValueOrDefault(playerId);
        if (participant is null || participant.IsFinished) return;
        participant.MarkWithdrawn();
        if (IsRaceFinished())
            FinishRace();
    }

    public bool TryChangePassage(string passage)
    {
        if (IsStarted || IsFinished) return false;

        Passage = passage;
        return true;
    }

    public void RetryPendingClaims()
    {
        if (!IsStarted) return;

        foreach (var racer in Participants.Values.ToList())
        {
            HandleOutcome(racer, racer.RetryPendingClaim(Passage));
        }
    }

    public bool IsRaceFinished() => participants.Values.All(p => p.IsFinished);

    private void HandleOutcome(RaceParticipant racer, ProgressOutcome outcome)
    {
        if (outcome.Status == ProgressStatus.Rejected)
        {
            RaiseDomainEvent(new RaceViolationEvent(LobbyId, racer.Id, racer.Nick, outcome.Rule!));
            return;
        }

        if (DidRacerFinish(racer) && !racer.IsFinished)
        {
            racer.MarkFinished(nextFinishPosition++);
            RaiseDomainEvent(new PlayerFinishedEvent(LobbyId, racer.Nick, racer.Id, racer.FinishPosition, racer.Result!.Wpm, racer.Result.Accuracy));
            if (IsRaceFinished())
                FinishRace();
        }
    }

    private void FinishRace()
    {
        EndTime = timeProvider.GetUtcNow();
        IsFinished = true;
        RaiseDomainEvent(new RaceFinishedEvent(Id, LobbyId, GetRaceResults().ToList(), StartTime, EndTime));

    }

    private bool DidRacerFinish(RaceParticipant racer) => racer.LastValidIndex >= Passage.Length - 1;
}
