namespace FlagSwitch.Core;

public sealed record Error(ErrorKind Kind, string Message);
