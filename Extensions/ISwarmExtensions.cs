using SwarmUI.ApiClient.Extensions.Workspaces;
using SwarmUI.ApiClient.Extensions.CloudBackends;
using SwarmUI.ApiClient.Extensions.ModelBrowser;
using SwarmUI.ApiClient.Extensions.ThreeD;
using System.Collections.Generic;
using SwarmUI.ApiClient.Extensions.APIBackends;
using SwarmUI.ApiClient.Extensions.AudioLab;
using SwarmUI.ApiClient.Extensions.HartsyInference;
using SwarmUI.ApiClient.Extensions.LLMAssistant;
using SwarmUI.ApiClient.Extensions.MagicPrompt;

namespace SwarmUI.ApiClient.Extensions;

/// <summary>Groups every endpoint that depends on a SwarmUI server extension, keeping them separated from the stock SwarmUI API exposed directly on <see cref="ISwarmClient"/>.</summary>
/// <remarks>Each property maps to one extension and requires that extension to be installed on the target SwarmUI server. See <c>Extensions/README.md</c> for the supported extension list.</remarks>
public interface ISwarmExtensions
{
    IWorkspacesEndpoint Workspaces { get; }

    ICloudBackendsEndpoint CloudBackends { get; }

    IModelBrowserEndpoint ModelBrowser { get; }

    /// <summary>3D projects, generation and avatar export.</summary>
    IThreeDEndpoint ThreeD { get; }

    /// <summary>Access to the AudioLab extension for speech synthesis, transcription, audio engine management, and DAW projects.</summary>
    IAudioLabEndpoint AudioLab { get; }

    /// <summary>Access to the LLM Assistant extension for chat threads, assistants, tools, and LLM model management.</summary>
    ILLMAssistantEndpoint LLMAssistant { get; }

    /// <summary>Access to the MagicPrompt extension for LLM backed prompt enhancement.</summary>
    IMagicPromptEndpoint MagicPrompt { get; }

    /// <summary>Access to the API-Backends extension for what each API backed model accepts.</summary>
    IAPIBackendsEndpoint APIBackends { get; }

    /// <summary>Access to the HartsyInference backend extension for architecture support, model probing, and backend inspection.</summary>
    IHartsyInferenceEndpoint HartsyInference { get; }

    /// <summary>Metadata for every extension this client supports, for diagnostics and capability reporting.</summary>
    IReadOnlyList<SwarmExtensionInfo> All { get; }
}
