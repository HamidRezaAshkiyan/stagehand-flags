using FlagSwitch.Core.Flags;
using Microsoft.EntityFrameworkCore;

namespace FlagSwitch.Modules.FeatureFlags.Infrastructure;

public sealed class EnvironmentRow
{
    public required string Key { get; init; }
    public long Revision { get; set; }
}

public sealed class FlagsDb(DbContextOptions<FlagsDb> options) : DbContext(options)
{
    public DbSet<EnvironmentRow> Environments => Set<EnvironmentRow>();
    public DbSet<Flag> Flags => Set<Flag>();
    public DbSet<FlagValue> Values => Set<FlagValue>();

    protected override void OnModelCreating(ModelBuilder model)
    {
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
    }
}
