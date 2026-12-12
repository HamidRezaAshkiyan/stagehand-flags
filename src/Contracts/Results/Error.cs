namespace Stagehand.Core;

public sealed record Error(ErrorKind Kind, string Message);
