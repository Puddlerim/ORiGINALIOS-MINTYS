using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ZaidimuPortalasMVC.Models;

namespace ZaidimuPortalasMVC.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext(options)
{
    public DbSet<Game> Games => Set<Game>();
    public DbSet<PersonalGameEntry> PersonalGameEntries => Set<PersonalGameEntry>();
    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<Complaint> Complaints => Set<Complaint>();
    public DbSet<FriendRequest> FriendRequests => Set<FriendRequest>();
    public DbSet<Friendship> Friendships => Set<Friendship>();
    public DbSet<Developer> Developers => Set<Developer>();
    public DbSet<Publisher> Publishers => Set<Publisher>();
    public DbSet<Genre> Genres => Set<Genre>();
    public DbSet<Platform> Platforms => Set<Platform>();
    public DbSet<WeeklyGame> WeeklyGames => Set<WeeklyGame>();
    public DbSet<WeeklyGameResult> WeeklyGameResults => Set<WeeklyGameResult>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Kol kas paliekama esama IdentityUser autentifikacija.
        builder.Entity<IdentityUser>().Property(x => x.Id).HasMaxLength(255);
        builder.Entity<IdentityRole>().Property(x => x.Id).HasMaxLength(255);
        builder.Entity<IdentityUserLogin<string>>().Property(x => x.LoginProvider).HasMaxLength(128);
        builder.Entity<IdentityUserLogin<string>>().Property(x => x.ProviderKey).HasMaxLength(128);
        builder.Entity<IdentityUserToken<string>>().Property(x => x.LoginProvider).HasMaxLength(128);
        builder.Entity<IdentityUserToken<string>>().Property(x => x.Name).HasMaxLength(128);

        var game = builder.Entity<Game>();
        game.Property(x => x.Pavadinimas).HasMaxLength(255).IsRequired();
        game.Property(x => x.VirselioUrl).IsRequired(false);
        // Seni prototipo sąrašai; normalizuoti ryšiai saugomi tarpinėse lentelėse.
        game.Ignore(x => x.Zanrai);
        game.Ignore(x => x.Platformos);
        game.HasOne<Publisher>().WithMany().HasForeignKey(x => x.PublisherId).OnDelete(DeleteBehavior.SetNull);
        game.HasMany(x => x.Developers).WithMany().UsingEntity<Dictionary<string, object>>("GameDevelopers",
            r => r.HasOne<Developer>().WithMany().HasForeignKey("DeveloperId"),
            l => l.HasOne<Game>().WithMany().HasForeignKey("GameId"),
            j => { j.ToTable("GameDevelopers"); j.HasKey("GameId", "DeveloperId"); });
        game.HasMany(x => x.Genres).WithMany().UsingEntity<Dictionary<string, object>>("GameGenres",
            r => r.HasOne<Genre>().WithMany().HasForeignKey("GenreId"),
            l => l.HasOne<Game>().WithMany().HasForeignKey("GameId"),
            j => { j.ToTable("GameGenres"); j.HasKey("GameId", "GenreId"); });
        game.HasMany(x => x.Platforms).WithMany().UsingEntity<Dictionary<string, object>>("GamePlatforms",
            r => r.HasOne<Platform>().WithMany().HasForeignKey("PlatformId"),
            l => l.HasOne<Game>().WithMany().HasForeignKey("GameId"),
            j => { j.ToTable("GamePlatforms"); j.HasKey("GameId", "PlatformId"); });

        var entry = builder.Entity<PersonalGameEntry>();
        entry.HasIndex(x => new { x.UserId, x.GameId }).IsUnique();
        entry.HasOne<IdentityUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        entry.HasOne<Game>().WithMany().HasForeignKey(x => x.GameId).OnDelete(DeleteBehavior.Cascade);

        var review = builder.Entity<Review>();
        review.HasOne<IdentityUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        review.HasOne<Game>().WithMany().HasForeignKey(x => x.GameId).OnDelete(DeleteBehavior.Cascade);

        var complaint = builder.Entity<Complaint>();
        complaint.HasOne<Review>().WithMany().HasForeignKey(x => x.ReviewId).OnDelete(DeleteBehavior.Cascade);
        complaint.HasOne<IdentityUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        complaint.HasOne<IdentityUser>().WithMany().HasForeignKey(x => x.AdministratorId).OnDelete(DeleteBehavior.SetNull);

        var request = builder.Entity<FriendRequest>();
        request.HasOne<IdentityUser>().WithMany().HasForeignKey(x => x.SenderId).OnDelete(DeleteBehavior.Cascade);
        request.HasOne<IdentityUser>().WithMany().HasForeignKey(x => x.RecipientId).OnDelete(DeleteBehavior.Cascade);
        var friendship = builder.Entity<Friendship>();
        friendship.HasOne<IdentityUser>().WithMany().HasForeignKey(x => x.FirstUserId).OnDelete(DeleteBehavior.Cascade);
        friendship.HasOne<IdentityUser>().WithMany().HasForeignKey(x => x.SecondUserId).OnDelete(DeleteBehavior.Cascade);
        friendship.HasIndex(x => new { x.FirstUserId, x.SecondUserId }).IsUnique();

        builder.Entity<WeeklyGame>().HasOne<Game>().WithMany().HasForeignKey(x => x.GameId).OnDelete(DeleteBehavior.Cascade);
        var result = builder.Entity<WeeklyGameResult>();
        result.HasOne<WeeklyGame>().WithMany().HasForeignKey(x => x.WeeklyGameId).OnDelete(DeleteBehavior.Cascade);
        result.HasOne<IdentityUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        result.HasIndex(x => new { x.WeeklyGameId, x.UserId }).IsUnique();
    }
}
