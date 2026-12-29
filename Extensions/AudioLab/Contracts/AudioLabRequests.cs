using Newtonsoft.Json;

namespace SwarmUI.ApiClient.Extensions.AudioLab.Contracts;

public sealed class LyricsAlignmentRequest
{
    [JsonProperty("audio_data", NullValueHandling = NullValueHandling.Ignore)]
    public string? AudioData { get; set; }

    [JsonProperty("language", NullValueHandling = NullValueHandling.Ignore)]
    public string? Language { get; set; }

    [JsonProperty("lyrics", NullValueHandling = NullValueHandling.Ignore)]
    public string? Lyrics { get; set; }

    [JsonProperty("align_model", NullValueHandling = NullValueHandling.Ignore)]
    public string? AlignModel { get; set; }

    [JsonProperty("align_provider_id", NullValueHandling = NullValueHandling.Ignore)]
    public string? AlignProviderId { get; set; }

    [JsonProperty("stt_model", NullValueHandling = NullValueHandling.Ignore)]
    public string? SttModel { get; set; }

    [JsonProperty("stt_provider_id", NullValueHandling = NullValueHandling.Ignore)]
    public string? SttProviderId { get; set; }
}

public sealed class RawSpeechRequest
{
    [JsonProperty("text", NullValueHandling = NullValueHandling.Ignore)]
    public string? Text { get; set; }

    [JsonProperty("sample_rate", NullValueHandling = NullValueHandling.Ignore)]
    public int? SampleRate { get; set; }

    [JsonProperty("provider_id", NullValueHandling = NullValueHandling.Ignore)]
    public string? ProviderId { get; set; }

    [JsonProperty("voice", NullValueHandling = NullValueHandling.Ignore)]
    public string? Voice { get; set; }

    [JsonProperty("language", NullValueHandling = NullValueHandling.Ignore)]
    public string? Language { get; set; }

    [JsonProperty("volume", NullValueHandling = NullValueHandling.Ignore)]
    public double? Volume { get; set; }
}

public sealed class RawSpeechResponse : AudioLabResponse
{
    [JsonProperty("url", NullValueHandling = NullValueHandling.Ignore)]
    public string? Url { get; set; }

    [JsonProperty("sample_rate", NullValueHandling = NullValueHandling.Ignore)]
    public int? SampleRate { get; set; }

    [JsonProperty("channels", NullValueHandling = NullValueHandling.Ignore)]
    public int? Channels { get; set; }

    [JsonProperty("bits_per_sample", NullValueHandling = NullValueHandling.Ignore)]
    public int? BitsPerSample { get; set; }

    [JsonProperty("samples", NullValueHandling = NullValueHandling.Ignore)]
    public long? Samples { get; set; }

    [JsonProperty("duration", NullValueHandling = NullValueHandling.Ignore)]
    public double? Duration { get; set; }
}

public sealed class ScorePlanRequest
{
    [JsonProperty("provider_id", NullValueHandling = NullValueHandling.Ignore)]
    public string? ProviderId { get; set; }

    [JsonProperty("style", NullValueHandling = NullValueHandling.Ignore)]
    public string? Style { get; set; }

    [JsonProperty("lyrics", NullValueHandling = NullValueHandling.Ignore)]
    public string? Lyrics { get; set; }

    [JsonProperty("budget_only", NullValueHandling = NullValueHandling.Ignore)]
    public bool? BudgetOnly { get; set; }

    [JsonProperty("duration", NullValueHandling = NullValueHandling.Ignore)]
    public double? Duration { get; set; }

    [JsonProperty("seed", NullValueHandling = NullValueHandling.Ignore)]
    public long? Seed { get; set; }

    [JsonProperty("cot", NullValueHandling = NullValueHandling.Ignore)]
    public string? Cot { get; set; }

    [JsonProperty("abc", NullValueHandling = NullValueHandling.Ignore)]
    public string? Abc { get; set; }

    [JsonProperty("model", NullValueHandling = NullValueHandling.Ignore)]
    public string? Model { get; set; }

    [JsonProperty("unload_after", NullValueHandling = NullValueHandling.Ignore)]
    public bool? UnloadAfter { get; set; }
}

public sealed class ScoreTranscriptionRequest
{
    [JsonProperty("audio_data", NullValueHandling = NullValueHandling.Ignore)]
    public string? AudioData { get; set; }

    [JsonProperty("provider_id", NullValueHandling = NullValueHandling.Ignore)]
    public string? ProviderId { get; set; }

    [JsonProperty("model", NullValueHandling = NullValueHandling.Ignore)]
    public string? Model { get; set; }

    [JsonProperty("unload_after", NullValueHandling = NullValueHandling.Ignore)]
    public bool? UnloadAfter { get; set; }
}

public sealed class DuplexRecordingRequest
{
    [JsonProperty("user_audio", NullValueHandling = NullValueHandling.Ignore)]
    public string? UserAudio { get; set; }

    [JsonProperty("model", NullValueHandling = NullValueHandling.Ignore)]
    public string? Model { get; set; }

    [JsonProperty("card", NullValueHandling = NullValueHandling.Ignore)]
    public string? Card { get; set; }

    [JsonProperty("reference_audio", NullValueHandling = NullValueHandling.Ignore)]
    public string? ReferenceAudio { get; set; }

    [JsonProperty("guidance", NullValueHandling = NullValueHandling.Ignore)]
    public double? Guidance { get; set; }

    [JsonProperty("temperature", NullValueHandling = NullValueHandling.Ignore)]
    public double? Temperature { get; set; }

    [JsonProperty("top_k", NullValueHandling = NullValueHandling.Ignore)]
    public int? TopK { get; set; }

    [JsonProperty("top_p", NullValueHandling = NullValueHandling.Ignore)]
    public double? TopP { get; set; }

    [JsonProperty("repetition_penalty", NullValueHandling = NullValueHandling.Ignore)]
    public double? RepetitionPenalty { get; set; }

    [JsonProperty("eop_bias", NullValueHandling = NullValueHandling.Ignore)]
    public double? EopBias { get; set; }

    [JsonProperty("speak_first", NullValueHandling = NullValueHandling.Ignore)]
    public bool? SpeakFirst { get; set; }

    [JsonProperty("max_frames", NullValueHandling = NullValueHandling.Ignore)]
    public int? MaxFrames { get; set; }

    [JsonProperty("seed", NullValueHandling = NullValueHandling.Ignore)]
    public long? Seed { get; set; }

    [JsonProperty("tail_seconds", NullValueHandling = NullValueHandling.Ignore)]
    public double? TailSeconds { get; set; }

    [JsonProperty("stereo", NullValueHandling = NullValueHandling.Ignore)]
    public bool? Stereo { get; set; }
}

public sealed class WakeWordConfiguration
{
    [JsonProperty("word", NullValueHandling = NullValueHandling.Ignore)]
    public string? Word { get; set; }

    [JsonProperty("threshold", NullValueHandling = NullValueHandling.Ignore)]
    public float? Threshold { get; set; }

    [JsonProperty("smoothing_window", NullValueHandling = NullValueHandling.Ignore)]
    public int? SmoothingWindow { get; set; }

    [JsonProperty("refractory_seconds", NullValueHandling = NullValueHandling.Ignore)]
    public double? RefractorySeconds { get; set; }

    [JsonProperty("route", NullValueHandling = NullValueHandling.Ignore)]
    public string? Route { get; set; }

    [JsonProperty("required_speaker", NullValueHandling = NullValueHandling.Ignore)]
    public string? RequiredSpeaker { get; set; }
}

public sealed class WakeTrainingRequest
{
    [JsonProperty("phrase", NullValueHandling = NullValueHandling.Ignore)]
    public string? Phrase { get; set; }

    [JsonProperty("voices", NullValueHandling = NullValueHandling.Ignore)]
    public string? Voices { get; set; }

    [JsonProperty("negative_phrases", NullValueHandling = NullValueHandling.Ignore)]
    public string? NegativePhrases { get; set; }

    [JsonProperty("negative_audio", NullValueHandling = NullValueHandling.Ignore)]
    public string? NegativeAudio { get; set; }

    [JsonProperty("epochs", NullValueHandling = NullValueHandling.Ignore)]
    public int? Epochs { get; set; }
}
