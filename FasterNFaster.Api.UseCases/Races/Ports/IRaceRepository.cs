using FasterNFaster.Api.Domain.Entities.Races;

namespace FasterNFaster.Api.UseCases.Races.Ports;

public interface IRaceRepository
{
    void Add(CompletedRace race);
}
