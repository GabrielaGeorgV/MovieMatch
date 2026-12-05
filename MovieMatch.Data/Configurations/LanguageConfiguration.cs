using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MovieMatch.Domain.Entities;

namespace MovieMatch.Data.Configurations;

public class LanguageConfiguration : IEntityTypeConfiguration<Language>
{
    public void Configure(EntityTypeBuilder<Language> builder)
    {
        builder.ToTable("Languages", t =>
            t.HasCheckConstraint("CK_Languages_Name", "LEN(LTRIM(RTRIM([Name]))) BETWEEN 1 AND 50"));

        builder.Property(l => l.Name)
            .IsRequired()
            .HasMaxLength(50);
    }
}
