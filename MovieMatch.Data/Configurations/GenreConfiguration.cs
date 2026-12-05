using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MovieMatch.Domain.Entities;

namespace MovieMatch.Data.Configurations;

public class GenreConfiguration : IEntityTypeConfiguration<Genre>
{
    public void Configure(EntityTypeBuilder<Genre> builder)
    {
        builder.ToTable("Genres", t =>
            t.HasCheckConstraint("CK_Genres_Name", "LEN(LTRIM(RTRIM([Name]))) BETWEEN 1 AND 50"));

        builder.Property(g => g.Name)
            .IsRequired()
            .HasMaxLength(50)
            .UseCollation("Cyrillic_General_100_CI_AS");

        builder.HasIndex(g => g.Name).IsUnique();
    }
}
