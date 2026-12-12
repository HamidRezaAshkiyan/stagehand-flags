using FlagSwitch.Core.Access;

namespace FlagSwitch.Tests;

internal sealed class TestAccess : IServiceAccess
{
    public Task<bool> CanRead(string environment, string credential, CancellationToken ct) =>
        Task.FromResult(environment == "staging" && credential == "staging-key");
}
