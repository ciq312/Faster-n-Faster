using FasterNFaster.Api.Domain.Entities.Races;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FasterNFaster.Api.Infrastructure.Races;

public sealed class RaceParticipantResultConfiguration : IEntityTypeConfiguration<RaceParticipantResult>
{
    public void Configure(EntityTypeBuilder<RaceParticipantResult> builder)
    {
        builder.ToTable("RaceParticipants");
        builder.HasKey(result => result.Id);

        builder.Property(result => result.Nick)
            .HasMaxLength(32)
            .IsRequired();

        builder.HasIndex(result => new { result.RaceId, result.PlayerId })
            .IsUnique();

        builder.HasIndex(result => result.PlayerId);
    }
}
