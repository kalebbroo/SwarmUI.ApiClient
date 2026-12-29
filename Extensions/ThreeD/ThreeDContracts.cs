using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace SwarmUI.ApiClient.Extensions.ThreeD;

public sealed class ThreeDStepRequest
{
    [JsonProperty("recipe", NullValueHandling = NullValueHandling.Ignore)]
    public string? Recipe { get; set; }

    [JsonProperty("level", NullValueHandling = NullValueHandling.Ignore)]
    public string? Level { get; set; }

    [JsonProperty("model", NullValueHandling = NullValueHandling.Ignore)]
    public string? Model { get; set; }

    [JsonProperty("tool", NullValueHandling = NullValueHandling.Ignore)]
    public string? Tool { get; set; }

    [JsonProperty("options", NullValueHandling = NullValueHandling.Ignore)]
    public JObject? Options { get; set; }

    [JsonProperty("settings", NullValueHandling = NullValueHandling.Ignore)]
    public JObject? Settings { get; set; }

    [JsonProperty("advanced", NullValueHandling = NullValueHandling.Ignore)]
    public JObject? Advanced { get; set; }

    [JsonProperty("image", NullValueHandling = NullValueHandling.Ignore)]
    public string? Image { get; set; }

    [JsonProperty("views", NullValueHandling = NullValueHandling.Ignore)]
    public JObject? Views { get; set; }

    [JsonProperty("mesh", NullValueHandling = NullValueHandling.Ignore)]
    public string? Mesh { get; set; }

    [JsonProperty("mesh_format", NullValueHandling = NullValueHandling.Ignore)]
    public string? MeshFormat { get; set; }

    [JsonProperty("project_id", NullValueHandling = NullValueHandling.Ignore)]
    public string? ProjectId { get; set; }

    [JsonProperty("source_step", NullValueHandling = NullValueHandling.Ignore)]
    public int? SourceStep { get; set; }

    [JsonProperty("name", NullValueHandling = NullValueHandling.Ignore)]
    public string? Name { get; set; }

    [JsonProperty("material", NullValueHandling = NullValueHandling.Ignore)]
    public string? Material { get; set; }

    [JsonProperty("files", NullValueHandling = NullValueHandling.Ignore)]
    public JObject? Files { get; set; }

    [JsonProperty("maps", NullValueHandling = NullValueHandling.Ignore)]
    public string[]? Maps { get; set; }

    [JsonProperty("memory", NullValueHandling = NullValueHandling.Ignore)]
    public JToken? Memory { get; set; }

    [JsonProperty("keep_loaded", NullValueHandling = NullValueHandling.Ignore)]
    public bool? KeepLoaded { get; set; }

    [JsonProperty("free_other", NullValueHandling = NullValueHandling.Ignore)]
    public bool? FreeOther { get; set; }

    [JsonProperty("cutout_strength", NullValueHandling = NullValueHandling.Ignore)]
    public int? CutoutStrength { get; set; }
}

public sealed class ThreeDProjectEdit
{
    [JsonProperty("id", NullValueHandling = NullValueHandling.Ignore)]
    public string? Id { get; set; }

    [JsonProperty("name", NullValueHandling = NullValueHandling.Ignore)]
    public string? Name { get; set; }

    [JsonProperty("starred", NullValueHandling = NullValueHandling.Ignore)]
    public bool? Starred { get; set; }

    /// <summary>Leave unset to preserve the scene. Send JValue.CreateNull() to clear it.</summary>
    [JsonProperty("scene", NullValueHandling = NullValueHandling.Ignore)]
    public JToken? Scene { get; set; }

    [JsonProperty("material", NullValueHandling = NullValueHandling.Ignore)]
    public JObject? Material { get; set; }
}

public sealed class ThreeDAvatarRequest
{
    [JsonProperty("mesh", NullValueHandling = NullValueHandling.Ignore)]
    public string? Mesh { get; set; }

    [JsonProperty("name", NullValueHandling = NullValueHandling.Ignore)]
    public string? Name { get; set; }

    [JsonProperty("authors", NullValueHandling = NullValueHandling.Ignore)]
    public string[]? Authors { get; set; }

    [JsonProperty("confirmed", NullValueHandling = NullValueHandling.Ignore)]
    public bool? Confirmed { get; set; }

    [JsonProperty("bones", NullValueHandling = NullValueHandling.Ignore)]
    public Dictionary<string, int>? Bones { get; set; }

    [JsonProperty("expressions", NullValueHandling = NullValueHandling.Ignore)]
    public JArray? Expressions { get; set; }
}

public sealed class ThreeDCatalog
{
    [JsonProperty("models", NullValueHandling = NullValueHandling.Ignore)]
    public JArray? Models { get; set; }

    [JsonProperty("recipes", NullValueHandling = NullValueHandling.Ignore)]
    public JArray? Recipes { get; set; }

    [JsonProperty("helpers", NullValueHandling = NullValueHandling.Ignore)]
    public JArray? Helpers { get; set; }

    [JsonProperty("avatar", NullValueHandling = NullValueHandling.Ignore)]
    public JObject? Avatar { get; set; }

    [JsonProperty("models_root", NullValueHandling = NullValueHandling.Ignore)]
    public string? ModelsRoot { get; set; }

    [JsonProperty("models_folder", NullValueHandling = NullValueHandling.Ignore)]
    public string? ModelsFolder { get; set; }

    [JsonProperty("can_install", NullValueHandling = NullValueHandling.Ignore)]
    public bool? CanInstall { get; set; }

    [JsonProperty("busy", NullValueHandling = NullValueHandling.Ignore)]
    public bool? Busy { get; set; }
}

public sealed class ThreeDResult
{
    [JsonProperty("success", NullValueHandling = NullValueHandling.Ignore)]
    public bool? Success { get; set; }

    [JsonProperty("project", NullValueHandling = NullValueHandling.Ignore)]
    public JObject? Project { get; set; }

    [JsonProperty("projects", NullValueHandling = NullValueHandling.Ignore)]
    public JArray? Projects { get; set; }

    [JsonProperty("vrm", NullValueHandling = NullValueHandling.Ignore)]
    public string? Vrm { get; set; }

    [JsonProperty("freed", NullValueHandling = NullValueHandling.Ignore)]
    public JToken? Freed { get; set; }
}
