using FasterNFaster.Api.Domain.Entities.Races;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FasterNFaster.Api.Infrastructure.Races;

public sealed class CompletedRaceConfiguration : IEntityTypeConfiguration<CompletedRace>
{
    public void Configure(EntityTypeBuilder<CompletedRace> builder)
    {
        builder.ToTable("Races");
        builder.HasKey(race => race.Id);

        builder.HasMany(race => race.ParticipantResults)
            .WithOne()
            .HasForeignKey(result => result.RaceId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
