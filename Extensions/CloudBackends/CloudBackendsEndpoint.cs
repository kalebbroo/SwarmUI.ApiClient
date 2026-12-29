using SwarmUI.ApiClient.Http;
using SwarmUI.ApiClient.WebSockets;

namespace SwarmUI.ApiClient.Extensions.CloudBackends;

public partial interface ICloudBackendsEndpoint : ISwarmExtensionEndpoint
{
}

public partial class CloudBackendsEndpoint(ISwarmHttpClient http, ISwarmWebSocketClient sockets, string sessionKey) : ICloudBackendsEndpoint
{
    private readonly ISwarmHttpClient _httpClient = http;
    private readonly ISwarmWebSocketClient _webSocketClient = sockets;
    private readonly string _sessionKey = sessionKey;

    public static readonly SwarmExtensionInfo ExtensionInfo = new()
    {
        Name = "CloudBackends",
        DisplayName = "CloudBackends",
        RepositoryUrl = "https://github.com/HartsyAI/SwarmUI-CloudBackends",
        Endpoints = AdditionalRoutes
    };

    public SwarmExtensionInfo Extension => ExtensionInfo;
}
