using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using SwarmUI.ApiClient;
using SwarmUI.ApiClient.Exceptions;
using SwarmUI.ApiClient.Http;
using SwarmUI.ApiClient.Sessions;
using Xunit;

namespace SwarmUI.ApiClient.Tests.Sessions;

/// <summary>Tests for the keyed session pool: single-flight creation, CAS invalidation, failure backoff, per-key isolation.</summary>
public class SessionManagerTests
{
    /// <summary>Counting GetNewSession backend with controllable failure and latency.</summary>
    private sealed class CountingHttpClient : ISwarmHttpClient
    {
        public int Calls;
        public volatile bool Fail;
        public TimeSpan Latency = TimeSpan.Zero;
        public Task ResponseGate = Task.CompletedTask;

        public async Task<TResponse> PostJsonAsync<TResponse>(string endpoint, object? payload = null, string sessionKey = SwarmSessionKeys.Default, CancellationToken cancellationToken = default) where TResponse : class
        {
            int call = Interlocked.Increment(ref Calls);
            await ResponseGate.WaitAsync(cancellationToken);
            if (Latency > TimeSpan.Zero)
            {
                await Task.Delay(Latency, cancellationToken);
            }
            if (Fail)
            {
                throw new SwarmHttpException(System.Net.HttpStatusCode.ServiceUnavailable, "server down");
            }
            JObject response = new()
            {
                ["session_id"] = $"session-{call}",
                ["user_id"] = "local",
                ["version"] = "1.0-test",
                ["server_id"] = "srv-test"
            };
            return (TResponse)(object)response;
        }
    }

    private static SessionManager Create(CountingHttpClient http, TimeSpan? backoff = null, TimeSpan? eviction = null)
    {
        SwarmClientOptions options = new()
        {
            SessionCreateFailureBackoff = backoff ?? TimeSpan.FromMilliseconds(200),
            SessionIdleEviction = eviction
        };
        return new SessionManager(() => http, options);
    }

    [Fact]
    public async Task GetOrCreate_CachesSession()
    {
        CountingHttpClient http = new();
        using SessionManager manager = Create(http);
        string first = await manager.GetOrCreateSessionAsync();
        string second = await manager.GetOrCreateSessionAsync();
        Assert.Equal(first, second);
        Assert.Equal(1, http.Calls);
    }

    private static async Task<string[]> RaceSessionRequestsAsync(CountingHttpClient http, int count, Func<Task<string>> request)
    {
        TaskCompletionSource start = new(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource respond = new(TaskCreationOptions.RunContinuationsAsynchronously);
        http.ResponseGate = respond.Task;
        int remaining = count;

        async Task<string> CallerAsync()
        {
            await start.Task.ConfigureAwait(false);
            Task<string> pending;
            try
            {
                pending = request();
                Assert.False(pending.IsCompleted);
            }
            finally
            {
                // Keep the HTTP response pending until every caller has joined, without blocking any worker.
                if (Interlocked.Decrement(ref remaining) == 0)
                {
                    respond.SetResult();
                }
            }
            return await pending;
        }

        Task<string>[] callers = Enumerable.Range(0, count).Select(_ => CallerAsync()).ToArray();
        start.SetResult();
        return await Task.WhenAll(callers);
    }

    [Fact]
    public async Task GetOrCreate_SingleFlight_UnderContention()
    {
        CountingHttpClient http = new();
        using SessionManager manager = Create(http);
        string[] results = await RaceSessionRequestsAsync(http, 100, () => manager.GetOrCreateSessionAsync());
        Assert.Single(results.Distinct());
        Assert.Equal(1, http.Calls);
    }

    [Fact]
    public async Task InvalidateSession_CAS_NoOpsWhenObservedIdIsStale()
    {
        CountingHttpClient http = new();
        using SessionManager manager = Create(http);
        string first = await manager.GetOrCreateSessionAsync();
        // First invalidation with the current id clears it; a new session gets created.
        manager.InvalidateSession(SwarmSessionKeys.Default, first);
        string second = await manager.GetOrCreateSessionAsync();
        Assert.NotEqual(first, second);
        // Stale invalidations (still quoting the FIRST id) must not discard the replacement.
        for (int i = 0; i < 50; i++)
        {
            manager.InvalidateSession(SwarmSessionKeys.Default, first);
        }
        string third = await manager.GetOrCreateSessionAsync();
        Assert.Equal(second, third);
        Assert.Equal(2, http.Calls);
    }

    [Fact]
    public async Task InvalidationStampede_ConvergesOnOneNewSession()
    {
        CountingHttpClient http = new();
        using SessionManager manager = Create(http);
        string stale = await manager.GetOrCreateSessionAsync();
        string[] results = await RaceSessionRequestsAsync(http, 50, () => manager.RefreshSessionAsync(SwarmSessionKeys.Default, stale));
        Assert.Single(results.Distinct());
        Assert.NotEqual(stale, results[0]);
        // Exactly 2 GetNewSession calls total: the original + one shared replacement.
        Assert.Equal(2, http.Calls);
    }

    [Fact]
    public async Task FailureBackoff_FailsFastWithoutHammeringServer()
    {
        CountingHttpClient http = new() { Fail = true };
        using SessionManager manager = Create(http, backoff: TimeSpan.FromMinutes(5));
        await Assert.ThrowsAsync<SwarmSessionException>(() => manager.GetOrCreateSessionAsync());
        int callsAfterFirst = http.Calls;
        // Subsequent callers inside the backoff window fail fast with the cached error — no new calls.
        for (int i = 0; i < 20; i++)
        {
            await Assert.ThrowsAsync<SwarmSessionException>(() => manager.GetOrCreateSessionAsync());
        }
        Assert.Equal(callsAfterFirst, http.Calls);
    }

    [Fact]
    public async Task FailureBackoff_RecoversAfterWindow()
    {
        CountingHttpClient http = new() { Fail = true };
        using SessionManager manager = Create(http, backoff: TimeSpan.FromMilliseconds(50));
        await Assert.ThrowsAsync<SwarmSessionException>(() => manager.GetOrCreateSessionAsync());
        http.Fail = false;
        await Task.Delay(100);
        string session = await manager.GetOrCreateSessionAsync();
        Assert.False(string.IsNullOrEmpty(session));
    }

    [Fact]
    public async Task Keys_AreIsolated()
    {
        CountingHttpClient http = new();
        using SessionManager manager = Create(http);
        string userA = await manager.GetOrCreateSessionAsync("user-a");
        string userB = await manager.GetOrCreateSessionAsync("user-b");
        Assert.NotEqual(userA, userB);
        // Invalidating A must not touch B.
        manager.InvalidateSession("user-a", userA);
        Assert.Null(manager.GetCachedSession("user-a"));
        Assert.Equal(userB, manager.GetCachedSession("user-b")?.SessionId);
    }

    [Fact]
    public async Task GetCachedSession_ExposesServerMetadata()
    {
        CountingHttpClient http = new();
        using SessionManager manager = Create(http);
        await manager.GetOrCreateSessionAsync();
        SwarmSessionInfo? info = manager.GetCachedSession();
        Assert.NotNull(info);
        Assert.Equal("local", info!.UserId);
        Assert.Equal("1.0-test", info.ServerVersion);
        Assert.Equal("srv-test", info.ServerId);
    }

    [Fact]
    public async Task Dispose_MakesFurtherUseThrow()
    {
        CountingHttpClient http = new();
        SessionManager manager = Create(http);
        await manager.GetOrCreateSessionAsync();
        manager.Dispose();
        await Assert.ThrowsAsync<ObjectDisposedException>(() => manager.GetOrCreateSessionAsync());
    }

    [Fact]
    public async Task ASessionCreationPastItsTimeoutFailsForEveryWaiter()
    {
        CountingHttpClient http = new() { Latency = TimeSpan.FromMinutes(5) };
        using SessionManager manager = new(() => http, new SwarmClientOptions { SessionCreateTimeout = TimeSpan.FromMilliseconds(50) });
        Task<string> first = manager.GetOrCreateSessionAsync("k");
        Task<string> second = manager.GetOrCreateSessionAsync("k");
        SwarmSessionException failure = await Assert.ThrowsAsync<SwarmSessionException>(() => first.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.IsType<TimeoutException>(failure.InnerException);
        await Assert.ThrowsAsync<SwarmSessionException>(() => second.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal(1, http.Calls);
    }

    [Fact]
    public async Task OneCallerCancellingNeverEndsTheSharedCreation()
    {
        CountingHttpClient http = new() { Latency = TimeSpan.FromMilliseconds(200) };
        using SessionManager manager = new(() => http, new SwarmClientOptions { SessionCreateTimeout = TimeSpan.FromSeconds(5) });
        using CancellationTokenSource impatient = new(TimeSpan.FromMilliseconds(20));
        Task<string> cancelled = manager.GetOrCreateSessionAsync("k", impatient.Token);
        Task<string> patient = manager.GetOrCreateSessionAsync("k");
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cancelled);
        Assert.Equal("session-1", await patient.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task DisposingEndsACreationInFlight()
    {
        CountingHttpClient http = new() { Latency = TimeSpan.FromMinutes(5) };
        SessionManager manager = new(() => http, new SwarmClientOptions());
        Task<string> waiting = manager.GetOrCreateSessionAsync("k");
        manager.Dispose();
        await Assert.ThrowsAsync<SwarmSessionException>(() => waiting.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task EverySessionFailureIsNotInvoked()
    {
        CountingHttpClient http = new() { Fail = true };
        using SessionManager manager = Create(http);
        SwarmSessionException failure = await Assert.ThrowsAsync<SwarmSessionException>(() => manager.GetOrCreateSessionAsync("k"));
        Assert.Equal(SwarmSendPhase.NotInvoked, failure.SendPhase);
    }

    [Fact]
    public async Task DisposingFromManyThreadsAtOnceNeverThrows()
    {
        CountingHttpClient http = new() { Latency = TimeSpan.FromMinutes(5) };
        SessionManager manager = new(() => http, new SwarmClientOptions());
        Task<string> waiting = manager.GetOrCreateSessionAsync("k");
        await Task.WhenAll(Enumerable.Range(0, 16).Select(_ => Task.Run(manager.Dispose)));
        SwarmSessionException failure = await Assert.ThrowsAsync<SwarmSessionException>(() => waiting.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Contains("disposed", failure.Message);
    }
}
