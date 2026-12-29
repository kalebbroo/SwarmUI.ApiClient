namespace SwarmUI.ApiClient.Extensions.LLMAssistant.Contracts;

public sealed class CreateThreadOptions
{
    public string? AssistantId { get; set; }
    public string? Title { get; set; }
    public string? Mode { get; set; }
    public bool RememberChat { get; set; } = true;
    public bool? AutoEnhance { get; set; }
    public string? WorkspaceId { get; set; }
    public string? ProjectId { get; set; }
    public long ExpectedProjectRevision { get; set; }
}
