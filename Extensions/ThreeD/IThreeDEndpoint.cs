using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace SwarmUI.ApiClient.Extensions.ThreeD;

/// <summary>RunStep and InstallModel stream JSON frames until the job finishes.</summary>
public interface IThreeDEndpoint : ISwarmExtensionEndpoint
{
    Task<ThreeDCatalog> GetCatalogAsync(CancellationToken cancellationToken = default);
    IAsyncEnumerable<JObject> RunStepAsync(ThreeDStepRequest request, CancellationToken cancellationToken = default);
    Task<ThreeDResult> ImportModelAsync(string mesh, string meshFormat, string? name = null, CancellationToken cancellationToken = default);
    Task<ThreeDResult> ExportAvatarAsync(ThreeDAvatarRequest request, CancellationToken cancellationToken = default);
    Task<ThreeDResult> CancelAsync(string jobId, CancellationToken cancellationToken = default);
    Task<ThreeDResult> ListProjectsAsync(CancellationToken cancellationToken = default);
    Task<ThreeDResult> GetProjectAsync(string id, CancellationToken cancellationToken = default);
    Task<ThreeDResult> UpdateProjectAsync(ThreeDProjectEdit request, CancellationToken cancellationToken = default);
    Task<ThreeDResult> DeleteProjectAsync(string id, CancellationToken cancellationToken = default);
    Task<ThreeDResult> SaveDerivedAsync(string id, string image, CancellationToken cancellationToken = default);
    Task<ThreeDResult> FreeMemoryAsync(CancellationToken cancellationToken = default);
    IAsyncEnumerable<JObject> InstallModelAsync(string model, CancellationToken cancellationToken = default);
}
