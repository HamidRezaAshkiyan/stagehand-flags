namespace FlagSwitch.Client;

public sealed class FlagSwitchOptions
{
    public Uri? BaseAddress { get; set; }
    public string Environment { get; set; } = "";
    public string ServiceKey { get; set; } = "";
    public bool UseServerSentEvents { get; set; }
    public TimeSpan RefreshInterval { get; set; } = TimeSpan.FromSeconds(30);
}
