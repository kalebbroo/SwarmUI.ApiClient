using System;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SwarmUI.ApiClient.Http;
using SwarmUI.ApiClient.Sessions;
using SwarmUI.ApiClient.WebSockets;

namespace SwarmUI.ApiClient.Extensions.AudioLab;

/// <summary>Caller-owned live audio transport after the initial Swarm session message. Callers handle the extension's binary frames, device handshake and JSON events.</summary>
public sealed class AudioLiveConnection : IAsyncDisposable
{
    private readonly IClientWebSocket _socket;
    private readonly TimeSpan _closeTimeout;

    private AudioLiveConnection(IClientWebSocket socket, TimeSpan closeTimeout)
    {
        _socket = socket;
        _closeTimeout = closeTimeout;
    }

    internal static async Task<AudioLiveConnection> ConnectAsync(string route, JObject start, string sessionKey, ISessionManager sessions, SwarmClientOptions options, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(start);
        JObject payload = (JObject)start.DeepClone();
        payload["session_id"] = await sessions.GetOrCreateSessionAsync(sessionKey, cancellationToken).ConfigureAwait(false);
        UriBuilder uri = new($"{options.NormalizedBaseUrl}/API/{route}");
        uri.Scheme = uri.Scheme == Uri.UriSchemeHttps ? "wss" : "ws";
        IClientWebSocket socket = await WebSocketConnectionHelpers.ConnectWithRetryAsync(ClientWebSocketFactory.Instance, options, SwarmResiliencePipelines.BuildWebSocketConnectPipeline(options), uri.Uri, cancellationToken).ConfigureAwait(false);
        try
        {
            byte[] bytes = Encoding.UTF8.GetBytes(payload.ToString(Formatting.None));
            await socket.SendAsync(bytes, WebSocketMessageType.Text, true, cancellationToken).ConfigureAwait(false);
            return new AudioLiveConnection(socket, options.WebSocketCloseTimeout);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    public Task SendAsync(ArraySegment<byte> buffer, WebSocketMessageType type, CancellationToken cancellationToken = default) =>
        _socket.SendAsync(buffer, type, true, cancellationToken);

    public Task<WebSocketReceiveResult> ReceiveAsync(ArraySegment<byte> buffer, CancellationToken cancellationToken = default) =>
        _socket.ReceiveAsync(buffer, cancellationToken);

    public async ValueTask DisposeAsync()
    {
        try
        {
            await WebSocketConnectionHelpers.GracefulCloseAsync(_socket, _closeTimeout, null, CancellationToken.None).ConfigureAwait(false);
        }
        finally
        {
            _socket.Dispose();
        }
    }
}
