using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using SwarmUI.ApiClient.Extensions;
using SwarmUI.ApiClient.Extensions.ThreeD;
using Xunit;

namespace SwarmUI.ApiClient.Tests.Extensions;

public class ThreeDEndpointTests
{
    [Fact]
    public async Task PreservesPatchSemanticsAndServerKeys()
    {
        RecordingExtensionHttpClient http = new();
        IThreeDEndpoint client = new SwarmExtensions(http, new RecordingExtensionWebSocketClient(), "user").ThreeD;
        Assert.Equal(12, client.Extension.Endpoints.Count);
        await client.UpdateProjectAsync(new() { Id = "p", Scene = JValue.CreateNull(), Starred = false });
        Assert.Equal("ThreeDUpdateProject", http.LastEndpoint);
        Assert.Equal("user", http.LastSessionKey);
        Assert.Equal(JTokenType.Null, http.LastPayload!["scene"]?.Type);
        Assert.False((bool)http.LastPayload["starred"]!);
        Assert.Null(http.LastPayload["name"]);
        await client.CancelAsync("j");
        Assert.Equal("j", (string?)http.LastPayload["job_id"]);
        await client.SaveDerivedAsync("p", "image");
        Assert.Equal("thumbnail", (string?)http.LastPayload["kind"]);
    }

    [Fact]
    public async Task UsesSocketsForBothJobs()
    {
        RecordingExtensionWebSocketClient socket = new() { FramesToReturn = [new JObject { ["success"] = true }] };
        ThreeDEndpoint client = new(new RecordingExtensionHttpClient(), socket, "user");
        await foreach (JObject frame in client.RunStepAsync(new() { ProjectId = "id", SourceStep = 0 }))
        {
            Assert.True((bool)frame["success"]!);
        }
        Assert.Equal("ThreeDRunStep", socket.LastEndpoint);
        Assert.Equal(0, (int)socket.LastPayload!["source_step"]!);
        await foreach (JObject frame in client.InstallModelAsync("m"))
        {
            Assert.True((bool)frame["success"]!);
        }
        Assert.Equal("ThreeDInstallModel", socket.LastEndpoint);
    }
}
