using System;
using System.Collections.Generic;
using Hartsy.ModelSpec;
using Newtonsoft.Json;
using SwarmUI.ApiClient.Contracts.Requests;
using SwarmUI.ApiClient.Contracts.Responses;

namespace SwarmUI.ApiClient.Extensions;

/// <summary>Read-only projections. The original Swarm DTO retains its transport fields and remains the wire contract.</summary>
public static class ModelSpecExtensions
{
    /// <summary>Read the flat extension fields and prefer Swarm's explicit values where present. Excludes transport-only fields.</summary>
    public static ModelSpecDocument ToModelSpec(this ModelInfo model)
    {
        ArgumentNullException.ThrowIfNull(model);
        Dictionary<string, object?> fields = new(StringComparer.Ordinal);
        if (model.ExtensionData != null)
        {
            foreach ((string key, object? value) in model.ExtensionData)
            {
                fields[key] = value;
            }
        }
        void Set(string key, string? value)
        {
            if (value != null)
            {
                fields[key] = value;
            }
        }
        Set(MetadataKeys.Architecture, model.Architecture);
        Set(MetadataKeys.Title, model.Title);
        Set(MetadataKeys.Author, model.Author);
        Set(MetadataKeys.Date, model.Date);
        Set(MetadataKeys.License, model.License);
        Set(MetadataKeys.Description, model.Description);
        Set(MetadataKeys.UsageHint, model.UsageHint);
        Set(MetadataKeys.TriggerPhrase, model.TriggerPhrase);
        Set(MetadataKeys.PredictionType, model.PredictionType);
        Set(MetadataKeys.Resolution, model.Resolution);
        Set(MetadataKeys.MergedFrom, model.MergedFrom);
        Set(MetadataKeys.LoraDefaultWeight, model.DeclaredLoraDefaultWeight);
        Set(MetadataKeys.LoraDefaultConfinement, model.DeclaredLoraDefaultConfinement);
        Set(MetadataKeys.SpecialFormat, model.DeclaredSpecialFormat);
        Set(MetadataKeys.Sha256, model.DeclaredHashSha256);
        Set(MetadataKeys.Tags, model.Tags == null ? null : string.Join(",", model.Tags));
        if (model.DeclaredNegativeEmbedding is bool negative)
        {
            Set(MetadataKeys.NegativeEmbedding, negative ? "true" : "false");
        }
        return ModelSpecDocument.Parse(JsonConvert.SerializeObject(fields));
    }

    /// <summary>Project editable declarations for inspection. This is not a replacement sidecar or a partial update.</summary>
    public static ModelSpecDocument ToModelSpec(this EditModelMetadataRequest edit)
    {
        ArgumentNullException.ThrowIfNull(edit);
        Dictionary<string, string> fields = new(StringComparer.Ordinal)
        {
            [MetadataKeys.Architecture] = edit.Architecture ?? string.Empty,
            [MetadataKeys.Title] = edit.Title ?? string.Empty,
            [MetadataKeys.Author] = edit.Author ?? string.Empty,
            [MetadataKeys.Date] = edit.Date ?? string.Empty,
            [MetadataKeys.License] = edit.License ?? string.Empty,
            [MetadataKeys.Description] = edit.Description ?? string.Empty,
            [MetadataKeys.UsageHint] = edit.UsageHint ?? string.Empty,
            [MetadataKeys.TriggerPhrase] = edit.TriggerPhrase ?? string.Empty,
            [MetadataKeys.PredictionType] = edit.PredictionType ?? string.Empty,
            [MetadataKeys.Tags] = edit.Tags ?? string.Empty,
            [MetadataKeys.LoraDefaultWeight] = edit.LoraDefaultWeight ?? string.Empty,
            [MetadataKeys.LoraDefaultConfinement] = edit.LoraDefaultConfinement ?? string.Empty,
            [MetadataKeys.NegativeEmbedding] = edit.IsNegativeEmbedding ? "true" : "false"
        };
        if (edit.StandardWidth > 0 && edit.StandardHeight > 0)
        {
            fields[MetadataKeys.Resolution] = FormattableString.Invariant($"{edit.StandardWidth}x{edit.StandardHeight}");
        }
        return ModelSpecDocument.FromHeader(fields);
    }
}
