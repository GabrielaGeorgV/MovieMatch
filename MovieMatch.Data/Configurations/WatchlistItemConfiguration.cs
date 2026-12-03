using System;
using System.Collections.Generic;
using System.Text;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MovieMatch.Data.Identity;
using MovieMatch.Domain.Entities;

namespace MovieMatch.Data.Configurations;

public class WatchlistItemConfiguration : IEntityTypeConfiguration<WatchlistItem>
{
    public void Configure(EntityTypeBuilder<WatchlistItem> builder)
    {
        builder.ToTable("WatchlistItems", t =>
        {
            t.HasCheckConstraint("CK_WatchlistItems_ListType", "[ListType] IN (0, 1)");
            t.HasCheckConstraint("CK_WatchlistItems_WatchedAt", "[ListType] = 1 OR [WatchedAt] IS NULL");
        });

        builder.Property(w => w.UserId)
            .IsRequired()
            .HasMaxLength(450);

        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(w => w.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(w => w.Movie)
            .WithMany()
            .HasForeignKey(w => w.MovieId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(w => new { w.UserId, w.MovieId }).IsUnique();
    }
}