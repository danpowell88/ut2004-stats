using Microsoft.EntityFrameworkCore;
using Ut2004Stats.Core.Domain;

namespace Ut2004Stats.Core.Data;

public class StatsDbContext(DbContextOptions<StatsDbContext> options) : DbContext(options)
{
    public DbSet<Server> Servers => Set<Server>();
    public DbSet<GameMap> Maps => Set<GameMap>();
    public DbSet<GameType> GameTypes => Set<GameType>();
    public DbSet<Player> Players => Set<Player>();
    public DbSet<Weapon> Weapons => Set<Weapon>();
    public DbSet<Match> Matches => Set<Match>();
    public DbSet<MatchPlayer> MatchPlayers => Set<MatchPlayer>();
    public DbSet<MatchPlayerWeapon> MatchPlayerWeapons => Set<MatchPlayerWeapon>();
    public DbSet<KillEvent> Kills => Set<KillEvent>();
    public DbSet<SpecialEvent> SpecialEvents => Set<SpecialEvent>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Server>(e =>
        {
            e.HasIndex(x => new { x.Name, x.Port }).IsUnique();
            e.Property(x => x.Name).HasMaxLength(200);
        });

        b.Entity<GameMap>(e =>
        {
            e.HasIndex(x => x.Name).IsUnique();
            e.Property(x => x.Name).HasMaxLength(120);
            e.Property(x => x.Prefix).HasMaxLength(16);
        });

        b.Entity<GameType>(e =>
        {
            e.HasIndex(x => x.ClassName).IsUnique();
            e.Property(x => x.ClassName).HasMaxLength(160);
            e.Property(x => x.DisplayName).HasMaxLength(80);
        });

        b.Entity<Player>(e =>
        {
            e.HasIndex(x => x.Name).IsUnique();
            e.Property(x => x.Name).HasMaxLength(120);
        });

        b.Entity<Weapon>(e =>
        {
            e.HasIndex(x => x.ClassName).IsUnique();
            e.Property(x => x.ClassName).HasMaxLength(160);
            e.Property(x => x.DisplayName).HasMaxLength(80);
        });

        b.Entity<Match>(e =>
        {
            // Import idempotency: a given log file may only ever produce one match.
            e.HasIndex(x => x.LogFileName).IsUnique();
            e.HasIndex(x => x.StartedAt);
            e.Property(x => x.LogFileName).HasMaxLength(260);
            e.Property(x => x.Mutators).HasMaxLength(500);

            e.HasOne(x => x.Server).WithMany(x => x.Matches)
                .HasForeignKey(x => x.ServerId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Map).WithMany(x => x.Matches)
                .HasForeignKey(x => x.MapId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.GameType).WithMany(x => x.Matches)
                .HasForeignKey(x => x.GameTypeId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<MatchPlayer>(e =>
        {
            e.HasIndex(x => new { x.MatchId, x.SlotId });
            e.Property(x => x.NameUsed).HasMaxLength(120);

            e.HasOne(x => x.Match).WithMany(x => x.Players)
                .HasForeignKey(x => x.MatchId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Player).WithMany(x => x.Appearances)
                .HasForeignKey(x => x.PlayerId).OnDelete(DeleteBehavior.Cascade);

            e.Ignore(x => x.Ratio);
            e.Ignore(x => x.Efficiency);
        });

        b.Entity<MatchPlayerWeapon>(e =>
        {
            e.HasIndex(x => new { x.MatchPlayerId, x.WeaponId }).IsUnique();

            e.HasOne(x => x.MatchPlayer).WithMany(x => x.Weapons)
                .HasForeignKey(x => x.MatchPlayerId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Weapon).WithMany()
                .HasForeignKey(x => x.WeaponId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<KillEvent>(e =>
        {
            e.HasIndex(x => x.MatchId);

            e.HasOne(x => x.Match).WithMany(x => x.Kills)
                .HasForeignKey(x => x.MatchId).OnDelete(DeleteBehavior.Cascade);
            // No cascade from the player side: a match owns its kills, and two paths
            // to the same rows would trip SQLite's multiple-cascade-path restriction.
            e.HasOne(x => x.KillerMatchPlayer).WithMany()
                .HasForeignKey(x => x.KillerMatchPlayerId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.VictimMatchPlayer).WithMany()
                .HasForeignKey(x => x.VictimMatchPlayerId).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.Weapon).WithMany()
                .HasForeignKey(x => x.WeaponId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<SpecialEvent>(e =>
        {
            e.HasIndex(x => x.MatchId);

            e.HasOne(x => x.Match).WithMany(x => x.SpecialEvents)
                .HasForeignKey(x => x.MatchId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.MatchPlayer).WithMany()
                .HasForeignKey(x => x.MatchPlayerId).OnDelete(DeleteBehavior.NoAction);
        });
    }
}
