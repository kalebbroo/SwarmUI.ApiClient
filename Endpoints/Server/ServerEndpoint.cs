using SwarmUI.ApiClient.Http;
using SwarmUI.ApiClient.WebSockets;

namespace SwarmUI.ApiClient.Endpoints.Server;

public partial class ServerEndpoint(ISwarmHttpClient http, ISwarmWebSocketClient sockets, string sessionKey) : IServerEndpoint
{
    private readonly ISwarmHttpClient _httpClient = http;
    private readonly ISwarmWebSocketClient _webSocketClient = sockets;
    private readonly string _sessionKey = sessionKey;
}
