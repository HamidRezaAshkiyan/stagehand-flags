using System.Security.Cryptography;
using System.Text;

namespace FlagSwitch.Modules.Identity.Domain;

internal static class ServiceCredential
{
    public static string Generate() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    public static bool IsWellFormed(string value) => value.Length == 64 && value.All(Uri.IsHexDigit);
    public static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
