using SwarmUI.ApiClient.Http;

namespace SwarmUI.ApiClient.Extensions.Workspaces;

public partial interface IWorkspacesEndpoint : ISwarmExtensionEndpoint
{
}

public partial class WorkspacesEndpoint(ISwarmHttpClient http, string sessionKey) : IWorkspacesEndpoint
{
    private readonly ISwarmHttpClient _httpClient = http;
    private readonly string _sessionKey = sessionKey;

    public static readonly SwarmExtensionInfo ExtensionInfo = new()
    {
        Name = "Workspaces",
        DisplayName = "Workspaces",
        RepositoryUrl = "https://github.com/HartsyAI/SwarmUI-Workspaces",
        Endpoints = AdditionalRoutes
    };

    public SwarmExtensionInfo Extension => ExtensionInfo;
}
