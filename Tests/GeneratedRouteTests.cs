using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.WebSockets;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json.Linq;
using SwarmUI.ApiClient.Extensions;
using Xunit;

namespace SwarmUI.ApiClient.Tests;

public class GeneratedRouteTests
{
    [Fact]
    public async Task EveryAdditionalRouteSendsItsDeclaredArgumentsAndTransport()
    {
        using CancellationTokenSource budget = new(TimeSpan.FromSeconds(90));
        WebApplicationBuilder builder = WebApplication.CreateBuilder();
        builder.Logging.ClearProviders();
        await using WebApplication server = builder.Build();
        ConcurrentDictionary<string, (bool Socket, JObject Body)> received = new();
        int logoutAttempts = 0;
        server.UseWebSockets();
        server.MapPost("/API/GetNewSession", () => Results.Json(new { session_id = "local" }));
        server.Map("/API/{route}", async (HttpContext context) =>
        {
            string route = context.Request.RouteValues["route"]!.ToString()!;
            if (route == "Logout" && Interlocked.Increment(ref logoutAttempts) == 1)
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsJsonAsync(new { error_id = "invalid_session_id" }, budget.Token);
                return;
            }
            if (context.WebSockets.IsWebSocketRequest)
            {
                using WebSocket socket = await context.WebSockets.AcceptWebSocketAsync();
                byte[] data = new byte[32768];
                WebSocketReceiveResult message = await socket.ReceiveAsync(new ArraySegment<byte>(data), budget.Token);
                received[route] = (true, JObject.Parse(Encoding.UTF8.GetString(data, 0, message.Count)));
                byte[] reply = Encoding.UTF8.GetBytes("""{"success":true}""");
                await socket.SendAsync(new ArraySegment<byte>(reply), WebSocketMessageType.Text, true, budget.Token);
                await socket.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "done", budget.Token);
                return;
            }
            using StreamReader reader = new(context.Request.Body);
            received[route] = (false, JObject.Parse(await reader.ReadToEndAsync(budget.Token)));
            await context.Response.WriteAsJsonAsync(new { success = true }, budget.Token);
        });
        server.Urls.Add("http://127.0.0.1:0");
        await server.StartAsync(budget.Token);
        await using SwarmClient client = new(new SwarmClientOptions { BaseUrl = server.Urls.Single() });
        ISwarmClient scoped = client.ForSession("fixture");
        await using SwarmClient interactive = new(new SwarmClientOptions { BaseUrl = server.Urls.Single(), EnableInteractiveLogin = true });
        Assert.Throws<InvalidOperationException>(() => interactive.ForSession("another"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => scoped.Server.LoginAsync("fixture", "fixture"));
        await Assert.ThrowsAsync<InvalidOperationException>(() => client.Server.LogoutAsync());
        string[] rows = File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "routes.tsv"));
        int count = 0;
        foreach (string row in rows.Where(line => line.Length > 0 && !line.StartsWith('#')))
        {
            string[] fields = row.Split('\t');
            string route = fields[1];
            bool core = fields[0] == "Server";
            PropertyInfo group = (core ? typeof(ISwarmClient) : typeof(ISwarmExtensions)).GetProperty(fields[0])!;
            ISwarmClient target = route is "Login" or "Logout" ? interactive : scoped;
            object endpoint = group.GetValue(core ? target : target.Extensions)!;
            if (!core)
            {
                Assert.Contains(route, ((ISwarmExtensionEndpoint)endpoint).Extension.Endpoints);
            }
            MethodInfo method = group.PropertyType.GetMethod(fields[2] + "Async")!;
            ParameterInfo[] parameters = method.GetParameters();
            object[] arguments = parameters.Select(param => Example(param.ParameterType, budget.Token)).ToArray();
            JObject expected = new();
            if (route is not ("Login" or "RegisterBasic" or "RegisterOAuth"))
            {
                expected["session_id"] = "local";
            }
            for (int i = 0; i < parameters.Length - 1; i++)
            {
                if (arguments[i] is JObject raw)
                {
                    expected.Merge(raw);
                }
                else
                {
                    expected[parameters[i].Name!] = JToken.FromObject(arguments[i]);
                }
            }
            object result = method.Invoke(endpoint, arguments)!;
            if (result is Task<JObject> http)
            {
                Assert.True((bool)(await http)["success"]!);
            }
            else
            {
                int frames = 0;
                await foreach (JObject frame in (IAsyncEnumerable<JObject>)result)
                {
                    Assert.True((bool)frame["success"]!);
                    frames++;
                }
                Assert.Equal(1, frames);
            }
            Assert.True(received.TryGetValue(route, out (bool Socket, JObject Body) actual), route);
            Assert.Equal(fields[3] == "WS", actual.Socket);
            Assert.True(JToken.DeepEquals(expected, actual.Body), route);
            Assert.All(arguments.OfType<JObject>(), raw => Assert.Single(raw.Properties()));
            count++;
        }
        Assert.Equal(2, logoutAttempts);
        Assert.True(count > 0);
        Assert.Equal(count, received.Count);
        await server.StopAsync(budget.Token);
    }

    private static object Example(Type type, CancellationToken token)
    {
        if (type == typeof(CancellationToken)) return token;
        if (type == typeof(string)) return "fixture";
        if (type == typeof(int)) return 2;
        if (type == typeof(bool)) return false;
        if (type == typeof(double)) return 0.5;
        if (type == typeof(float)) return 0.5f;
        if (type == typeof(long)) return 42L;
        if (type == typeof(string[])) return new[] { "a", "b" };
        if (type == typeof(JObject)) return JObject.Parse("""{"vendor":{"items":[1,null]}}""");
        throw new NotSupportedException(type.Name);
    }
}
