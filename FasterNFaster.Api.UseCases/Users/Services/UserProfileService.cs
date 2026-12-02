using FasterNFaster.Api.Domain.Entities;
using FasterNFaster.Api.Domain.Entities.Races;
using FasterNFaster.Api.Domain.Exceptions;
using FasterNFaster.Api.UseCases.Users.Ports;

namespace FasterNFaster.Api.UseCases.Users.Services;

public class UserProfileService(
    IUserRepository userRepo,
    IStatisticsRepository statsRepo,
    ILogger<UserProfileService> logger) : IUserProfileService
{
    public async Task<PlayerStatistics?> GetProfileAsync(Guid userId)
    {
        if (!await userRepo.IsUserRegistered(userId))
            throw new UserNotFoundException(userId);

        return await statsRepo.GetByUserIdAsync(userId);
    }

    public async Task ProcessRaceResultsAsync(IEnumerable<RaceParticipantResult> results)
    {
        foreach (var result in results)
        {
            if (!await userRepo.IsUserRegistered(result.PlayerId)) continue;

            var stats = await statsRepo.FindAsync(result.PlayerId) ?? AddStatisticsFor(result);

            logger.LogDebug("Registering race result for {PlayerId}", result.PlayerId);
            stats.RegisterRace(result);
        }

        await statsRepo.SaveAsync();
    }

    private PlayerStatistics AddStatisticsFor(RaceParticipantResult result)
    {
        logger.LogDebug("Creating player statistics for {PlayerId}", result.PlayerId);
        var stats = new PlayerStatistics(result.PlayerId);
        statsRepo.Add(stats);
        return stats;
    }
}
