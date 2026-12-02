using FasterNFaster.Api.UseCases.Races.Ports;

namespace FasterNFaster.Api.UseCases.Races.RefreshPassage;

public class PassageRefresher(IRaceStore races, IPassageProvider passageProvider)
{
    public async Task RefreshForNextRace(Guid lobbyId, Guid raceId)
    {
        var wordCount = await races.TryRead<int?>(lobbyId, r => r.Id == raceId ? r.WordCount : null);
        if (wordCount is null) return;

        var passage = await passageProvider.GetPassageAsync(wordCount.Value);
        await races.TryMutate(lobbyId, race =>
        {
            if (race.Id == raceId && race.Participants.Count == 0)
                race.TryChangePassage(passage);
        });
    }

    public async Task<string> FetchNext(Guid lobbyId)
    {
        var wordCount = await races.Read(lobbyId, race => race.WordCount);

        return await passageProvider.GetPassageAsync(wordCount);
    }

    public async Task<bool> TryApply(Guid lobbyId, string passage)
    {
        var changed = false;
        await races.TryMutate(lobbyId, race => changed = race.TryChangePassage(passage));

        return changed;
    }
}
