using FasterNFaster.Api.Domain.Entities.Races;
using FasterNFaster.Api.Infrastructure.Shared.Persistence;
using FasterNFaster.Api.UseCases.Races.Ports;

namespace FasterNFaster.Api.Infrastructure.Races.Repositories;

public class RaceRepository(AppDbContext context) : IRaceRepository
{
    public void Add(CompletedRace race)
    {
        context.Add(race);
    }
}
