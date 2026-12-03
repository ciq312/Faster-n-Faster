namespace FasterNFaster.Api.Domain.Entities.Races;

public class RaceParticipantResult
{
    public Guid Id { get; private set; }
    public Guid RaceId { get; private set; }
    public Guid PlayerId { get; private set; }
    public string Nick { get; private set; }
    public float Wpm { get; private set; }

    /// <summary>Percentage from 0 to 100.</summary>
    public float Accuracy { get; private set; }
    public int MistakeCount { get; private set; }
    public int WordsTyped { get; private set; }
    public int? FinishPosition { get; private set; }
    public DateTimeOffset FinishedAt { get; private set; }

    public RaceParticipantResult(
        Guid id,
        Guid raceId,
        Guid playerId,
        string nick,
        float wpm,
        float accuracy,
        int mistakeCount,
        int wordsTyped,
        int? finishPosition,
        DateTimeOffset finishedAt
    )
    {
        if (accuracy is < 0 or > 100)
        {
            throw new ArgumentOutOfRangeException(
                nameof(accuracy),
                "Accuracy must be between 0 and 100."
            );
        }

        if (mistakeCount < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(mistakeCount),
                "Mistake count cannot be negative."
            );
        }

        if (finishPosition < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(finishPosition),
                "Finish position must be at least 1."
            );
        }

        Id = id;
        RaceId = raceId;
        PlayerId = playerId;
        Nick = nick;
        Wpm = wpm;
        Accuracy = accuracy;
        WordsTyped = wordsTyped;
        MistakeCount = mistakeCount;
        FinishPosition = finishPosition;
        FinishedAt = finishedAt;
    }
}
