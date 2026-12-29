using Newtonsoft.Json;

namespace SwarmUI.ApiClient.Extensions.LLMAssistant.Contracts;

/// <summary>A positive LocalLimit requests a page of local models.</summary>
public sealed class LLMModelsRequest
{
    [JsonProperty("localLimit")]
    public int LocalLimit { get; set; }

    [JsonProperty("localOffset")]
    public int LocalOffset { get; set; }

    [JsonProperty("search")]
    public string Search { get; set; } = string.Empty;

    [JsonProperty("selected")]
    public string Selected { get; set; } = string.Empty;

    [JsonProperty("compare")]
    public string Compare { get; set; } = string.Empty;

    [JsonProperty("localOnly")]
    public bool LocalOnly { get; set; }

    [JsonProperty("refresh")]
    public bool Refresh { get; set; }
}
