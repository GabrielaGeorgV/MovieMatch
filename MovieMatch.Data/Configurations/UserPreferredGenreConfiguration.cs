using System;
using System.Collections.Generic;
using System.Text;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MovieMatch.Data.Identity;
using MovieMatch.Domain.Entities;

namespace MovieMatch.Data.Configurations;

public class UserPreferredGenreConfiguration : IEntityTypeConfiguration<UserPreferredGenre>
{
    public void Configure(EntityTypeBuilder<UserPreferredGenre> builder)
    {
        builder.Property(p => p.UserId)
            .IsRequired()
            .HasMaxLength(450);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(p => p.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.Genre)
            .WithMany()
            .HasForeignKey(p => p.GenreId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(p => new { p.UserId, p.GenreId }).IsUnique();
    }
}
