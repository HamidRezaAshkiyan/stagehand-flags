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
