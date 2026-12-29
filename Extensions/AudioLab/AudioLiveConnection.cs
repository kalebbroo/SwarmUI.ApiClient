using System;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SwarmUI.ApiClient.Exceptions;
using SwarmUI.ApiClient.Http;
using SwarmUI.ApiClient.Sessions;
using SwarmUI.ApiClient.WebSockets;

namespace SwarmUI.ApiClient.Extensions.AudioLab;

/// <summary>Caller-owned live audio transport after the initial Swarm session message. Callers handle the extension's binary frames, device handshake and JSON events.</summary>
public sealed class AudioLiveConnection : IAsyncDisposable
{
    private readonly IClientWebSocket _socket;
    private readonly TimeSpan _closeTimeout;
    private readonly ISessionManager _sessions;
    private readonly string _sessionKey;
    private readonly string _sessionId;
    private MemoryStream? _initialText = new();

    internal AudioLiveConnection(IClientWebSocket socket, TimeSpan closeTimeout, ISessionManager sessions, string sessionKey, string sessionId)
    {
        _socket = socket;
        _closeTimeout = closeTimeout;
        _sessions = sessions;
        _sessionKey = sessionKey;
        _sessionId = sessionId;
    }

    internal static async Task<AudioLiveConnection> ConnectAsync(string route, JObject start, string sessionKey, ISessionManager sessions, SwarmClientOptions options, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(start);
        JObject payload = (JObject)start.DeepClone();
        string sessionId = await sessions.GetOrCreateSessionAsync(sessionKey, cancellationToken).ConfigureAwait(false);
        payload["session_id"] = sessionId;
        UriBuilder uri = new($"{options.NormalizedBaseUrl}/API/{route}");
        uri.Scheme = uri.Scheme == Uri.UriSchemeHttps ? "wss" : "ws";
        IClientWebSocket socket = await WebSocketConnectionHelpers.ConnectWithRetryAsync(ClientWebSocketFactory.Instance, options, SwarmResiliencePipelines.BuildWebSocketConnectPipeline(options), uri.Uri, cancellationToken).ConfigureAwait(false);
        try
        {
            byte[] bytes = Encoding.UTF8.GetBytes(payload.ToString(Formatting.None));
            await socket.SendAsync(bytes, WebSocketMessageType.Text, true, cancellationToken).ConfigureAwait(false);
            return new AudioLiveConnection(socket, options.WebSocketCloseTimeout, sessions, sessionKey, sessionId);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    public Task SendAsync(ArraySegment<byte> buffer, WebSocketMessageType type, CancellationToken cancellationToken = default) =>
        _socket.SendAsync(buffer, type, true, cancellationToken);

    /// <summary>Swarm session rejection invalidates the observed session and raises SwarmSessionException.
    /// Reconnect and repeat the device handshake explicitly. Binary audio and device frames cannot be replayed safely.</summary>
    public async Task<WebSocketReceiveResult> ReceiveAsync(ArraySegment<byte> buffer, CancellationToken cancellationToken = default)
    {
        WebSocketReceiveResult result = await _socket.ReceiveAsync(buffer, cancellationToken).ConfigureAwait(false);
        // Wake ingest waits for the device's hello, so reading ahead in ConnectAsync would deadlock.
        if (_initialText is null)
        {
            return result;
        }
        if (result.MessageType == WebSocketMessageType.Text && _initialText.Length + result.Count <= 65536)
        {
            _initialText.Write(buffer.Array!, buffer.Offset, result.Count);
            if (!result.EndOfMessage)
            {
                return result;
            }
            try
            {
                JObject reply = JObject.Parse(Encoding.UTF8.GetString(_initialText.GetBuffer(), 0, (int)_initialText.Length));
                if (string.Equals(reply["error_id"]?.ToString(), "invalid_session_id", StringComparison.OrdinalIgnoreCase))
                {
                    await _sessions.RefreshSessionAsync(_sessionKey, _sessionId, cancellationToken).ConfigureAwait(false);
                    throw new SwarmSessionException("Live audio session expired. Reconnect with the refreshed session.");
                }
            }
            catch (JsonException)
            {
                // Application text belongs to the caller.
            }
        }
        _initialText.Dispose();
        _initialText = null;
        return result;
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            await WebSocketConnectionHelpers.GracefulCloseAsync(_socket, _closeTimeout, null, CancellationToken.None).ConfigureAwait(false);
        }
        finally
        {
            _initialText?.Dispose();
            _socket.Dispose();
        }
    }
}
