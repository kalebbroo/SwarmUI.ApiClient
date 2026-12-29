using Newtonsoft.Json.Linq;

namespace SwarmUI.ApiClient;

internal static class RoutePayload
{
    // JObject parameters bind to the entire request. Named arguments still belong at the top level.
    public static JObject Build(JObject? raw, object arguments)
    {
        JObject payload = raw is null ? new JObject() : (JObject)raw.DeepClone();
        foreach (JProperty field in JObject.FromObject(arguments).Properties())
        {
            if (field.Value.Type != JTokenType.Null)
            {
                payload[field.Name] = field.Value;
            }
        }
        return payload;
    }
}
