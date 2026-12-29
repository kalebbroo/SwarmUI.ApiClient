using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using SwarmUI.ApiClient.Http;
using SwarmUI.ApiClient.WebSockets;

namespace SwarmUI.ApiClient.Extensions.ThreeD;

public sealed class ThreeDEndpoint(ISwarmHttpClient http, ISwarmWebSocketClient sockets, string sessionKey) : IThreeDEndpoint
{
    public static readonly SwarmExtensionInfo ExtensionInfo = new()
    {
        Name = "ThreeD",
        DisplayName = "3D",
        RepositoryUrl = "https://github.com/HartsyAI/SwarmUI-ThreeD",
        Endpoints =
        [
            "ThreeDGetCatalog",
            "ThreeDRunStep",
            "ThreeDImportModel",
            "ThreeDExportAvatar",
            "ThreeDCancel",
            "ThreeDListProjects",
            "ThreeDGetProject",
            "ThreeDUpdateProject",
            "ThreeDDeleteProject",
            "ThreeDSaveDerived",
            "ThreeDFreeMemory",
            "ThreeDInstallModel",
        ]
    };

    public SwarmExtensionInfo Extension => ExtensionInfo;

    public Task<ThreeDCatalog> GetCatalogAsync(CancellationToken cancellationToken = default) =>
        http.PostJsonAsync<ThreeDCatalog>("ThreeDGetCatalog", null, sessionKey, cancellationToken);

    public IAsyncEnumerable<JObject> RunStepAsync(ThreeDStepRequest request, CancellationToken cancellationToken = default) =>
        sockets.StreamFramesAsync("ThreeDRunStep", JObject.FromObject(request), sessionKey, cancellationToken);

    public Task<ThreeDResult> ImportModelAsync(string mesh, string meshFormat, string? name = null, CancellationToken cancellationToken = default) =>
        http.PostJsonAsync<ThreeDResult>("ThreeDImportModel", new { mesh, mesh_format = meshFormat, name }, sessionKey, cancellationToken);

    public Task<ThreeDResult> ExportAvatarAsync(ThreeDAvatarRequest request, CancellationToken cancellationToken = default) =>
        http.PostJsonAsync<ThreeDResult>("ThreeDExportAvatar", request, sessionKey, cancellationToken);

    public Task<ThreeDResult> CancelAsync(string jobId, CancellationToken cancellationToken = default) =>
        http.PostJsonAsync<ThreeDResult>("ThreeDCancel", new { job_id = jobId }, sessionKey, cancellationToken);

    public Task<ThreeDResult> ListProjectsAsync(CancellationToken cancellationToken = default) =>
        http.PostJsonAsync<ThreeDResult>("ThreeDListProjects", null, sessionKey, cancellationToken);

    public Task<ThreeDResult> GetProjectAsync(string id, CancellationToken cancellationToken = default) =>
        http.PostJsonAsync<ThreeDResult>("ThreeDGetProject", new { id }, sessionKey, cancellationToken);

    public Task<ThreeDResult> UpdateProjectAsync(ThreeDProjectEdit request, CancellationToken cancellationToken = default) =>
        http.PostJsonAsync<ThreeDResult>("ThreeDUpdateProject", request, sessionKey, cancellationToken);

    public Task<ThreeDResult> DeleteProjectAsync(string id, CancellationToken cancellationToken = default) =>
        http.PostJsonAsync<ThreeDResult>("ThreeDDeleteProject", new { id }, sessionKey, cancellationToken);

    public Task<ThreeDResult> SaveDerivedAsync(string id, string image, CancellationToken cancellationToken = default) =>
        http.PostJsonAsync<ThreeDResult>("ThreeDSaveDerived", new { id, kind = "thumbnail", image }, sessionKey, cancellationToken);

    public Task<ThreeDResult> FreeMemoryAsync(CancellationToken cancellationToken = default) =>
        http.PostJsonAsync<ThreeDResult>("ThreeDFreeMemory", null, sessionKey, cancellationToken);

    public IAsyncEnumerable<JObject> InstallModelAsync(string model, CancellationToken cancellationToken = default) =>
        sockets.StreamFramesAsync("ThreeDInstallModel", new JObject { ["model"] = model }, sessionKey, cancellationToken);
}
