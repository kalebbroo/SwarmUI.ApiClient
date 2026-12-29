using Newtonsoft.Json;

namespace SwarmUI.ApiClient.Extensions.LLMAssistant.Contracts;

/// <summary>Image prompt plus optional model, style and canvas overrides for the server rewrite policy.</summary>
public sealed class PromptRewriteRequest
{
    [JsonProperty("prompt")]
    public string Prompt { get; set; } = string.Empty;

    [JsonProperty("imageModel")]
    public string ImageModel { get; set; } = string.Empty;

    [JsonProperty("negative")]
    public string Negative { get; set; } = string.Empty;

    [JsonProperty("rewriteModel")]
    public string RewriteModel { get; set; } = string.Empty;

    [JsonProperty("styleId")]
    public string StyleId { get; set; } = string.Empty;

    [JsonProperty("width")]
    public int Width { get; set; }

    [JsonProperty("height")]
    public int Height { get; set; }

    /// <summary>Skip the rewrite cache by default, as the interactive endpoint does.</summary>
    [JsonProperty("fresh")]
    public bool Fresh { get; set; } = true;
}
