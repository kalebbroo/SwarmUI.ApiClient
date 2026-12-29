using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using SwarmUI.ApiClient.Extensions;
using SwarmUI.ApiClient.Extensions.AudioLab;
using SwarmUI.ApiClient.Extensions.AudioLab.Contracts;
using Xunit;

namespace SwarmUI.ApiClient.Tests.Extensions.AudioLab
{
    /// <summary>Unit tests for <see cref="AudioLabEndpoint"/> covering payload shaping, validation, and streamed install frames.</summary>
    public class AudioLabEndpointTests
    {
        /// <summary>Builds an endpoint over recording doubles.</summary>
        private static AudioLabEndpoint CreateEndpoint(RecordingExtensionHttpClient httpClient, RecordingExtensionWebSocketClient webSocketClient)
        {
            return new AudioLabEndpoint(httpClient, webSocketClient, SwarmUI.ApiClient.Sessions.SwarmSessionKeys.Default, logger: null);
        }

        [Fact]
        public async Task CurrentFieldsAndRoutesMatchAudioLab()
        {
            RecordingExtensionHttpClient http = new() { ResponseToReturn = new JObject { ["success"] = true, ["sample_rate"] = 16000, ["url"] = "Audio/tts/test" } };
            AudioLabEndpoint endpoint = CreateEndpoint(http, new RecordingExtensionWebSocketClient());
            Assert.Equal(32, endpoint.Extension.Endpoints.Count);
            Assert.DoesNotContain("ProcessWorkflow", endpoint.Extension.Endpoints);
            RawSpeechResponse reply = await endpoint.SpeakRawAsync(new() { Text = "test", SampleRate = 16000 });
            Assert.Equal("AudioLabSpeakRaw", http.LastEndpoint);
            Assert.Equal(16000, reply.SampleRate);
            Assert.Equal("Audio/tts/test", reply.Url);
            await endpoint.WakeConfigureWordAsync(new() { Word = "hey", SmoothingWindow = 2 });
            Assert.Equal(2, (int)http.LastPayload!["smoothing_window"]!);
            Assert.Null(http.LastPayload["threshold"]);
            await endpoint.TranscribeAudioAsync(new() { AudioData = "AAAA", Model = "fast", WordTimestamps = false });
            Assert.False((bool)http.LastPayload!["word_timestamps"]!);
            Assert.Equal("fast", (string?)http.LastPayload["model"]);
        }

        [Fact]
        public async Task TrainingUsesWebSocketWithServerDefaults()
        {
            RecordingExtensionWebSocketClient socket = new() { FramesToReturn = [new JObject { ["done"] = true }] };
            AudioLabEndpoint endpoint = CreateEndpoint(new RecordingExtensionHttpClient(), socket);
            await foreach (JObject frame in endpoint.StreamWakeTrainWordAsync(new() { Phrase = "alpha" }))
            {
                Assert.True((bool)frame["done"]!);
            }
            Assert.Equal("AudioLabWakeTrainWord", socket.LastEndpoint);
            Assert.Equal("alpha", (string?)socket.LastPayload!["phrase"]);
            Assert.Null(socket.LastPayload["epochs"]);
        }

        [Fact]
        public async Task SynthesizeSpeechAsync_MapsRequestToExpectedPayload()
        {
            RecordingExtensionHttpClient httpClient = new RecordingExtensionHttpClient
            {
                ResponseToReturn = new JObject
                {
                    ["success"] = true,
                    ["audio_data"] = "QUJD",
                    ["duration"] = 1.5
                }
            };
            AudioLabEndpoint endpoint = CreateEndpoint(httpClient, new RecordingExtensionWebSocketClient());

            TextToSpeechRequest request = new TextToSpeechRequest
            {
                Text = "hello world",
                Voice = "af_heart",
                Language = "en-US",
                Volume = 0.5f,
                ProviderId = "kokoro",
                ReferenceAudio = "UkVG",
                ReferenceText = "reference transcript",
                Options = new TextToSpeechOptions { Speed = 1.25f, Pitch = 0.9f, Format = "mp3" }
            };

            TextToSpeechResponse response = await endpoint.SynthesizeSpeechAsync(request, CancellationToken.None).ConfigureAwait(false);

            Assert.Equal("ProcessTTS", httpClient.LastEndpoint);
            Assert.NotNull(httpClient.LastPayload);
            Assert.Equal("hello world", httpClient.LastPayload!["text"]?.ToString());
            Assert.Equal("af_heart", httpClient.LastPayload!["voice"]?.ToString());
            Assert.Equal("kokoro", httpClient.LastPayload!["provider_id"]?.ToString());
            Assert.Equal("UkVG", httpClient.LastPayload!["reference_audio"]?.ToString());
            Assert.Equal("reference transcript", httpClient.LastPayload!["ref_text"]?.ToString());
            Assert.Equal("mp3", httpClient.LastPayload!["options"]?["format"]?.ToString());
            Assert.Equal(1.25f, httpClient.LastPayload!["options"]?["speed"]?.ToObject<float>());
            Assert.True(response.Success);
            Assert.Equal("QUJD", response.AudioData);
            Assert.Equal(1.5, response.Duration);
        }

        [Fact]
        public async Task SynthesizeSpeechAsync_OmitsProviderWhenUnset()
        {
            RecordingExtensionHttpClient httpClient = new RecordingExtensionHttpClient();
            AudioLabEndpoint endpoint = CreateEndpoint(httpClient, new RecordingExtensionWebSocketClient());

            await endpoint.SynthesizeSpeechAsync(new TextToSpeechRequest { Text = "hi" }, CancellationToken.None).ConfigureAwait(false);

            Assert.NotNull(httpClient.LastPayload);
            Assert.Null(httpClient.LastPayload!["provider_id"]);
            Assert.Null(httpClient.LastPayload!["reference_audio"]);
        }

        [Fact]
        public async Task TranscribeAudioAsync_MapsRequestToExpectedPayload()
        {
            RecordingExtensionHttpClient httpClient = new RecordingExtensionHttpClient
            {
                ResponseToReturn = new JObject
                {
                    ["success"] = true,
                    ["transcription"] = "spoken words",
                    ["duration"] = 1.8,
                    ["words"] = new JArray(new JObject { ["word"] = "spoken", ["start"] = 0.1, ["end"] = 0.5, ["score"] = 1 }),
                    ["confidence"] = 0.92
                }
            };
            AudioLabEndpoint endpoint = CreateEndpoint(httpClient, new RecordingExtensionWebSocketClient());

            SpeechToTextResponse response = await endpoint.TranscribeAudioAsync(new SpeechToTextRequest
            {
                AudioData = "QUJD",
                Language = "en",
                ProviderId = "whisper"
            }, CancellationToken.None).ConfigureAwait(false);

            Assert.Equal("ProcessSTT", httpClient.LastEndpoint);
            Assert.Equal("QUJD", httpClient.LastPayload!["audio_data"]?.ToString());
            Assert.Equal("whisper", httpClient.LastPayload!["provider_id"]?.ToString());
            Assert.Equal("spoken words", response.Transcription);
            Assert.Equal(0.92f, response.Confidence);
            Assert.Equal(1.8, response.Duration);
            SpeechWord word = Assert.Single(response.Words);
            Assert.Equal("spoken", word.Word);
            Assert.Equal(0.1, word.Start);
            Assert.Equal(0.5, word.End);
            Assert.Equal(1, (int)word.AdditionalData!["score"]);
        }

        [Fact]
        public async Task ProcessAudioAsync_ForwardsProviderArgumentsAndCapturesUnknownFields()
        {
            RecordingExtensionHttpClient httpClient = new RecordingExtensionHttpClient
            {
                ResponseToReturn = new JObject
                {
                    ["success"] = true,
                    ["audio_data"] = "T1VU",
                    ["stems"] = new JArray("vocals", "drums")
                }
            };
            AudioLabEndpoint endpoint = CreateEndpoint(httpClient, new RecordingExtensionWebSocketClient());

            AudioProcessResponse response = await endpoint.ProcessAudioAsync(new AudioProcessRequest
            {
                ProviderId = "demucs",
                Arguments = new Dictionary<string, object> { { "overlap", 0.25 } }
            }, CancellationToken.None).ConfigureAwait(false);

            Assert.Equal("ProcessAudio", httpClient.LastEndpoint);
            Assert.Equal("demucs", httpClient.LastPayload!["provider_id"]?.ToString());
            Assert.Equal(0.25, httpClient.LastPayload!["args"]?["overlap"]?.ToObject<double>());
            Assert.Equal("T1VU", response.AudioData);
            Assert.True(response.AdditionalData.ContainsKey("stems"));
        }

        [Fact]
        public async Task TimeStretchAsync_RejectsRateOutsideServerRange()
        {
            AudioLabEndpoint endpoint = CreateEndpoint(new RecordingExtensionHttpClient(), new RecordingExtensionWebSocketClient());

            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(async () =>
            {
#pragma warning disable CS0618 // Verify older AudioLab servers.
                await endpoint.TimeStretchAsync(new AudioTimeStretchRequest { AudioData = "QUJD", Rate = 8.0 }, CancellationToken.None).ConfigureAwait(false);
#pragma warning restore CS0618
            }).ConfigureAwait(false);
        }

        [Fact]
        public async Task UninstallEngineAsync_IncludesModelIdOnlyWhenSupplied()
        {
            RecordingExtensionHttpClient httpClient = new RecordingExtensionHttpClient();
            AudioLabEndpoint endpoint = CreateEndpoint(httpClient, new RecordingExtensionWebSocketClient());

            await endpoint.UninstallEngineAsync("kokoro", deleteWeights: true, modelId: null, CancellationToken.None).ConfigureAwait(false);

            Assert.Equal("AudioLabUninstallEngine", httpClient.LastEndpoint);
            Assert.Equal("kokoro", httpClient.LastPayload!["provider_id"]?.ToString());
            Assert.True(httpClient.LastPayload!["delete_weights"]?.ToObject<bool>());
            Assert.Null(httpClient.LastPayload!["model_id"]);

            await endpoint.UninstallEngineAsync("kokoro", deleteWeights: false, modelId: "kokoro-v1", CancellationToken.None).ConfigureAwait(false);

            Assert.Equal("kokoro-v1", httpClient.LastPayload!["model_id"]?.ToString());
        }

        [Fact]
        public async Task GetInstallationStatusAsync_PinsTheRealServerShape()
        {
            // Pins the real server shape (AudioAPI/AudioLabAPI.cs's GetInstallationStatus handler): no request
            // body, and a response keyed engine_available/engine_ready/providers -- not the progress/step/
            // completion shape a since-removed GetInstallationProgressAsync wrongly assumed existed on the wire.
            // That method called a "GetInstallationProgress" route the server has never registered (confirmed by
            // grepping AudioLabAPI.cs's RegisterAPICall calls): every call through it would have failed, not
            // just returned mismatched fields. It is gone; this is the one real status/progress endpoint.
            RecordingExtensionHttpClient httpClient = new RecordingExtensionHttpClient
            {
                ResponseToReturn = new JObject
                {
                    ["success"] = true,
                    ["engine_available"] = true,
                    ["engine_ready"] = false,
                    ["providers"] = new JObject { ["kokoro"] = true, ["whisper"] = false }
                }
            };
            AudioLabEndpoint endpoint = CreateEndpoint(httpClient, new RecordingExtensionWebSocketClient());

#pragma warning disable CS0618 // Verify older AudioLab servers.
            AudioInstallationStatusResponse response = await endpoint.GetInstallationStatusAsync(CancellationToken.None).ConfigureAwait(false);
#pragma warning restore CS0618

            Assert.Equal("GetInstallationStatus", httpClient.LastEndpoint);
            Assert.False(httpClient.LastPayload!.HasValues); // no request body
            Assert.True(response.Success);
            Assert.True(response.EngineAvailable);
            Assert.False(response.EngineReady);
            Assert.True(response.Providers["kokoro"]);
            Assert.False(response.Providers["whisper"]);
        }

        [Fact]
        public async Task StreamEngineInstallAsync_ParsesProgressAndTerminalFrames()
        {
            RecordingExtensionWebSocketClient webSocketClient = new RecordingExtensionWebSocketClient
            {
                FramesToReturn =
                [
                    new JObject { ["info"] = "Downloading weights" },
                    new JObject { ["info"] = "kokoro-v1 installed.", ["model_id"] = "kokoro-v1", ["model_done"] = true },
                    new JObject { ["success"] = true, ["provider_id"] = "kokoro", ["message"] = "Kokoro installed successfully!" }
                ]
            };
            AudioLabEndpoint endpoint = CreateEndpoint(new RecordingExtensionHttpClient(), webSocketClient);

            List<AudioEngineInstallUpdate> updates = [];
            await foreach (AudioEngineInstallUpdate update in endpoint.StreamEngineInstallAsync("kokoro", "kokoro-v1", CancellationToken.None))
            {
                updates.Add(update);
            }

            Assert.Equal("AudioLabInstallEngine", webSocketClient.LastEndpoint);
            Assert.Equal("kokoro", webSocketClient.LastPayload!["provider_id"]?.ToString());
            Assert.Equal("kokoro-v1", webSocketClient.LastPayload!["model_id"]?.ToString());
            Assert.Equal(3, updates.Count);
            Assert.Equal("Downloading weights", updates[0].Info);
            Assert.False(updates[0].IsTerminal);
            Assert.True(updates[1].ModelDone);
            Assert.True(updates[2].IsTerminal);
            Assert.True(updates[2].Success);
        }

        [Fact]
        public async Task StreamEngineInstallAsync_OmitsModelIdWhenInstallingDefaultSet()
        {
            RecordingExtensionWebSocketClient webSocketClient = new RecordingExtensionWebSocketClient();
            AudioLabEndpoint endpoint = CreateEndpoint(new RecordingExtensionHttpClient(), webSocketClient);

            await foreach (AudioEngineInstallUpdate _ in endpoint.StreamEngineInstallAsync("kokoro", modelId: null, CancellationToken.None))
            {
            }

            Assert.Null(webSocketClient.LastPayload!["model_id"]);
        }

        [Fact]
        public async Task SaveProjectAsync_MapsNameAndProjectJson()
        {
            RecordingExtensionHttpClient httpClient = new RecordingExtensionHttpClient
            {
                ResponseToReturn = new JObject { ["success"] = true, ["name"] = "my set", ["size"] = 42 }
            };
            AudioLabEndpoint endpoint = CreateEndpoint(httpClient, new RecordingExtensionWebSocketClient());

#pragma warning disable CS0618 // Verify older AudioLab servers.
            DawProjectSaveResponse response = await endpoint.SaveProjectAsync("my set", "{\"tracks\":[]}", CancellationToken.None).ConfigureAwait(false);
#pragma warning restore CS0618

            Assert.Equal("AudioLabSaveProject", httpClient.LastEndpoint);
            Assert.Equal("my set", httpClient.LastPayload!["name"]?.ToString());
            Assert.Equal("{\"tracks\":[]}", httpClient.LastPayload!["project_json"]?.ToString());
            Assert.Equal(42, response.Size);
        }

        [Fact]
        public async Task ErrorEnvelopeIsSurfacedOnTheSharedResponseBase()
        {
            RecordingExtensionHttpClient httpClient = new RecordingExtensionHttpClient
            {
                ResponseToReturn = new JObject
                {
                    ["success"] = false,
                    ["error"] = "No TTS provider available",
                    ["error_code"] = "no_provider"
                }
            };
            AudioLabEndpoint endpoint = CreateEndpoint(httpClient, new RecordingExtensionWebSocketClient());

            TextToSpeechResponse response = await endpoint.SynthesizeSpeechAsync(new TextToSpeechRequest { Text = "hi" }, CancellationToken.None).ConfigureAwait(false);

            Assert.False(response.Success);
            Assert.Equal("No TTS provider available", response.Error);
            Assert.Equal("no_provider", response.ErrorCode);
        }

        [Fact]
        public void Endpoint_ExposesExtensionMetadata()
        {
            ISwarmExtensionEndpoint endpoint = CreateEndpoint(new RecordingExtensionHttpClient(), new RecordingExtensionWebSocketClient());

            Assert.Equal("AudioLab", endpoint.Extension.Name);
            Assert.Contains("ProcessTTS", endpoint.Extension.Endpoints);
            Assert.Contains("AudioLabInstallEngine", endpoint.Extension.Endpoints);
            Assert.Contains("AudioLabVoiceSession", endpoint.Extension.Endpoints);
            Assert.DoesNotContain("GetInstallationProgress", endpoint.Extension.Endpoints);
            Assert.False(string.IsNullOrWhiteSpace(endpoint.Extension.RepositoryUrl));
        }

        #region CreateVoiceSession

        [Fact]
        public void CreateVoiceSession_BuiltThroughOptionsLessConstructor_Throws()
        {
            AudioLabEndpoint endpoint = CreateEndpoint(new RecordingExtensionHttpClient(), new RecordingExtensionWebSocketClient());

            InvalidOperationException ex = Assert.Throws<InvalidOperationException>(() => endpoint.CreateVoiceSession());
            Assert.Contains("SwarmClientOptions", ex.Message);
        }

        [Fact]
        public void CreateVoiceSession_BuiltThroughOptionsConstructor_ReturnsAClient()
        {
            AudioLabEndpoint endpoint = new(
                new RecordingExtensionHttpClient(),
                new RecordingExtensionWebSocketClient(),
                SwarmUI.ApiClient.Sessions.SwarmSessionKeys.Default,
                new SwarmClientOptions { BaseUrl = "http://localhost:7801" },
                new FakeSessionManager());

            AudioLabVoiceSessionClient client = endpoint.CreateVoiceSession();

            Assert.NotNull(client);
        }

        #endregion
    }
}
