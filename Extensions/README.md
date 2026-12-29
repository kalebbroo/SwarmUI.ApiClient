# SwarmUI Extension Endpoints

Everything in this folder targets a **SwarmUI server extension**, not the stock SwarmUI API.

Stock SwarmUI endpoints live in `Endpoints/` and are exposed directly on `ISwarmClient`
(`client.Models`, `client.Generation`, ...). Extension endpoints live here and are exposed under
`ISwarmClient.Extensions` (`client.Extensions.MagicPrompt`, ...), so an extension dependency is
visible in the folder tree, the namespace, and the call site.

## Supported extensions

| Extension | Folder | Accessed via | Repository |
| --- | --- | --- | --- |
| AudioLab | `AudioLab/` | `client.Extensions.AudioLab` | https://github.com/HartsyAI/SwarmUI-AudioLab |
| LLM Assistant | `LLMAssistant/` | `client.Extensions.LLMAssistant` | https://github.com/HartsyAI/SwarmUI-LLMAssistant |
| MagicPrompt | `MagicPrompt/` | `client.Extensions.MagicPrompt` | https://github.com/HartsyAI/SwarmUI-MagicPromptExtension |
| API Backends | `APIBackends/` | `client.Extensions.APIBackends` | https://github.com/HartsyAI/SwarmUI-API-Backends |
| HartsyInference Backend | `HartsyInference/` | `client.Extensions.HartsyInference` | https://github.com/HartsyAI/SwarmUI-HartsyInference-Backend |
| ThreeD | `ThreeD/` | `client.Extensions.ThreeD` | https://github.com/HartsyAI/SwarmUI-ThreeD |
| Cloud backends | `CloudBackends/` | `client.Extensions.CloudBackends` | https://github.com/HartsyAI/SwarmUI-CloudBackends |
| Model browser | `ModelBrowser/` | `client.Extensions.ModelBrowser` | https://github.com/HartsyAI/SwarmUI-ModelBrowser |
| Workspaces | `Workspaces/` | `client.Extensions.Workspaces` | https://github.com/HartsyAI/SwarmUI-Workspaces |

The exact endpoint names each extension adds are listed in its `ExtensionInfo`, and are reported at
runtime through `client.Extensions.All`.

MagicPrompt is retained for legacy installations. For prompt enhancement on current installations use
`client.Extensions.LLMAssistant.RewritePromptAsync`.

## Updating generated routes

`tools/routes.tsv` lists the additional routes by audited server revision. Keep scalar argument names
and defaults aligned with the server. A `JObject` argument supplies the raw request body. Named arguments
take precedence over overlapping fields. Results and stream frames retain provider-defined JSON.
Run `python tools/generate_routes.py` after editing the inventory and `python tools/generate_routes.py --check`
to verify checked-in output. The client build itself does not require Python.

## Where audio and LLM work actually happens

Two of these extensions also register things into stock SwarmUI, so not every feature is reached
through this folder:

- **AudioLab** registers audio T2I parameters and an audio backend type, so generating audio from a
  prompt runs through `client.Generation` with an audio model selected. Those parameters live on
  `request.Extensions.AudioLab` (`AudioLabGenerationParams`, in `AudioLab/Contracts/AudioLabGenerationParams.cs`)
  and cover every music provider — ACE-Step, Stable Audio, AudioCraft, YuE2, YuE v1, HeartMuLa, MiniMax
  Music 3 — plus every TTS/STT provider's own voice and tuning parameters (all 172 AudioLab registers
  server-side are modeled). `Extensions/AudioLab` covers what the
  generation pipeline does not: direct synthesis and transcription, engine and model management, format
  conversion, time stretch, DAW project storage, and a real-time, phone-call-style voice agent session
  (`client.Extensions.AudioLab.CreateVoiceSession(...)` builds an `AudioLabVoiceSessionClient` -- note
  the returned client's session key is chosen per-call through its own `ConnectAsync`, not inherited
  from whatever session this endpoint was scoped to; direct construction of `AudioLabVoiceSessionClient`
  still works for a caller without a full `ISwarmClient`).
- **API Backends** and **HartsyInference Backend** both register generation parameters and a backend type into
  stock SwarmUI, so generating through them runs on `client.Generation`. Their own endpoints answer the question
  a request cannot: what a given model will actually accept. `APIBackendsListModelCapabilities` reports each API
  backed model's modality, whether it takes an init image and whether it batches;
  `HartsyInferenceGetSupportedArchs` and `HartsyInferenceProbeModel` report which composition features, samplers
  and schedulers an architecture or one specific checkpoint supports. Without them a client guesses and finds out
  from a refusal.
- **LLM Assistant** registers `LLM` as a SwarmUI model type, so listing LLM model *files* works
  through the stock `client.Models` endpoint with the LLM subtype. Use
  `client.Extensions.LLMAssistant.GetModelsAsync` when you need the models a live LLM provider is
  actually serving, which is a different question.

## Layout of an extension folder

```
Extensions/<ExtensionName>/
├── I<ExtensionName>Endpoint.cs     # interface, inherits ISwarmExtensionEndpoint
├── <ExtensionName>Endpoint.cs      # implementation, exposes static ExtensionInfo
└── Contracts/                      # request and response contracts owned by this extension
```

## Adding an extension

1. Create `Extensions/<ExtensionName>/` and put every request/response contract in its `Contracts/`
   subfolder. Extension contracts never go in the top level `Contracts/` folder, which is reserved
   for stock SwarmUI.
2. Declare `I<ExtensionName>Endpoint : ISwarmExtensionEndpoint`.
3. In the implementation, expose a `public static readonly SwarmExtensionInfo ExtensionInfo`
   describing the extension name, repository, and the endpoint names it adds, and return it from
   the `Extension` property.
4. Add a property to `ISwarmExtensions` / `SwarmExtensions` and append `ExtensionInfo` to `All`.
5. Add the extension to the table above.

## Runtime discovery

`client.Extensions.All` returns `SwarmExtensionInfo` for every supported extension, so a host can
log or gate features on extension availability rather than discovering a missing extension through
a failed request.
