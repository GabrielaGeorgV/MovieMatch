using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MovieMatch.Data.Entities;
using MovieMatch.Data.Identity;

namespace MovieMatch.Data;

public class MovieMatchDbContext : IdentityDbContext<ApplicationUser>
{
    public MovieMatchDbContext(DbContextOptions<MovieMatchDbContext> options)
        : base(options)
    {
    }

    public DbSet<Movie> Movies => Set<Movie>();
    public DbSet<Genre> Genres => Set<Genre>();
    public DbSet<Language> Languages => Set<Language>();
    public DbSet<MovieGenre> MovieGenres => Set<MovieGenre>();
    public DbSet<MovieLanguage> MovieLanguages => Set<MovieLanguage>();
    public DbSet<Rating> Ratings => Set<Rating>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<WatchlistItem> WatchlistItems => Set<WatchlistItem>();
    public DbSet<UserPreferredGenre> UserGenrePreferences => Set<UserPreferredGenre>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(entity =>
        {
            entity.Property(user => user.MustChangePassword)
                .HasDefaultValue(false);

            entity.HasIndex(user => user.NormalizedEmail)
                .HasDatabaseName("EmailIndex")
                .IsUnique()
                .HasFilter("[NormalizedEmail] IS NOT NULL");
        });

        builder.Entity<Movie>(entity =>
        {
            entity.ToTable("Movies", table =>
            {
                table.HasCheckConstraint(
                    "CK_Movies_Title", "LEN(LTRIM(RTRIM([Title]))) BETWEEN 1 AND 200");
                table.HasCheckConstraint(
                    "CK_Movies_ReleaseYear", "[ReleaseYear] >= 1888");
                table.HasCheckConstraint(
                    "CK_Movies_Duration", "[Duration] BETWEEN 1 AND 600");
            });

            entity.Property(movie => movie.Title)
                .IsRequired().HasMaxLength(200)
                .UseCollation("Latin1_General_100_CI_AS_SC");
            entity.Property(movie => movie.Description).HasColumnType("nvarchar(max)");
            entity.Property(movie => movie.PosterUrl).HasMaxLength(2048);
            entity.Property(movie => movie.IMDbId).HasMaxLength(30);

            entity.HasIndex(movie => movie.IMDbId)
                .IsUnique().HasFilter("[IMDbId] IS NOT NULL");
        });

        builder.Entity<Genre>(entity =>
        {
            entity.ToTable("Genres", table => table.HasCheckConstraint(
                "CK_Genres_Name", "LEN(LTRIM(RTRIM([Name]))) BETWEEN 1 AND 50"));

            entity.Property(genre => genre.Name)
                .IsRequired().HasMaxLength(50)
                .UseCollation("Latin1_General_100_CI_AS_SC");
            entity.HasIndex(genre => genre.Name).IsUnique();
        });

        builder.Entity<Language>(entity =>
        {
            entity.ToTable("Languages", table => table.HasCheckConstraint(
                "CK_Languages_Name", "LEN(LTRIM(RTRIM([Name]))) BETWEEN 1 AND 50"));

            entity.Property(language => language.Name).IsRequired().HasMaxLength(50);
        });

        builder.Entity<MovieGenre>(entity =>
        {
            entity.ToTable("MovieGenres");
            entity.HasKey(link => new { link.MovieId, link.GenreId });

            entity.HasOne(link => link.Movie)
                .WithMany(movie => movie.MovieGenres)
                .HasForeignKey(link => link.MovieId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(link => link.Genre)
                .WithMany(item => item.MovieGenres)
                .HasForeignKey(link => link.GenreId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<MovieLanguage>(entity =>
        {
            entity.ToTable("MovieLanguages");
            entity.HasKey(link => new { link.MovieId, link.LanguageId });

            entity.HasOne(link => link.Movie)
                .WithMany(movie => movie.MovieLanguages)
                .HasForeignKey(link => link.MovieId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(link => link.Language)
                .WithMany(item => item.MovieLanguages)
                .HasForeignKey(link => link.LanguageId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Rating>(entity =>
        {
            entity.ToTable("Ratings", table => table.HasCheckConstraint(
                "CK_Ratings_Value", "[Value] BETWEEN 1 AND 5"));

            entity.Property(rating => rating.UserId).IsRequired().HasMaxLength(450);
            entity.Property(rating => rating.CreatedAt).HasColumnType("datetime2");
            entity.Property(rating => rating.UpdatedAt).HasColumnType("datetime2");
            entity.HasIndex(rating => new { rating.UserId, rating.MovieId }).IsUnique();

            entity.HasOne(rating => rating.User).WithMany()
                .HasForeignKey(rating => rating.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(rating => rating.Movie).WithMany(movie => movie.Ratings)
                .HasForeignKey(rating => rating.MovieId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Review>(entity =>
        {
            entity.ToTable("Reviews", table => table.HasCheckConstraint(
                "CK_Reviews_Content", "LEN(LTRIM(RTRIM([Content]))) BETWEEN 1 AND 2000"));

            entity.Property(review => review.UserId).IsRequired().HasMaxLength(450);
            entity.Property(review => review.Content).IsRequired().HasMaxLength(2000);
            entity.Property(review => review.CreatedAt).HasColumnType("datetime2");
            entity.Property(review => review.UpdatedAt).HasColumnType("datetime2");
            entity.HasIndex(review => new { review.UserId, review.MovieId }).IsUnique();

            entity.HasOne(review => review.User).WithMany()
                .HasForeignKey(review => review.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(review => review.Movie).WithMany(movie => movie.Reviews)
                .HasForeignKey(review => review.MovieId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<WatchlistItem>(entity =>
        {
            entity.ToTable("WatchlistItems", table =>
            {
                table.HasCheckConstraint(
                    "CK_WatchlistItems_ListType", "[ListType] IN (0, 1)");
                table.HasCheckConstraint(
                    "CK_WatchlistItems_WatchedAt", "[ListType] = 1 OR [WatchedAt] IS NULL");
            });

            entity.Property(item => item.UserId).IsRequired().HasMaxLength(450);
            entity.Property(item => item.ListType).HasConversion<int>();
            entity.Property(item => item.AddedAt).HasColumnType("datetime2");
            entity.Property(item => item.WatchedAt).HasColumnType("date");
            entity.HasIndex(item => new { item.UserId, item.MovieId }).IsUnique();

            entity.HasOne(item => item.User).WithMany()
                .HasForeignKey(item => item.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(item => item.Movie).WithMany(movie => movie.WatchlistItems)
                .HasForeignKey(item => item.MovieId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<UserPreferredGenre>(entity =>
        {
            entity.ToTable("UserGenrePreferences");
            entity.Property(preference => preference.UserId).IsRequired().HasMaxLength(450);
            entity.HasIndex(preference => new { preference.UserId, preference.GenreId })
                .IsUnique();

            entity.HasOne(preference => preference.User).WithMany()
                .HasForeignKey(preference => preference.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(preference => preference.Genre)
                .WithMany(genre => genre.UserGenrePreferences)
                .HasForeignKey(preference => preference.GenreId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
