using Stagehand.UseCases.Flags;
using Stagehand.Core;
using Stagehand.Core.Flags;

namespace Stagehand.Tests;

public sealed class FlagsTests
{
    [Theory]
    [InlineData("")]
    [InlineData("has spaces")]
    [InlineData("NewCheckout ")]
    [InlineData(null)]
    public async Task Create_rejects_invalid_flag_keys(string? key)
    {
        var flags = new ManageFlags(new TestFlagStore());
        var result = await flags.Create(key, null, CancellationToken.None);
        Assert.Equal(ErrorKind.Invalid, result.Error?.Kind);
    }

    [Fact]
    public async Task Create_passes_the_canonical_flag_to_storage()
    {
        var flags = new ManageFlags(new TestFlagStore
        {
            OnCreate = flag =>
            {
                Assert.Equal(new Flag("NewCheckout", "Checkout flow"), flag);
                return Result<Flag>.Ok(flag);
            }
        });

        var result = await flags.Create("NewCheckout", " Checkout flow ", CancellationToken.None);
        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData("Production", "Checkout")]
    [InlineData("production ", "Checkout")]
    [InlineData("production", "Checkout ")]
    public async Task Set_rejects_invalid_keys_before_accessing_storage(string stage, string flag)
    {
        var flags = new ManageFlags(new TestFlagStore());
        var result = await flags.Set(stage, flag, true, CancellationToken.None);
        Assert.Equal(ErrorKind.Invalid, result.Error?.Kind);
    }
}
