using SwarmUI.ApiClient.Http;

namespace SwarmUI.ApiClient.Extensions.ModelBrowser;

public partial interface IModelBrowserEndpoint : ISwarmExtensionEndpoint
{
}

public partial class ModelBrowserEndpoint(ISwarmHttpClient http, string sessionKey) : IModelBrowserEndpoint
{
    private readonly ISwarmHttpClient _httpClient = http;
    private readonly string _sessionKey = sessionKey;

    public static readonly SwarmExtensionInfo ExtensionInfo = new()
    {
        Name = "ModelBrowser",
        DisplayName = "ModelBrowser",
        RepositoryUrl = "https://github.com/HartsyAI/SwarmUI-ModelBrowser",
        Endpoints = AdditionalRoutes
    };

    public SwarmExtensionInfo Extension => ExtensionInfo;
}
