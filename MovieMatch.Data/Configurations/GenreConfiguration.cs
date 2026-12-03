using System;
using System.Collections.Generic;
using System.Text;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MovieMatch.Domain.Entities;

namespace MovieMatch.Data.Configurations;

public class GenreConfiguration : IEntityTypeConfiguration<Genre>
{
    public void Configure(EntityTypeBuilder<Genre> builder)
    {
        builder.Property(g => g.Name)
            .IsRequired()
            .HasMaxLength(50)
            .UseCollation("Cyrillic_General_100_CI_AS");

        builder.HasIndex(g => g.Name).IsUnique();
    }
}
