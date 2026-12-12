using FlagSwitch.Core.Flags;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FlagSwitch.Sql;

public sealed class EnvironmentRow
{
    public required string Key { get; init; }
    public long Revision { get; set; }
}

public sealed class ServiceKeyRow
{
    public Guid Id { get; init; }
    public required string Environment { get; init; }
    public required string Hash { get; init; }
    public required string Name { get; init; }
    public DateTimeOffset CreatedUtc { get; init; }
    public DateTimeOffset? RevokedUtc { get; set; }
}

public sealed class Database(DbContextOptions<Database> options)
    : IdentityDbContext<IdentityUser>(options)
{
    public DbSet<EnvironmentRow> Environments => Set<EnvironmentRow>();
    public DbSet<Flag> Flags => Set<Flag>();
    public DbSet<FlagValue> Values => Set<FlagValue>();
    public DbSet<ServiceKeyRow> ServiceKeys => Set<ServiceKeyRow>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);

        var stages = model.Entity<EnvironmentRow>().ToTable("Environments", "flags");
        stages.HasKey(row => row.Key);
        stages.Property(row => row.Key).HasMaxLength(63).UseCollation("Latin1_General_100_BIN2");
        stages.HasData(new EnvironmentRow { Key = "development" },
            new EnvironmentRow { Key = "staging" }, new EnvironmentRow { Key = "production" });

        var flags = model.Entity<Flag>().ToTable("FeatureFlags", "flags");
        flags.HasKey(row => row.Key);
        flags.Property(row => row.Key).HasMaxLength(100).UseCollation("Latin1_General_100_BIN2");
        flags.Property(row => row.Description).HasMaxLength(500);

        var values = model.Entity<FlagValue>().ToTable("EnvironmentFlagValues", "flags");
        values.HasKey(row => new { row.StageKey, row.FlagKey });
        values.Property(row => row.StageKey).HasMaxLength(63).UseCollation("Latin1_General_100_BIN2");
        values.Property(row => row.FlagKey).HasMaxLength(100).UseCollation("Latin1_General_100_BIN2");
        values.HasOne<Flag>().WithMany().HasForeignKey(row => row.FlagKey);
        values.HasOne<EnvironmentRow>().WithMany().HasForeignKey(row => row.StageKey);

        var keys = model.Entity<ServiceKeyRow>().ToTable("ServiceKeys", "access");
        keys.HasKey(row => row.Id);
        keys.Property(row => row.Environment).HasMaxLength(63).UseCollation("Latin1_General_100_BIN2");
        keys.Property(row => row.Name).HasMaxLength(100);
        keys.Property(row => row.Hash).HasMaxLength(64).IsUnicode(false);
        keys.HasIndex(row => row.Hash).IsUnique();
        keys.HasOne<EnvironmentRow>().WithMany().HasForeignKey(row => row.Environment);
    }
}
