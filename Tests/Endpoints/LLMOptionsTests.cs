using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;
using Xunit;

namespace SwarmUI.ApiClient.Tests.Endpoints;

public class LLMOptionsTests
{
    [Fact]
    public async Task ThreadControlsAndProfileNotesRemainOptIn()
    {
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        await using WebApplication app = builder.Build();
        ConcurrentDictionary<string, JObject> bodies = new();
        app.MapPost("/API/GetNewSession", () => Results.Json(new { session_id = "fixture" }));
        app.MapPost("/API/{route}", async (HttpContext context) =>
        {
            using StreamReader reader = new(context.Request.Body);
            bodies[context.Request.RouteValues["route"]!.ToString()!] = JObject.Parse(await reader.ReadToEndAsync());
            await context.Response.WriteAsJsonAsync(new { success = true, state = "ok", notes = new[] { new { id = 3 } }, thread = new { id = "thread" }, vendor = new { x = 2 } });
        });
        app.Urls.Add("http://127.0.0.1:0");
        await app.StartAsync();
        await using SwarmClient client = new(new SwarmClientOptions { BaseUrl = app.Urls.Single() });
        const string create = "LLMAssistantCreateThread";
        const string profile = "LLMAssistantGetUserProfile";
        await client.Extensions.LLMAssistant.CreateThreadAsync("a", "title");
        Assert.Null(bodies[create]["autoEnhance"]);
        Assert.True((bool)bodies[create]["rememberChat"]!);
        global::SwarmUI.ApiClient.Extensions.LLMAssistant.Contracts.ThreadResponse thread = await client.Extensions.LLMAssistant.CreateThreadWithOptionsAsync(new()
        {
            Mode = "code", AutoEnhance = false, RememberChat = false, ProjectId = "p", WorkspaceId = "w", ExpectedProjectRevision = 5000000000
        });
        Assert.Equal("thread", (string?)thread.Thread!["id"]);
        Assert.Equal("off", (string?)bodies[create]["autoEnhance"]);
        Assert.False((bool)bodies[create]["rememberChat"]!);
        Assert.Equal("code", (string?)bodies[create]["mode"]);
        Assert.Equal("w", (string?)bodies[create]["workspaceId"]);
        Assert.Equal("p", (string?)bodies[create]["projectId"]);
        Assert.Equal(5000000000, (long)bodies[create]["expectedProjectRevision"]!);
        await client.Extensions.LLMAssistant.GetUserProfileAsync();
        Assert.Null(bodies[profile]["includeNotes"]);
        global::SwarmUI.ApiClient.Extensions.LLMAssistant.Contracts.UserProfileResponse memory = await client.Extensions.LLMAssistant.GetUserProfileWithNotesAsync();
        Assert.True((bool)bodies[profile]["includeNotes"]!);
        Assert.Equal("ok", memory.State);
        Assert.Single(memory.Notes!);
        Assert.Equal(2, (int)memory.AdditionalData!["vendor"]["x"]!);
        await app.StopAsync();
    }
}
