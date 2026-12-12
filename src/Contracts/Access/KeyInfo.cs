namespace FlagSwitch.Core.Access;

public sealed record KeyInfo(Guid Id, string Name, DateTimeOffset CreatedUtc, DateTimeOffset? RevokedUtc);
