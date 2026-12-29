using System;
using System.Threading.Tasks;
using SwarmUI.ApiClient.Exceptions;
using SwarmUI.ApiClient.Extensions.AudioLab;
using Xunit;

namespace SwarmUI.ApiClient.Tests.Extensions.AudioLab;

public class AudioLiveConnectionTests
{
    [Fact]
    public async Task FragmentedSessionRejectionRefreshesOnceWithoutReplayingAudio()
    {
        FakeSessionManager sessions = new();
        string id = await sessions.GetOrCreateSessionAsync("alice");
        FakeClientWebSocket socket = new([new FakeClientWebSocket.TextFrame("""{"error_id":"invalid_session_id"}""")]);
        await using AudioLiveConnection connection = new(socket, TimeSpan.FromSeconds(1), sessions, "alice", id);
        await Assert.ThrowsAsync<SwarmSessionException>(async () =>
        {
            while (!(await connection.ReceiveAsync(new byte[5])).EndOfMessage) { }
        });
        Assert.Equal(2, sessions.CreateCount);
        Assert.Equal(id, Assert.Single(sessions.Invalidations).Observed);
        Assert.Empty(socket.SentBinaryMessages);
    }
}
