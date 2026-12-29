using Hartsy.ModelSpec;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SwarmUI.ApiClient.Contracts.Requests;
using SwarmUI.ApiClient.Contracts.Responses;
using SwarmUI.ApiClient.Extensions;
using Xunit;

namespace SwarmUI.ApiClient.Tests.Contracts;

public class ModelSpecProjectionTests
{
    [Fact]
    public void TypedFactsKeepOpaqueExtensionsAndLeaveTransportAlone()
    {
        ModelInfo model = JsonConvert.DeserializeObject<ModelInfo>("""{"name":"m","modelspec.prompt_format":"json","vendor":{"n":[null,2]},"lora_default_weight":"0.65","modelspec.title":"old","title":"current"}""")!;
        string before = JsonConvert.SerializeObject(model);
        ModelSpecDocument spec = model.ToModelSpec();
        Assert.Equal(PromptFormat.Json, spec.Prompt.Format);
        Assert.Equal(0.65, spec.LoraWeight);
        Assert.Equal("current", spec.GetString(MetadataKeys.Title));
        Assert.Equal(2, (int)JObject.Parse(spec.ToJson())["vendor"]!["n"]![1]!);
        Assert.Equal(before, JsonConvert.SerializeObject(model));
    }

    [Fact]
    public void DeclaredFalseOverridesStaleNegativeEmbeddingButAbsenceKeepsIt()
    {
        ModelInfo absent = JsonConvert.DeserializeObject<ModelInfo>("""{"modelspec.is_negative_embedding":"true"}""")!;
        ModelInfo declared = JsonConvert.DeserializeObject<ModelInfo>("""{"modelspec.is_negative_embedding":"true","is_negative_embedding":false}""")!;
        Assert.Equal("true", absent.ToModelSpec().GetString(MetadataKeys.NegativeEmbedding));
        Assert.Equal("false", declared.ToModelSpec().GetString(MetadataKeys.NegativeEmbedding));
        Assert.False(declared.IsNegativeEmbedding);
        Assert.DoesNotContain("DeclaredNegativeEmbedding", JsonConvert.SerializeObject(declared));
    }

    [Fact]
    public void ExplicitClearsOverrideExtensionsWhileOmittedTransportDefaultsDoNot()
    {
        ModelInfo model = JsonConvert.DeserializeObject<ModelInfo>("""
            {"tags":[],"modelspec.tags":"old","trigger_phrase":"","modelspec.trigger_phrase":"old cue",
             "modelspec.lora_default_weight":"0.8","modelspec.special_format":"format"}
            """)!;
        ModelSpecDocument spec = model.ToModelSpec();
        Assert.Equal("", spec.GetString(MetadataKeys.Tags));
        Assert.Equal("", spec.TriggerPhrase);
        Assert.Equal(0.8, spec.LoraWeight);
        Assert.Equal("format", spec.GetString(MetadataKeys.SpecialFormat));
        model.LoraDefaultWeight = "";
        model.SpecialFormat = "";
        Assert.Null(model.ToModelSpec().LoraWeight);
        Assert.Equal("", model.ToModelSpec().GetString(MetadataKeys.SpecialFormat));
    }

    [Fact]
    public void CacheRoundTripPreservesLegacyOnlyAndExplicitOverrides()
    {
        ModelInfo model = JsonConvert.DeserializeObject<ModelInfo>("""
            {"modelspec.lora_default_weight":"0.8","modelspec.is_negative_embedding":"true","modelspec.hash_sha256":"abc",
             "modelspec.special_format":"format","modelspec.lora_default_confinement":"1"}
            """)!;
        ModelInfo cached = JsonConvert.DeserializeObject<ModelInfo>(JsonConvert.SerializeObject(model))!;
        Assert.Equal(0.8, cached.ToModelSpec().LoraWeight);
        foreach (string key in model.ExtensionData!.Keys)
        {
            Assert.Equal(model.ToModelSpec().GetString(key), cached.ToModelSpec().GetString(key));
        }
        model.IsNegativeEmbedding = false;
        model.LoraDefaultWeight = "";
        cached = JsonConvert.DeserializeObject<ModelInfo>(JsonConvert.SerializeObject(model))!;
        Assert.Equal("false", cached.ToModelSpec().GetString(MetadataKeys.NegativeEmbedding));
        Assert.Null(cached.ToModelSpec().LoraWeight);
    }

    [Fact]
    public void EditPreservesWireNamesAndDoesNotExposePreviews()
    {
        EditModelMetadataRequest edit = new() { TriggerPhrase = "cue", LoraDefaultWeight = "Infinity", StandardWidth = 512, StandardHeight = 768, PreviewImage = "secret-preview" };
        ModelSpecDocument spec = edit.ToModelSpec();
        Assert.Equal("cue", spec.TriggerPhrase);
        Assert.Null(spec.LoraWeight);
        Assert.Equal("512x768", spec.GetString(MetadataKeys.Resolution));
        Assert.DoesNotContain("secret-preview", spec.ToJson());
        Assert.DoesNotContain("modelspec.", JsonConvert.SerializeObject(edit));
    }
}
