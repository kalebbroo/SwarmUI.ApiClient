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

public class RawArgumentTests
{
    [Fact]
    public async Task RawFieldsAreTopLevelAndSupplyRequiredCollections()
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
            if (context.Request.RouteValues["route"]!.ToString() == "ListBackends")
            {
                await context.Response.WriteAsync("""{"7":{"id":7,"enabled":true,"vendor":{"name":"x"}},"metadata":{}}""");
                return;
            }
            await context.Response.WriteAsJsonAsync(new { success = true });
        });
        app.Urls.Add("http://127.0.0.1:0");
        await app.StartAsync();
        await using SwarmClient client = new(new SwarmClientOptions { BaseUrl = app.Urls.Single() });
        await client.Presets.AddNewPresetAsync(new() { Title = "sample", Parameters = new() { ["model"] = "example" }, IsStarred = true, PreviewImageMetadata = "info" });
        await client.Admin.DebugAddLanguageDataAsync(["hello"]);
        await client.Admin.ListRecentLogMessagesAsync(["Info"]);
        Assert.Empty((JObject)bodies["ListRecentLogMessages"]["last_sequence_ids"]!);
        await client.Admin.ListRecentLogMessagesAsync(["Info"], new() { ["Info"] = 10 });
        await client.Admin.UpdateSelectedAndRestartAsync(["first"], ["second"], doUpdateServer: true, force: true);
        await client.Backends.RestartBackendsAsync("7");
        await client.Backends.SetBackendEnabledAsync(7, false);
        await client.Backends.AddBackendByTypeAsync("example");
        global::SwarmUI.ApiClient.Contracts.Responses.BackendsListResponse list = await client.Backends.ListBackendsAsync(true, true);
        await client.Admin.EditRoleAsync("role", "description", 4, 1, 13, false, null, null, null);
        await client.Models.ListModelsAsync();
        Assert.False((bool)bodies["ListModels"]["dataImages"]!);
        await client.Models.ListModelsWithDataImagesAsync("LoRA", "styles");
        await client.Generation.RefreshWildcardsAsync();
        await app.StopAsync();
        Assert.Equal(11, bodies.Count);
        Assert.True((bool)bodies["ListModels"]["dataImages"]!);
        Assert.Equal("LoRA", (string?)bodies["ListModels"]["subtype"]);
        Assert.Equal("styles", (string?)bodies["ListModels"]["path"]);
        Assert.True((bool)bodies["TriggerRefresh"]["strong"]!);
        Assert.Equal("wildcards", (string?)bodies["TriggerRefresh"]["refreshType"]);
        Assert.Equal("7", (string?)bodies["RestartBackends"]["backend"]);
        Assert.Equal(7, (int)bodies["ToggleBackend"]["backend_id"]!);
        Assert.False((bool)bodies["ToggleBackend"]["enabled"]!);
        Assert.Equal("example", (string?)bodies["AddNewBackend"]["type_id"]);
        Assert.True((bool)bodies["ListBackends"]["nonreal"]!);
        Assert.True((bool)bodies["ListBackends"]["full_data"]!);
        Assert.Equal(7L, Assert.Single(list.Backends!)["id"]);
        Assert.True(list.RawData!.ContainsKey("metadata"));
        Assert.Equal(13, (int)bodies["AdminEditRole"]["max_queued"]!);
        foreach (JObject body in bodies.Values)
        {
            Assert.Null(body["raw"]);
            Assert.Equal("fixture", (string?)body["session_id"]);
        }
        JObject preset = bodies["AddNewPreset"];
        Assert.Equal("example", (string?)preset["param_map"]!["model"]);
        Assert.Equal("info", (string?)preset["preview_image_metadata"]);
        Assert.True((bool)preset["is_starred"]!);
        Assert.Equal("hello", (string?)bodies["DebugLanguageAdd"]["set"]![0]);
        Assert.Equal("Info", (string?)bodies["ListRecentLogMessages"]["types"]![0]);
        Assert.Equal(10, (int)bodies["ListRecentLogMessages"]["last_sequence_ids"]!["Info"]!);
        JObject update = bodies["UpdateAndRestart"];
        Assert.Equal("first", (string?)update["extensionsToUpdate"]![0]);
        Assert.Equal("second", (string?)update["backendsToUpdate"]![0]);
        Assert.True((bool)update["doUpdateServer"]!);
        Assert.True((bool)update["force"]!);
        Assert.False((bool)update["aggressive"]!);
    }
}
