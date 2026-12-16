using System.Text.Json;

namespace eQuantic.UI.Server;

/// <summary>
/// Request payload for server actions.
/// </summary>
public class ServerActionRequest
{
    public string ActionId { get; set; } = string.Empty;
    public JsonElement[]? Arguments { get; set; }
}
