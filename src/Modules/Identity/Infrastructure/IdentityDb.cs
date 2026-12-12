using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FlagSwitch.Modules.Identity.Infrastructure;

public sealed class ServiceKeyRow
{
    public Guid Id { get; init; }
    public required string Environment { get; init; }
    public required string Hash { get; init; }
    public required string Name { get; init; }
    public DateTimeOffset CreatedUtc { get; init; }
    public DateTimeOffset? RevokedUtc { get; set; }
}

public sealed class IdentityDb(DbContextOptions<IdentityDb> options) : IdentityDbContext<IdentityUser>(options)
{
    public DbSet<ServiceKeyRow> ServiceKeys => Set<ServiceKeyRow>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        base.OnModelCreating(model);
        var keys = model.Entity<ServiceKeyRow>().ToTable("ServiceKeys", "access");
        keys.HasKey(row => row.Id);
        keys.Property(row => row.Environment).HasMaxLength(63).UseCollation("Latin1_General_100_BIN2");
        keys.Property(row => row.Name).HasMaxLength(100);
        keys.Property(row => row.Hash).HasMaxLength(64).IsUnicode(false);
        keys.HasIndex(row => row.Hash).IsUnique();
    }
}
