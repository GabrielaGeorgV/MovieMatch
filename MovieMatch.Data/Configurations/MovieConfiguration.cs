using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MovieMatch.Domain.Entities;

namespace MovieMatch.Data.Configurations;

public class MovieConfiguration : IEntityTypeConfiguration<Movie>
{
    public void Configure(EntityTypeBuilder<Movie> builder)
    {
        builder.ToTable("Movies", t =>
        {
            t.HasCheckConstraint("CK_Movies_Title", "LEN(LTRIM(RTRIM([Title]))) BETWEEN 1 AND 200");
            t.HasCheckConstraint("CK_Movies_ReleaseYear", "[ReleaseYear] >= 1888");
            t.HasCheckConstraint("CK_Movies_DurationMinutes", "[DurationMinutes] BETWEEN 1 AND 600");
        });

        builder.Property(m => m.Title)
            .IsRequired()
            .HasMaxLength(200)
            .UseCollation("Cyrillic_General_100_CI_AS");

        builder.Property(m => m.PosterUrl).HasMaxLength(2048);

        builder.Property(m => m.ImdbId).HasMaxLength(30);

        builder.HasIndex(m => m.ImdbId)
            .IsUnique()
            .HasFilter("[ImdbId] IS NOT NULL");

        builder.HasIndex(m => m.TmdbId)
            .IsUnique()
            .HasFilter("[TmdbId] IS NOT NULL");

        builder.HasIndex(m => m.ReleaseYear);
        builder.HasIndex(m => m.DurationMinutes);
    }
}
