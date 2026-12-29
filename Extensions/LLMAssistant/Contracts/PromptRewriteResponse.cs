using Newtonsoft.Json;

namespace SwarmUI.ApiClient.Extensions.LLMAssistant.Contracts;

/// <summary>Inspect both Success and FellBack. A failed model can still return usable Text.</summary>
public sealed class PromptRewriteResponse : LLMAssistantResponse
{
    [JsonProperty("original")]
    public string Original { get; set; } = string.Empty;

    [JsonProperty("text")]
    public string Text { get; set; } = string.Empty;

    [JsonProperty("negative")]
    public string Negative { get; set; } = string.Empty;

    [JsonProperty("rewritten")]
    public bool Rewritten { get; set; }

    [JsonProperty("skipped")]
    public string? Skipped { get; set; }

    [JsonProperty("retried")]
    public bool Retried { get; set; }

    [JsonProperty("fellBack")]
    public bool FellBack { get; set; }

    [JsonProperty("style")]
    public PromptRewriteStyle? Style { get; set; }

    [JsonProperty("via")]
    public string? Via { get; set; }

    [JsonProperty("reason")]
    public string? Reason { get; set; }

    [JsonProperty("model")]
    public string? Model { get; set; }

    [JsonProperty("warnings")]
    public string[] Warnings { get; set; } = [];

    [JsonProperty("usage")]
    public PromptRewriteUsage? Usage { get; set; }
}

public sealed class PromptRewriteStyle
{
    [JsonProperty("id")]
    public string Id { get; set; } = string.Empty;

    [JsonProperty("scope")]
    public string Scope { get; set; } = string.Empty;
}

public sealed class PromptRewriteUsage
{
    [JsonProperty("inputTokens")]
    public long InputTokens { get; set; }

    [JsonProperty("outputTokens")]
    public long OutputTokens { get; set; }
}
