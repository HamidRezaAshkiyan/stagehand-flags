using System.Text.RegularExpressions;

namespace FlagSwitch.Modules.FeatureFlags.Domain;

internal static class FlagKeys
{
    public static bool IsStageKey(string? key) =>
        key is not null && Regex.IsMatch(key, @"\A[a-z0-9][a-z0-9-]{0,62}\z");

    public static bool IsFlagKey(string? key) =>
        key is not null && Regex.IsMatch(key, @"\A[A-Za-z0-9][A-Za-z0-9_.-]{0,99}\z");
}
