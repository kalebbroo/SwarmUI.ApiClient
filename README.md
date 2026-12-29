# SwarmUI API Client Library

**Professional C# client library for SwarmUI API**

🚧 **[Beta releases on NuGet](https://www.nuget.org/packages/SwarmUI.ApiClient)** 🚧

SwarmUI.ApiClient is a strongly-typed C# wrapper around the SwarmUI API, providing first-class support for text-to-image generation, model management, presets, user data, backends, and admin operations. The core implementation is in place and covered by unit tests; the API surface may still evolve before a 1.0.0 stable release.

Additional stock and bundled routes are available through `client.Server`. Scalar arguments follow the server
signature. Dynamic bodies and results use JObject. The route inventory and regeneration instructions are in
[the extension guide](Extensions/README.md#updating-generated-routes).

Use configured Swarm tokens for application authentication. Interactive Login and Logout require a dedicated
standalone client with EnableInteractiveLogin enabled. Its cookie applies to the whole HTTP client. Use one
client per account, complete login before issuing requests and dispose it after logout. Do not share it across
users. ForSession, factory-managed HTTP handlers and configured Swarm cookies are incompatible with this mode.

## Project Structure

Stock SwarmUI and SwarmUI *extensions* are deliberately kept in separate trees. Anything under
`Endpoints/` works against a vanilla SwarmUI server; anything under `Extensions/` requires a
specific extension to be installed on that server.

```
SwarmUI.ApiClient/
├── SwarmClient.cs                 # Main client class
├── ISwarmClient.cs                # Main client interface
├── SwarmClientOptions.cs          # Configuration options
├── SwarmClientServiceCollectionExtensions.cs   # AddSwarmClient DI registration
│
├── Sessions/                      # Session management
│   ├── ISessionManager.cs
│   └── SessionManager.cs
│
├── Http/                          # HTTP communication
│   ├── ISwarmHttpClient.cs
│   └── SwarmHttpClient.cs
│
├── WebSockets/                    # WebSocket streaming
│   ├── ISwarmWebSocketClient.cs
│   └── SwarmWebSocketClient.cs
│
├── Endpoints/                     # Stock SwarmUI API endpoint groups
│   ├── Generation/                # Text-to-image generation
│   ├── Models/                    # Model management
│   ├── Backends/                  # Backend servers
│   ├── Presets/                   # Parameter presets
│   ├── User/                      # User settings
│   └── Admin/                     # Admin operations
│
├── Contracts/                     # Wire contracts for stock SwarmUI endpoints
│   ├── Requests/                  # Request contracts
│   ├── Responses/                 # Response contracts
│   ├── Common/                    # Shared contracts
│   └── Enums/                     # Contract enums
│
├── Exceptions/                    # Custom exceptions
│   ├── SwarmException.cs
│   ├── SwarmSessionException.cs
│   ├── SwarmAuthenticationException.cs
│   └── SwarmWebSocketException.cs
│
└── Extensions/                    # SwarmUI server extensions, one folder per extension
    ├── README.md                  # Supported extension registry
    ├── ISwarmExtensions.cs        # Exposed as ISwarmClient.Extensions
    ├── ISwarmExtensionEndpoint.cs # Implemented by every extension endpoint group
    ├── SwarmExtensionInfo.cs      # Extension metadata for runtime discovery
    ├── AudioLab/                  # AudioLab extension
    │   ├── IAudioLabEndpoint.cs
    │   ├── AudioLabEndpoint.cs
    │   ├── AudioLabVoiceSessionClient.cs # duplex voice session; build one via IAudioLabEndpoint.CreateVoiceSession
    │   └── Contracts/             # Contracts owned by this extension
    ├── LLMAssistant/              # LLM Assistant extension
    │   ├── ILLMAssistantEndpoint.cs
    │   ├── LLMAssistantEndpoint.cs
    │   └── Contracts/
    └── MagicPrompt/               # MagicPrompt extension
        ├── IMagicPromptEndpoint.cs
        ├── MagicPromptEndpoint.cs
        └── Contracts/
```

### Extension endpoints

Extension-backed endpoints are namespaced and accessed separately from the stock API, so a dependency
on a server-side extension is visible in the folder tree, the namespace, and the call site:

```csharp
// Stock SwarmUI - works against any server
ModelListResponse models = await client.Models.ListModelsAsync("Stable-Diffusion");

// SwarmUI-LLMAssistant picks the prompt format for the target image model.
// Replace both example names with models available on your server.
PromptRewriteResponse rewrite = await client.Extensions.LLMAssistant.RewritePromptAsync(new PromptRewriteRequest
{
    Prompt = "A lighthouse at sunrise",
    ImageModel = "ideogram-4.safetensors",
    RewriteModel = "my-chat-model",
    Width = 1024,
    Height = 768
});
if ((rewrite.Success || rewrite.FellBack) && !string.IsNullOrWhiteSpace(rewrite.Text))
{
    if (rewrite.FellBack)
        Console.WriteLine("Using the original wording in the target model's format.");
    Console.WriteLine(rewrite.Text);
}

// Extension - requires SwarmUI-AudioLab installed and an enabled Audio Backend
TextToSpeechResponse speech = await client.Extensions.AudioLab.SynthesizeSpeechAsync(ttsRequest);

// Extension - requires SwarmUI-LLMAssistant installed
await foreach (ChatStreamUpdate update in client.Extensions.LLMAssistant.StreamMessageAsync(chatRequest))
{
    Console.Write(update.Raw["token"]);
}

// Which extensions this client supports
foreach (SwarmExtensionInfo info in client.Extensions.All)
{
    Console.WriteLine($"{info.DisplayName} -> {info.RepositoryUrl}");
}
```

The rewrite types live in `SwarmUI.ApiClient.Extensions.LLMAssistant.Contracts`. A successful response can
also carry an intentional skip reason in `Skipped`. Keep `Text` intact when the target expects JSON.

Selected extensions:

- **AudioLab** -- speech synthesis and transcription, audio engine and model management, format
  conversion, DAW projects, and a real-time voice agent session. Build one with
  `client.Extensions.AudioLab.CreateVoiceSession(...)` -- note it does *not* inherit the session key
  of a scoped client (eg one from `client.ForSession(...)`); pass that explicitly to the returned
  client's own `ConnectAsync`. Constructing `AudioLabVoiceSessionClient` directly still works too, for
  a caller without a full `ISwarmClient` to hand. Its generation parameters (music, TTS/STT) live on
  `request.Extensions.AudioLab` (`AudioLabGenerationParams`).
- **LLM Assistant** -- streaming chat threads, assistants, tools, LLM model management, per-user
  memory, and a stateless voice-turn endpoint for that same voice agent to answer through. Its
  prompt-processing generation parameters (`<llmprompt>` tag handling) live on
  `request.Extensions.LLMAssistant` (`LLMAssistantGenerationParams`).
- **API Backends** -- reports what a given API-backed model (BFL, OpenAI, Ideogram, Google, Grok, and
  fal.ai-fronted providers) will actually accept. Its generation parameters live on
  `request.Extensions.APIBackends` (`APIBackendsGenerationParams`).
- **HartsyInference Backend** -- reports which composition features, samplers, and schedulers an
  architecture or checkpoint supports. Its generation parameters live on
  `request.Extensions.HartsyInference` (`HartsyInferenceGenerationParams`).
- **MagicPrompt** -- `client.Extensions.MagicPrompt.EnhancePromptAsync` requires the separate MagicPrompt extension.

Upgrading from before 0.13.0-beta: extension-registered parameters moved off `GenerationRequest`
itself onto these per-extension groups (a breaking change) -- see the "Breaking changes" section for
0.13.0-beta in [`Docs/CHANGELOG.md`](./Docs/CHANGELOG.md) for the full before/after mapping.

See [`Extensions/README.md`](./Extensions/README.md) for the supported extension registry and the
steps for adding a new one.

## Changelog

This README gives a high level snapshot. For detailed release notes, see:

- [`Docs/CHANGELOG.md`](./Docs/CHANGELOG.md)

Beta highlights:

- **0.14.0-beta:** Model-aware prompt rewriting, ThreeD routes and AudioLab streaming.

- **0.13.0-beta, breaking:** extension-registered `GenerationRequest` parameters (AudioLab,
  API Backends, HartsyInference, LLM Assistant) moved off the core type onto per-extension groups
  under `request.Extensions.<Extension>` -- see the "Breaking changes" section for 0.13.0-beta in
  [`Docs/CHANGELOG.md`](./Docs/CHANGELOG.md) for the full migration map.
- **0.13.0-beta:** `client.Extensions.AudioLab.CreateVoiceSession(...)` reaches AudioLab's real-time
  voice agent session without hand-threading `SwarmClientOptions`/`ISessionManager` yourself.
- Core infrastructure implemented: `SwarmClientOptions`, `SessionManager`, `SwarmHttpClient`, `SwarmWebSocketClient`, and the `SwarmClient` facade.
- Endpoint coverage for generation, models, backends, presets, user, and admin operations, plus the
  server extensions listed above.
- Unit tests in the `SwarmTests` project cover HTTP behavior, sessions, streaming generation, model management, presets, and client wiring.

## Upcoming Features

Planned improvements for future releases include:

- Retry and resilience policies using Polly (configurable via `SwarmClientOptions`).
- Integration tests against a real SwarmUI instance.
- Optional examples project / samples that mirror the docs.
- Potential multi targeting support for additional .NET versions.

## Usage

### Standalone Usage
```csharp
SwarmClientOptions options = new SwarmClientOptions
{
    BaseUrl = "http://localhost:7801"
};
await using SwarmClient client = new SwarmClient(options);
GenerationRequest request = new GenerationRequest
{
    Prompt = "A beautiful sunset over mountains",
    Model = "flux-dev",
    Width = 1024,
    Height = 768
};
await foreach (GenerationUpdate update in client.Generation.StreamGenerationAsync(request))
{
    if (update.Type == "progress")
        Console.WriteLine($"Progress: {update.Progress.CurrentPercent}%");
    else if (update.Type == "image")
        SaveImage(update.Image.Image);   // relative server path OR data: URL — check update.Image.IsDataUrl
    else if (update.Type == "complete")
        Console.WriteLine($"Done. Succeeded: {update.Completion.Succeeded}, images: {update.Completion.ImagesReceived}");
}
```

### Multi-user hosts: per-user sessions

SwarmUI scopes generation queues, status counters, and `InterruptAll` to a *session*. If your app
serves many users through one `ISwarmClient`, route each user through their own session key so one
user's cancel can never kill another user's generation:

```csharp
ISwarmClient userView = swarm.ForSession(appUserId);
await foreach (GenerationUpdate update in userView.Generation.StreamGenerationAsync(request, ct)) { /* ... */ }
// Cancels ONLY this user's generations:
await userView.Generation.InterruptAllAsync();
```

Sessions are pooled, created on demand, and transparently re-acquired if the SwarmUI server
restarts or rejects one — a Swarm restart never requires restarting your app.

### Dependency Injection Usage
```csharp
// Program.cs - AddSwarmClient lives in the Microsoft.Extensions.DependencyInjection
// namespace, so no extra using directive is needed in a typical host.
builder.Services.AddSwarmClient(options =>
{
    options.BaseUrl = builder.Configuration["SwarmBaseUrl"] ?? "http://localhost:7801";
});

// YourService.cs
public class ImageService(ISwarmClient swarm)
{
    public IAsyncEnumerable<GenerationUpdate> GenerateAsync(GenerationRequest request, CancellationToken ct)
    {
        return swarm.Generation.StreamGenerationAsync(request, ct);
    }
}
```

## Contributing

This library follows strict coding guidelines:
- No `var` keyword - always use explicit types
- All public members must have XML documentation
- Follow .NET naming conventions
- Use `ConfigureAwait(false)` in library code

See detailed guidelines in [`Docs/CodingGuidelines.md`](./Docs/CodingGuidelines.md).

## Real-World Usage Examples

The HartsyWeb application uses `SwarmUI.ApiClient` in production for both internal and external APIs. For example, an ASP.NET Core controller can stream generation updates to the client using Server-Sent Events (SSE):

```csharp
[ApiController]
[Route("api/swarm")]
public class GenerateController(ISwarmClient swarmClient) : ControllerBase
{
    [HttpPost("generate")]
    public async Task Generate([FromBody] GenerationRequest request, CancellationToken cancellationToken)
    {
        Response.Headers.Append("Content-Type", "text/event-stream");

        await foreach (GenerationUpdate update in swarmClient.Generation.StreamGenerationAsync(request, cancellationToken))
        {
            // Write SSE event data and flush the response stream here.
        }
    }
}
```

See the HartsyWeb repository for full controller implementations and additional end-to-end examples.

## License

MIT License. See the `LICENSE` file in this folder.

## Links

- SwarmUI: https://github.com/mcmonkeyprojects/SwarmUI
- SwarmUI API Docs: https://github.com/mcmonkeyprojects/SwarmUI/blob/master/docs/API.md
