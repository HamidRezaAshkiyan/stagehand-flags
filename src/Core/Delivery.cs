using FlagSwitch.Core.Access;
using FlagSwitch.Core.Flags;

namespace FlagSwitch.Core.Delivery;

public sealed class DeliverFlags(IFlagStore flags, IServiceAccess access)
{
    public async Task<Result<Snapshot>> Read(string environment, string credential, CancellationToken ct)
    {
        if (!await access.CanRead(environment, credential, ct))
            return Result<Snapshot>.Fail(ErrorKind.Unauthorized, "Provide credentials for this environment.");

        return await flags.Read(environment, ct);
    }
}
