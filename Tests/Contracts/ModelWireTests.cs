using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using SwarmUI.ApiClient.Contracts.Requests;
using SwarmUI.ApiClient.Contracts.Responses;
using Xunit;

namespace SwarmUI.ApiClient.Tests.Contracts;

public class ModelWireTests
{
    [Fact]
    public void ModelResponseKeepsSwarmValuesSeparateFromVendorMetadata()
    {
        ModelInfo model = JsonConvert.DeserializeObject<ModelInfo>("""
            {"special_format":"","is_negative_embedding":false,"modelspec.special_format":"old",
             "modelspec.is_negative_embedding":"true","vendor":{"items":[null,1]}}
            """)!;
        Assert.Equal("", model.SpecialFormat);
        Assert.False(model.IsNegativeEmbedding);
        Assert.Equal("", model.LoraDefaultWeight);
        JObject wire = JObject.FromObject(model);
        Assert.Equal("old", (string?)wire["modelspec.special_format"]);
        Assert.Equal("true", (string?)wire["modelspec.is_negative_embedding"]);
        Assert.True(JToken.DeepEquals(JArray.Parse("[null,1]"), wire["vendor"]!["items"]));
    }

    [Fact]
    public void EditKeepsExplicitClearsAndSwarmNames()
    {
        JObject wire = JObject.FromObject(new EditModelMetadataRequest { Model = "file", TriggerPhrase = "", IsNegativeEmbedding = false });
        Assert.Equal("", (string?)wire["trigger_phrase"]);
        Assert.False((bool)wire["is_negative_embedding"]!);
        Assert.DoesNotContain("modelspec.", wire.ToString());
    }
}
