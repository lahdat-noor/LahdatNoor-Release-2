using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Owns the single microphone and session-bound Quran/audio transport. The companion partial files
/// implement prayer PCM and bounded transport recovery. Capture generation, server audio identity,
/// publication identity and prayer transport generation are related but distinct safeguards; raw
/// ASR diagnostics are never canonical Quran display authority.
/// </summary>
public partial class ImamAudioCaptureManager : MonoBehaviour
{
    // Zero-overlap WAV transport over POST; server performs contextual ASR.
    // These values are intentionally forced at runtime so stale Inspector values
    // from the 80 ms WebSocket version cannot silently override the baseline test.
    private const int BaselineSampleRate = 16000;

    // Low-latency POST tuning. The first clip is slightly longer to give the
    // Quran model enough context at speech onset; later clips arrive faster.
    private const float FirstChunkNewAudioSeconds = 1.65f;
    private const float SteadyChunkNewAudioSeconds = 1.10f;
    // Transport has ZERO overlap. Audio context is assembled on the server.
    private const float FirstChunkOverlapSeconds = 0.00f;
    private const float SteadyChunkOverlapSeconds = 0.00f;
    private const float BaselineSpeechPreRollSeconds = 0.25f;
    private const float BaselineSpeechDetectionWindowSeconds = 0.08f;
    private const int BaselineRequiredSpeechWindows = 2;
    private const float BaselineSpeechIgnoreInitialSeconds = 0.15f;


    [Header("Single Server Upload Test")]
    [Header("Chunking Settings")]
    [Tooltip("Amount of new audio included in each chunk.")]
    public float chunkDurationSeconds = 1.10f;

    [Tooltip("Transport overlap is forced to zero. The server manages rolling context.")]
    public float chunkOverlapSeconds = 0f;

    [Header("Speech Start Alignment")]
    [Tooltip("Wait for real voice activity before choosing the first chunk start.")]
    [SerializeField] private bool alignFirstChunkToSpeech = true;

    [Tooltip("RMS level required to treat a short window as speech. Adjust from the Inspector if needed.")]
    [SerializeField] private float speechStartRmsThreshold = 0.003f;

    [Tooltip("Length of each analysis window used to detect the start of speech.")]
    [SerializeField] private float speechDetectionWindowSeconds = 0.08f;

    [Tooltip("Number of consecutive speech windows required before confirming speech start.")]
    [SerializeField] private int requiredConsecutiveSpeechWindows = 2;

    [Tooltip("Audio kept before detected speech so the first Quran word is not cut.")]
    [SerializeField] private float speechPreRollSeconds = 0.25f;

    [Tooltip("Ignore microphone startup noise before searching for the Imam's voice.")]
    [SerializeField] private float speechDetectionIgnoreInitialSeconds = 0.15f;

    [Header("Recording Settings")]
    public int sampleRate = 16000;
    public int maxRecordingSeconds = 60;

    [Tooltip("Maximum time to wait for the microphone to begin recording.")]
    public float microphoneStartTimeoutSeconds = 5f;

    [Header("WAV Playback Test")]
    public AudioSource audioSource;

    [Tooltip("Automatically reload and play the WAV after extraction.")]
    public bool playWavAfterExtraction = false;

    [Tooltip("Stop raw microphone capture before WAV playback.")]
    public bool stopCaptureBeforePlayback = false;

    [Tooltip("Name of the temporary WAV test file.")]
    public string testWavFileName = "imam_test_chunk.wav";

    [Header("Single Server Upload Test")]
    [Tooltip("Hugging Face Space base URL without /upload-audio.")]
    public string serverBaseUrl =
        "https://lahdat-noor-team-lahdat-noor-quran-server.hf.space";

    [Tooltip("Upload one WAV chunk after pressing Test Extract Chunk.")]
    public bool uploadAfterExtraction = true;

    [Tooltip("Maximum time allowed for Whisper processing.")]
    public int uploadTimeoutSeconds = 180;
    [Header("Continuous Chunk Queue")]
    [Tooltip("Enables automatic extraction and sequential uploading.")]
    [SerializeField] private bool enableContinuousQueue = false;

    [Tooltip("How frequently Unity checks whether a complete chunk is ready.")]
    [SerializeField] private float chunkExtractionCheckInterval = 0.1f;

    [Tooltip("Maximum number of chunks allowed to wait in memory.")]
    [SerializeField] private int maximumQueuedChunks = 12;


    [Header("Local WAV Debug Capture")]
    [Tooltip("Save an exact copy of each uploaded WAV chunk in a separate folder per broadcast run. Disable after debugging.")]
    [SerializeField] private bool saveWavChunksForDebug = true;

    // The directory is created when continuous capture starts (once per broadcast run).
    // In the Unity Editor it sits beside this script. The trailing '~' tells Unity
    // not to import every diagnostic WAV into the AssetDatabase.
    private string activeAudioDebugRunDirectory;
    private int savedAudioDebugChunkCount;

    [Header("Sequential Upload Settings")]

    [Tooltip("Maximum number of upload attempts for the current chunk.")]
    [SerializeField] private int maximumUploadRetries = 3;

    [Tooltip("Delay before retrying a failed upload.")]
    [SerializeField] private float retryDelaySeconds = 1f;
    /// <summary>
    /// Represents one independent WAV chunk waiting to be uploaded.
    ///
    /// Every item owns its WAV bytes so later microphone recordings
    /// cannot overwrite or modify an older queued chunk.
    /// </summary>
    private sealed class QueuedAudioChunk
    {
        public int sequenceNumber;
        public int sessionGeneration;
        public byte[] wavBytes;
        public float capturedRealtime;
        // Diagnostic only: precise positions in microphone PCM sample timeline.
        public long startAudioFrame;
        public long endAudioFrame;
    }
    private AudioClip micClip;
    private AudioClip loadedWavClip;


    private bool isResettingServerSession;

    // Issued by /reset-session to ensure packets from an old run are rejected.
    private string activeServerAudioSessionId = "";
    [Header("Phase 1 Quran Publication (opt-in)")]
    public bool useServerQuranPublishing = false;
    private string publishingAudioSessionId = "";
    private string publishingCapability = "";
    private string publishingAuthorization = "";
    private bool serverPublishingRegistered;
    private bool publishingRegistrationAttempted;
    private bool publishingRegistrationCancelled;
    private string publishingBroadcastSessionId = "";
    private string publishingMosqueId = "";
    private Coroutine publishingHeartbeatCoroutine;
    private UnityWebRequest publishingHeartbeatRequest;
    private bool publishingStopPending;
    private bool publishingStopRequested;
    private int publishingStopGeneration;
    private const float PublishingStopTimeoutSeconds = 10f;
    public bool IsServerQuranPublishingStopPending => publishingStopPending;
    private bool publishingStopConfirmed;
    /// <summary>No attempted registration needs teardown; otherwise only an exact stopped ACK confirms it.</summary>
    public bool IsServerQuranPublishingStopConfirmed => !publishingRegistrationAttempted || publishingStopConfirmed;

    [Serializable]
    private class PublishingSessionResponse
    {
        public bool success;
        public string session_id;
        public string broadcast_id;
        public string status;
    }

    [Serializable]
    private class PublishingRegistrationResponse
    {
        public bool success;
        public string session_id;
        public string mosque_id;
        public string broadcast_id;
    }

    // Called after exact database activation. Unified Prayer Context requires confirmed registration;
    // legacy callers retain their existing Unity publication fallback.
    /// <summary>
    /// Requests publication ownership for the exact reset-issued audio session, selected mosque and
    /// Unity-activated broadcast. User-token preflight does not replace server authentication. Existing
    /// cancellation, response-identity checks and bounded retry handling remain authoritative; an
    /// unconfirmed result cannot satisfy the unified prayer-context gate.
    /// </summary>
    public IEnumerator RegisterServerQuranPublishing(string mosque, string broadcastId)
    {
        if (!useServerQuranPublishing || string.IsNullOrEmpty(broadcastId))
        {
            if (useServerQuranPublishing)
                Debug.LogWarning("[QuranSession] Exact activated broadcast ID unavailable; using Unity fallback.");
            yield break;
        }
        publishingAudioSessionId = activeServerAudioSessionId;
        if (string.IsNullOrEmpty(publishingCapability))
        {
            Debug.LogWarning("[QuranSession] Server did not issue reset proof; using Unity fallback.");
            yield break;
        }
        publishingAuthorization = "Bearer " + PlayerPrefs.GetString("access_token", "");
        publishingBroadcastSessionId = broadcastId;
        publishingMosqueId = mosque;
        publishingRegistrationAttempted = true;
        publishingStopConfirmed = false;
        publishingRegistrationCancelled = false;
        serverPublishingRegistered = false;
        string sid = publishingAudioSessionId;
        string capability = publishingCapability;
        string authorization = publishingAuthorization;
        // Reuse the same secret on retry: a lost registration response cannot
        // orphan an inaccessible context or cause a second publishing owner.
        for (int attempt = 0; attempt < 2; attempt++)
        {
            WWWForm form = new WWWForm();
            form.AddField("session_id", sid);
            form.AddField("selected_mosque_id", mosque);
            form.AddField("broadcast_session_id", broadcastId);
            using (UnityWebRequest request = UnityWebRequest.Post(
                serverBaseUrl.Trim().TrimEnd('/') + "/register-broadcast", form))
            {
                request.SetRequestHeader("Authorization", authorization);
                request.SetRequestHeader("X-Quran-Session", capability);
                request.timeout = 20;
                yield return request.SendWebRequest();
                if (publishingRegistrationCancelled || activeServerAudioSessionId != sid)
                {
                    yield return StopServerQuranPublishingRequest(sid, broadcastId, authorization, capability);
                    yield break;
                }
                PublishingRegistrationResponse result = null;
                if (request.result == UnityWebRequest.Result.Success)
                {
                    try { result = JsonUtility.FromJson<PublishingRegistrationResponse>(request.downloadHandler.text); }
                    catch (Exception) { /* Unconfirmed registration keeps Unity fallback. */ }
                }
                if (result != null && result.success && result.session_id == sid &&
                    result.mosque_id == mosque && result.broadcast_id == broadcastId)
                {
                    serverPublishingRegistered = true;
                    CancelPublishingHeartbeat();
                    publishingHeartbeatCoroutine = StartCoroutine(
                        ServerQuranPublishingHeartbeat(sid, broadcastId, authorization, capability));
                    Debug.Log("[QuranSession] Python publishing registered for the exact activated broadcast.");
                    yield break;
                }
                // Log only known backend messages; never echo response bodies or credentials.
                string safeBackendError = request.result == UnityWebRequest.Result.Success
                    ? "REGISTRATION_ACK_UNCONFIRMED" : "BACKEND_ERROR_UNAVAILABLE";
                try
                {
                    string body = request.downloadHandler?.text;
                    if (!string.IsNullOrEmpty(body) && body.Length <= 8192)
                    {
                        var errorToken = Newtonsoft.Json.Linq.JObject.Parse(body)["error"];
                        if (errorToken?.Type == Newtonsoft.Json.Linq.JTokenType.String)
                        {
                            string backendError = (string)errorToken;
                            string[] knownErrors = {
                                "Supabase server configuration unavailable",
                                "Supabase request failed or response invalid",
                                "A real Supabase user access token is required",
                                "Supabase user could not be verified",
                                "Verified access token has no valid expiry bound",
                                "Unity-selected mosque is unavailable",
                                "Selected mosque is not associated with the authenticated Imam",
                                "Selected authenticated broadcast is not active",
                                "Bound broadcast is no longer active",
                                "Server publishing disabled; use Unity fallback",
                                "Stale audio session; reset first",
                                "Exact Unity-activated broadcast ID is required",
                                "A fresh 256-bit-format publishing capability is required",
                                "Registration token expired",
                                "Reset-issued audio-session proof is required",
                                "Audio registration was cancelled; reset required",
                                "Imam, mosque or broadcast publication is busy",
                                "Imam, mosque or broadcast already has an active publisher",
                                "Invalid scoped publishing credentials",
                                "Publishing context cannot be reassigned",
                                "Publishing context ended; reset for a new audio session",
                                "Recognition session already ended",
                                "Stale audio session_id: reset and start a new broadcast"
                            };
                            int upstreamStatus;
                            bool safeUpstreamStatus = backendError.Length == 17
                                && backendError.StartsWith("Supabase HTTP ", StringComparison.Ordinal)
                                && int.TryParse(backendError.Substring(14), System.Globalization.NumberStyles.None,
                                    System.Globalization.CultureInfo.InvariantCulture, out upstreamStatus)
                                && upstreamStatus >= 100 && upstreamStatus <= 599;
                            safeBackendError = Array.IndexOf(knownErrors, backendError) >= 0 || safeUpstreamStatus
                                ? backendError : "UNRECOGNIZED_BACKEND_ERROR";
                        }
                    }
                    else if (!string.IsNullOrEmpty(body)) safeBackendError = "BACKEND_RESPONSE_TOO_LARGE";
                }
                catch (Newtonsoft.Json.JsonException) { safeBackendError = "NON_JSON_BACKEND_RESPONSE"; }
                Debug.LogWarning("[QuranRegistrationDiagnostic] attempt=" + (attempt + 1)
                    + " http=" + request.responseCode + " result=" + request.result
                    + " backendError=" + safeBackendError);
                if (request.result != UnityWebRequest.Result.ConnectionError)
                    break;
            }
        }
        Debug.LogWarning("[QuranSession] Python registration unconfirmed; using Unity fallback. No server publication requested.");
    }

    private void StopServerQuranPublishing()
    {
        publishingRegistrationCancelled = true;
        CancelPublishingHeartbeat();
        if (publishingStopRequested || !publishingRegistrationAttempted || string.IsNullOrEmpty(publishingCapability))
            return;
        publishingStopRequested = true;
        publishingStopPending = true;
        int generation = ++publishingStopGeneration;
        StartCoroutine(StopServerQuranPublishingAndComplete(
            publishingAudioSessionId, publishingBroadcastSessionId, publishingAuthorization,
            publishingCapability, generation));
    }

    private void CancelPublishingHeartbeat()
    {
        if (publishingHeartbeatRequest != null) publishingHeartbeatRequest.Abort();
        if (publishingHeartbeatCoroutine != null) StopCoroutine(publishingHeartbeatCoroutine);
        publishingHeartbeatRequest = null;
        publishingHeartbeatCoroutine = null;
    }

    private IEnumerator ServerQuranPublishingHeartbeat(string sid, string broadcastId, string authorization, string capability)
    {
        while (!publishingRegistrationCancelled && publishingAudioSessionId == sid)
        {
            // Independent of microphone activity, Unity timeScale and the WAV queue.
            yield return new WaitForSecondsRealtime(15f);
            if (publishingRegistrationCancelled || publishingAudioSessionId != sid) yield break;
            WWWForm form = new WWWForm();
            form.AddField("session_id", sid);
            form.AddField("broadcast_session_id", broadcastId);
            using (UnityWebRequest request = UnityWebRequest.Post(
                serverBaseUrl.Trim().TrimEnd('/') + "/heartbeat-broadcast-publication", form))
            {
                publishingHeartbeatRequest = request;
                request.SetRequestHeader("Authorization", authorization);
                request.SetRequestHeader("X-Quran-Session", capability);
                request.timeout = 5;
                yield return request.SendWebRequest();
                publishingHeartbeatRequest = null;
                if (request.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogWarning("[QuranSession] Heartbeat unconfirmed (HTTP " + request.responseCode + "). Lease/hard expiry still apply.");
                    if (request.responseCode == 401 || request.responseCode == 403 ||
                        request.responseCode == 404 || request.responseCode == 409)
                        yield break;
                }
            }
        }
    }

    private bool broadcastAudioDrainPending;
    private int broadcastAudioDrainGeneration = -1;
    private Coroutine broadcastAudioDrainCoroutine;
    public bool LastBroadcastAudioDrainSucceeded { get; private set; }

    /// <summary>
    /// Waits for the existing bounded final audio drain and exposes whether completion was confirmed.
    /// The timeout is a lifecycle safety bound, not permission to fabricate recognition for missing or
    /// unacknowledged audio.
    /// </summary>
    public IEnumerator WaitForBroadcastAudioDrain(float timeoutSeconds)
    {
        int generation = currentSessionGeneration;
        if (broadcastAudioDrainGeneration == generation && !broadcastAudioDrainPending)
            yield break; // Join the completed stop; never repeat finalization.
        if (!broadcastAudioDrainPending)
        {
            LastBroadcastAudioDrainSucceeded = false;
            broadcastAudioDrainGeneration = generation;
            broadcastAudioDrainPending = true;
            broadcastAudioDrainCoroutine = StartCoroutine(DrainBroadcastAudioAndComplete(generation));
        }
        float deadline = Time.realtimeSinceStartup + timeoutSeconds;
        while (broadcastAudioDrainPending && generation == currentSessionGeneration &&
            Time.realtimeSinceStartup < deadline)
            yield return null;
        if (broadcastAudioDrainPending && broadcastAudioDrainGeneration == generation)
        {
            if (broadcastAudioDrainCoroutine != null) StopCoroutine(broadcastAudioDrainCoroutine);
            broadcastAudioDrainPending = false;
            LastBroadcastAudioDrainSucceeded = false;
            if (generation == currentSessionGeneration)
            {
                RecordPrayerPcmFailure(prayerDiagnostics, "MANUAL_STOP_DRAIN_INCOMPLETE");
                DisposePrayerPcm();
                CancelSceneExitAudioDrain(generation);
            }
            Debug.LogWarning("[Broadcast Stop] Audio finalization incomplete; bounded cleanup will continue.");
        }
    }

    private IEnumerator DrainBroadcastAudioAndComplete(int generation)
    {
        try
        {
            yield return DrainPrayerPcm();
            while (generation == currentSessionGeneration && isDrainingUploadQueue) yield return null;
            if (generation == currentSessionGeneration)
                LastBroadcastAudioDrainSucceeded = !isDrainingUploadQueue &&
                    (!enableAzurePrayerPcm || prayerFrames == null || (prayerFinalized && !prayerFailed));
        }
        finally
        {
            if (broadcastAudioDrainGeneration == generation) broadcastAudioDrainPending = false;
        }
    }

    /// <summary>
    /// Joins or retries bounded scoped teardown after audio drain. Completion alone is not success:
    /// callers must check IsServerQuranPublishingStopConfirmed. Original proof cancels late registration.
    /// </summary>
    public IEnumerator WaitForServerQuranPublishingStop()
    {
        // A previous unconfirmed attempt may be retried without replacing its identity or proof.
        if (!publishingStopPending && !IsServerQuranPublishingStopConfirmed) publishingStopRequested = false;
        StopServerQuranPublishing();
        int generation = publishingStopGeneration;
        // Drain and HTTP cleanup each own a finite bound. Do not revoke the
        // owner's lease merely because the HTTP-only deadline elapsed mid-drain.
        while (publishingStopPending && generation == publishingStopGeneration)
            yield return null;
    }

    private IEnumerator StopServerQuranPublishingAndComplete(string sid, string broadcastId,
        string authorization, string capability, int generation)
    {
        try
        {
            if (broadcastAudioDrainGeneration != currentSessionGeneration)
                yield return DrainPrayerPcm();
            yield return StopServerQuranPublishingRequest(sid, broadcastId, authorization, capability);
        }
        finally { if (generation == publishingStopGeneration) publishingStopPending = false; }
    }

    private IEnumerator StopServerQuranPublishingRequest(string sid, string broadcastId, string authorization, string capability)
    {
        float deadline = Time.realtimeSinceStartup + PublishingStopTimeoutSeconds;
        for (int attempt = 0; attempt < 2; attempt++)
        {
            if (Time.realtimeSinceStartup >= deadline) break;
            WWWForm form = new WWWForm();
            form.AddField("session_id", sid);
            form.AddField("broadcast_session_id", broadcastId);
            using (UnityWebRequest request = UnityWebRequest.Post(
                serverBaseUrl.Trim().TrimEnd('/') + "/stop-broadcast-publication", form))
            {
                request.SetRequestHeader("Authorization", authorization);
                request.SetRequestHeader("X-Quran-Session", capability);
                request.timeout = 5;
                UnityWebRequestAsyncOperation operation = request.SendWebRequest();
                while (!operation.isDone && Time.realtimeSinceStartup < deadline)
                    yield return null;
                if (!operation.isDone) { request.Abort(); break; }
                PublishingSessionResponse result = null;
                if (request.result == UnityWebRequest.Result.Success)
                {
                    try { result = JsonUtility.FromJson<PublishingSessionResponse>(request.downloadHandler.text); }
                    catch (Exception) { /* Only a matching structured ACK confirms Stop. */ }
                }
                if (result != null && result.success && result.session_id == sid &&
                    result.broadcast_id == broadcastId && result.status == "stopped")
                {
                    if (publishingAudioSessionId == sid && publishingBroadcastSessionId == broadcastId)
                        publishingStopConfirmed = true;
                    Debug.Log("[QuranSession] Exact Python publishing Stop acknowledged.");
                    yield break;
                }
                if (request.responseCode == 404) break;
            }
        }
        Debug.LogWarning("[QuranSession] Python Stop unconfirmed; disconnected publishing context expires by its lease.");
    }

    // Compatibility with the current readiness-gated ImamBroadcastSessionManager.
    // For the POST baseline, "server ready" means /reset-session completed successfully.
    private bool isServerPreparing;
    private bool isServerReady;
    private bool serverPreparationFailed;
    private string serverPreparationError = "";
    private string micDevice;
    private bool isRecording;
    private bool isStarting;
    private bool isUploadingTestChunk;

    // Holds WAV chunks in the exact order they were captured.
    private readonly Queue<QueuedAudioChunk> uploadQueue =
        new Queue<QueuedAudioChunk>();

    // Runs the future automatic extraction process.
    private Coroutine continuousExtractionCoroutine;

    // Runs the future sequential upload process.
    private Coroutine sequentialUploadCoroutine;
    private Coroutine queuedUploadCoroutine;
    private UnityWebRequest activeQueuedUploadRequest;

    // Number assigned to the next captured chunk.
    private int nextChunkSequenceNumber = 1;

    // Changes whenever a new recording session starts.
    // It lets us reject responses belonging to an old broadcast.
    private int currentSessionGeneration = 0;
    private ImamRealtimeBroadcaster quranPublisher;

    // True only while the continuous queue system is active.
    private bool isContinuousQueueRunning = false;
    // On Stop: stop recording but finish uploading queued WAVs to the SAME
    // server audio session. A new broadcast cannot reset it during drain.
    private bool isDrainingUploadQueue = false;

    private int lastObservedMicPosition;
    private long totalRecordedFrames;
    private long nextChunkStartFrame;
    private int extractedChunkCount;

    // Word-latency diagnostics. Timebase: Unity monotonic realtime clock.
    // Microphone.GetPosition has device buffering jitter; timings are approximate.
    private double latencyMicTimeZero;
    private bool latencyClockReady;
    private long latencyLastExtractedStartFrame;
    private long latencyLastExtractedEndFrame;

    // Used only before the first chunk so initial broadcast silence is skipped.
    private bool waitingForSpeechStart;
    private long speechSearchFrame;
    private int consecutiveSpeechWindowCount;

    private float[] lastExtractedChunk;
    private int lastExtractedSampleRate;
    private int lastExtractedChannels;



    private string lastSavedWavPath;

    public bool IsRecording => isRecording;
    public bool IsStarting => isStarting;
    public bool IsUploading => isUploadingTestChunk;
    public string LastSavedWavPath => lastSavedWavPath;

    public bool IsServerPreparing => isServerPreparing;
    public bool IsServerReady => isServerReady && !isServerPreparing && !serverPreparationFailed;
    public bool ServerPreparationFailed => serverPreparationFailed;
    public string ServerPreparationError => serverPreparationError;

    public int QueuedChunkCount => uploadQueue.Count;
    public bool IsDrainingUploadQueue => isDrainingUploadQueue;
    public int AudioUploadGeneration => currentSessionGeneration;

    public bool CancelSceneExitAudioDrain(int expectedGeneration)
    {
        // Only the stopped generation that owns this drain may abandon its remaining queued audio.
        if (expectedGeneration != currentSessionGeneration || isRecording ||
            isStarting || isContinuousQueueRunning)
        {
            Debug.LogWarning("[AudioDrain] Ignored stale scene-exit cancellation; current capture was not changed.");
            return false;
        }
        Debug.LogWarning("[AudioDrain] SCENE EXIT TIMEOUT: cancelling " + uploadQueue.Count +
            " queued WAV(s) without confirmed processing. An in-flight upload may already have reached the server; " +
            "no retry will be made. Debug WAVs remain only if debug saving was enabled.");
        StopContinuousQueue(clearQueuedChunks: true);
        return true;
    }

    public bool IsContinuousQueueRunning =>
        isContinuousQueueRunning;


    [Serializable]
    private class AudioSessionResetResponse
    {
        public bool success;
        public string session_id;
        public string publishing_token;
    }

    [Serializable]
    private class QuranServerMessage
    {
        public string mode;

        public int surah;
        public string surah_name;
        public int ayah;

        // Official Quran database text.
        // This is the only Quran text allowed to be displayed.
        public string text;

        public string decision;
        public string display_mode;
        public int matched_start_word;
        public int matched_end_word;
        public string safety;
        public string publication_owner;
        public string publication_error;
        public float score;

        // Raw ASR output is for diagnostics only.
        // It must never be displayed on the glasses.
        public string transcription;

        // Diagnostic fields returned by the Python server.
        public int overlap_count;
        public string safety_reason;
        public string tracker_reason;
    }

    [Serializable]
    private class QuranContinuousSpan
    {
        public int start_surah;
        public int start_ayah;
        public int start_word;

        public int end_surah;
        public int end_ayah;
        public int end_word;

        public int matched_word_count;
        public int total_input_words;

        public int input_start_word;
        public int skipped_input_words;
    }

    [Serializable]
    private class QuranUploadResponse
    {
        public bool success;
        public string filename;
        public int size_bytes;

        public float audio_rms;
        public string transcription;
        public float inference_seconds;
        public float total_seconds;
        public float inference_window_seconds;
        public string inference_window_mode;
        public int no_new_word_updates;
        public int emitted_word_cursor;

        public QuranServerMessage result;
        public QuranServerMessage[] messages;

        // Shadow-mode result from the Continuous Quran Locator.
        // Diagnostic only and must never be displayed to the worshipper.
        public QuranContinuousSpan experimental_span;
        public string experimental_span_error;
        public int buffer_epoch;
        public bool ayah_buffer_committed;
        public bool inference_context_truncated;
        public int word_cursor_surah;
        public int word_cursor_ayah;
        public int confirmed_word_count;

        public string error;
    }
    private void Awake()
    {
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }
    }

    private void Update()
    {
        if (isRecording)
        {
            UpdateRecordedFrameCounter();
            PumpPrayerPcm();
            CheckPrayerRecovery();
        }
    }

    // Phase 1: reset the Quran tracker and verify that the HTTP server is reachable.
    // The microphone remains OFF. This keeps compatibility with the current
    // ImamBroadcastSessionManager readiness gate without opening a WebSocket.
    /// <summary>
    /// Prepares a new HTTP audio session while leaving the microphone off. Existing drain work blocks
    /// replacement, and context preparation is cancelled before new identity is installed. This
    /// readiness step is distinct from authenticated prayer PCM connection and actual recording.
    /// </summary>
    public void PrepareServerConnection()
    {
        if (isRecording || isStarting || isServerPreparing)
        {
            return;
        }
        if (isDrainingUploadQueue)
        {
            isServerReady = false;
            isServerPreparing = false;
            serverPreparationFailed = true;
            serverPreparationError =
                "Previous audio run is still uploading. Watch [AudioDrain] in Unity Console.";
            Debug.LogWarning("[AudioDrain] " + serverPreparationError);
            return;
        }

        CancelRC1Preparation();
        rc1ContextRequired = enableUnifiedRC1PrayerContext;
        rc1ReadyAudioId = rc1ReadyBroadcastId = "";
        ApplyBaselinePostRuntimeConfig();

        isServerPreparing = true;
        activeServerAudioSessionId = "";
        isServerReady = false;
        serverPreparationFailed = false;
        serverPreparationError = "";

        StartCoroutine(PreparePostServerSession());
    }

    // Backwards-compatible entry point. The current broadcast manager normally
    // calls TryStartCapture() only after PrepareServerConnection() succeeds.
    public void StartCapture()
    {
        TryStartCapture();
    }

    // Phase 2: begin microphone capture only after the POST server was reset.
    /// <summary>
    /// Begins capture only after server, exact context and required prayer PCM readiness have been
    /// established and prior drain has ended. Its return reports whether startup can proceed; the
    /// broadcast manager separately waits for a live microphone before announcing startup success.
    /// </summary>
    public bool TryStartCapture()
    {
        // Require the authenticated PCM path before capture so both audio routes share one admitted source.
        if (enableAzurePrayerPcm && (!enableUnifiedRC1PrayerContext || prayerSocket == null || prayerSocket.State != System.Net.WebSockets.WebSocketState.Open))
        { Debug.LogWarning("[PrayerPCM] Capture blocked until authenticated PCM connection."); return false; }
        // A server reset alone is insufficient: wait for the exact prayer-context acknowledgment.
        if (rc1ContextRequired && (!IsRC1ContextReady || publishingRegistrationCancelled))
        { Debug.LogWarning("[PrayerContext] Microphone blocked until exact context acknowledgement."); return false; }
        if (isDrainingUploadQueue)
        {
            Debug.LogWarning("[AudioDrain] Cannot start a new run until queued audio is sent.");
            return false;
        }
        if (isRecording || isStarting)
        {
            return true;
        }

        if (!IsServerReady)
        {
            Debug.LogWarning(
                "[ImamAudioCapture POST Baseline] Capture blocked: server is not ready yet."
            );
            return false;
        }

        ApplyBaselinePostRuntimeConfig();

        if (Microphone.devices == null || Microphone.devices.Length == 0)
        {
            Debug.LogError("[ImamAudioCapture POST Baseline] No microphone devices found.");
            return false;
        }

        StartMicrophoneCaptureInternal();
        return micClip != null;
    }

    /// <summary>
    /// Applies the established acquisition policy at runtime so stale serialized tuning cannot silently
    /// change transport semantics. The client sends new samples with zero overlap; overlapping
    /// inference context is assembled by the server, not duplicated in transmitted WAV chunks.
    /// </summary>
    private void ApplyBaselinePostRuntimeConfig()
    {
        bool stale =
            Mathf.Abs(chunkDurationSeconds - SteadyChunkNewAudioSeconds) > 0.0001f ||
            Mathf.Abs(chunkOverlapSeconds - SteadyChunkOverlapSeconds) > 0.0001f ||
            sampleRate != BaselineSampleRate ||
            !alignFirstChunkToSpeech ||
            Mathf.Abs(speechPreRollSeconds - BaselineSpeechPreRollSeconds) > 0.0001f ||
            Mathf.Abs(speechDetectionWindowSeconds - BaselineSpeechDetectionWindowSeconds) > 0.0001f ||
            requiredConsecutiveSpeechWindows != BaselineRequiredSpeechWindows ||
            Mathf.Abs(speechDetectionIgnoreInitialSeconds - BaselineSpeechIgnoreInitialSeconds) > 0.0001f ||
            !enableContinuousQueue;

        if (stale)
        {
            Debug.LogWarning(
                "[POST Low-Latency Config] Overriding serialized/Inspector values. " +
                $"steadyNew={chunkDurationSeconds:F2}s, overlap={chunkOverlapSeconds:F2}s, " +
                $"sampleRate={sampleRate}, alignFirstChunkToSpeech={alignFirstChunkToSpeech}, " +
                $"continuousQueue={enableContinuousQueue}."
            );
        }

        // Preserve the proven audio acquisition cadence. Send each PCM frame ONCE.
        // Full-context recognition is performed on server-combined audio, not on
        // independently transcribed 1.65-second clips.
        chunkDurationSeconds = SteadyChunkNewAudioSeconds;
        chunkOverlapSeconds = SteadyChunkOverlapSeconds;
        sampleRate = BaselineSampleRate;
        alignFirstChunkToSpeech = true;
        speechPreRollSeconds = BaselineSpeechPreRollSeconds;
        speechDetectionWindowSeconds = BaselineSpeechDetectionWindowSeconds;
        requiredConsecutiveSpeechWindows = BaselineRequiredSpeechWindows;
        speechDetectionIgnoreInitialSeconds = BaselineSpeechIgnoreInitialSeconds;
        enableContinuousQueue = true;
        chunkExtractionCheckInterval = 0.05f;

        Debug.Log(
            "<color=#26C6DA>🔧 [POST Low-Latency Config]</color> " +
            $"First = {FirstChunkNewAudioSeconds:F2}s new + {FirstChunkOverlapSeconds:F2}s overlap | " +
            $"Steady = {SteadyChunkNewAudioSeconds:F2}s new + {SteadyChunkOverlapSeconds:F2}s overlap | " +
            $"Pre-roll = {BaselineSpeechPreRollSeconds:F2}s | " +
            $"Speech detect = {BaselineSpeechDetectionWindowSeconds:F2}s x {BaselineRequiredSpeechWindows} | " +
            $"Ignore startup = {BaselineSpeechIgnoreInitialSeconds:F2}s | " +
            $"SampleRate = {BaselineSampleRate} Hz"
        );
    }

    private IEnumerator PreparePostServerSession()
    {
        int preparation = rc1Generation;
        if (string.IsNullOrWhiteSpace(serverBaseUrl))
        {
            isServerPreparing = false;
            serverPreparationFailed = true;
            serverPreparationError = "Server base URL is empty.";
            Debug.LogError("[ImamAudioCapture POST Baseline] " + serverPreparationError);
            yield break;
        }

        string resetUrl = serverBaseUrl.Trim().TrimEnd('/') + "/reset-session";
        isResettingServerSession = true;

        Debug.Log(
            "[ImamAudioCapture POST Baseline] Resetting Quran session before microphone start..." +
            "\nURL: " + resetUrl
        );

        WWWForm resetForm = new WWWForm();
        resetForm.AddField("quran_previous_session_id", publishingAudioSessionId);
        using (UnityWebRequest request = UnityWebRequest.Post(resetUrl, resetForm))
        {
            rc1ResetRequest = request;
            if (publishingRegistrationAttempted && !string.IsNullOrEmpty(publishingCapability))
            {
                request.SetRequestHeader("Authorization", publishingAuthorization);
                request.SetRequestHeader("X-Quran-Session", publishingCapability);
            }
            request.timeout = 60;
            yield return request.SendWebRequest();
            if (rc1ResetRequest == request) rc1ResetRequest = null;

            if (preparation != rc1Generation)
            { yield break; }
            isResettingServerSession = false;
            isServerPreparing = false;

            if (request.result != UnityWebRequest.Result.Success)
            {
                isServerReady = false;
                serverPreparationFailed = true;
                serverPreparationError =
                    "HTTP " + request.responseCode + " | " + request.error +
                    " | " + request.downloadHandler.text;

                Debug.LogError(
                    "[ImamAudioCapture POST Baseline] Server preparation failed.\n" +
                    serverPreparationError
                );
                yield break;
            }

            // The continuous-buffer endpoint requires a server-issued session key.
            AudioSessionResetResponse resetReply = null;
            try
            {
                resetReply = JsonUtility.FromJson<AudioSessionResetResponse>(
                    request.downloadHandler.text);
            }
            catch (Exception parseError)
            {
                Debug.LogError("[AudioContext] Invalid reset response: " + parseError.Message);
            }

            if (resetReply == null || !resetReply.success ||
                string.IsNullOrEmpty(resetReply.session_id))
            {
                isServerReady = false;
                serverPreparationFailed = true;
                serverPreparationError =
                    "Server must provide session_id. Deploy the matching continuous-context server.py first.";
                Debug.LogError("[AudioContext] " + serverPreparationError);
                yield break;
            }
            activeServerAudioSessionId = resetReply.session_id;
            CancelPublishingHeartbeat();
            publishingCapability = resetReply.publishing_token ?? "";
            publishingAudioSessionId = "";
            publishingAuthorization = "";
            serverPublishingRegistered = false;
            publishingRegistrationAttempted = false;
            publishingRegistrationCancelled = false;
            publishingBroadcastSessionId = "";
            publishingMosqueId = "";
            publishingStopRequested = false;
            publishingStopConfirmed = false;
            publishingStopPending = false;
            publishingStopGeneration++;
            isServerReady = true;
            serverPreparationFailed = false;
            serverPreparationError = "";

            Debug.Log(
                "<color=#00C853>✅ [POST Baseline Ready]</color> " +
                "Server reset succeeded. Fixed-WAV HTTP upload mode may start the microphone."
            );
        }
    }

    /// <summary>
    /// Starts the selected device and owns the resulting ring-buffer clip for this capture generation.
    /// Actual sample rate/channels and startup progress are checked by the existing lifecycle; a UI
    /// microphone-availability indication alone is not usable PCM.
    /// </summary>
    private void StartMicrophoneCaptureInternal()
    {
        micDevice = Microphone.devices[0];

        ResetRecordingTracking();

        Debug.Log(
            "[ImamAudioCapture] بدء التسجيل من: " +
            micDevice
        );

        micClip = Microphone.Start(
            micDevice,
            true,
            maxRecordingSeconds,
            sampleRate
        );

        if (micClip == null)
        {
            Debug.LogError(
                "[ImamAudioCapture] Microphone.Start returned null."
            );

            return;
        }

        isStarting = true;

        StartCoroutine(
            WaitForMicrophoneToStart()
        );
    }

    private IEnumerator WaitForMicrophoneToStart()
    {
        float startTime =
            Time.realtimeSinceStartup;

        int currentPosition =
            Microphone.GetPosition(micDevice);

        while (
            currentPosition <= 0 &&
            Time.realtimeSinceStartup - startTime <
            microphoneStartTimeoutSeconds
        )
        {
            yield return null;

            currentPosition =
                Microphone.GetPosition(micDevice);
        }

        if (currentPosition <= 0)
        {
            Debug.LogError(
                "[ImamAudioCapture] المايك لم يبدأ التسجيل. " +
                "Microphone.GetPosition = " +
                currentPosition
            );

            Microphone.End(micDevice);

            micClip = null;
            isStarting = false;
            isRecording = false;

            yield break;
        }

        lastObservedMicPosition =
            currentPosition;

        totalRecordedFrames =
            currentPosition;

        // Calibrate microphone sample timeline to the same Unity clock used
        // when SAFE_TO_DISPLAY is reached. Reset on every new run.
        latencyMicTimeZero = Time.realtimeSinceStartupAsDouble -
                             currentPosition / (double)micClip.frequency;
        latencyClockReady = true;
        Debug.Log("[LATENCY_CLOCK] sample_rate=" + micClip.frequency +
                  " mic_time_zero_unity_s=" + latencyMicTimeZero.ToString("F6", System.Globalization.CultureInfo.InvariantCulture) +
                  " clock=Time.realtimeSinceStartupAsDouble (approximate mic position alignment)");

        nextChunkStartFrame = 0;

        isStarting = false;
        isRecording = true;

        Debug.Log(
            "[ImamAudioCapture] بدأ التسجيل بنجاح." +
            "\nDevice: " + micDevice +
            "\nSample rate: " + micClip.frequency +
            "\nChannels: " + micClip.channels +
            "\nInitial position: " + currentPosition +
            "\nClip capacity: " + micClip.samples
        );
        // Baseline recovery always uses automatic fixed-WAV chunk upload.
        // ApplyBaselinePostRuntimeConfig() forces enableContinuousQueue=true, but
        // start unconditionally here so an old serialized Inspector value cannot block it.
        StartContinuousQueue();
    }


    /// <summary>
    /// Stops acquisition using the existing overload/deferred-publication contract. Pending
    /// source/audio is handled by the drain owner so terminal publication is not raced against an
    /// unrelated immediate cleanup.
    /// </summary>
    public void StopCapture()
    {
        StopCapture(false); // Preserve existing callers and serialized no-argument events.
    }

    /// <summary>
    /// Stops acquisition using the existing overload/deferred-publication contract. Pending
    /// source/audio is handled by the drain owner so terminal publication is not raced against an
    /// unrelated immediate cleanup.
    /// </summary>
    public void StopCapture(bool deferPublicationStop)
    {
        // Cancel asynchronous preparation before taking the final captured-audio tail.
        CancelPrayerRecovery();
        CancelRC1Preparation();
        // Also covers a Stop while registration/microphone startup is pending.
        if (!isRecording && !isStarting)
        {
            Debug.LogWarning(
                "[ImamAudioCapture] التسجيل متوقف أصلًا."
            );

            if (!deferPublicationStop) StopServerQuranPublishing();
            return;
        }
        // Finish whole ready WAVs plus the final shorter tail BEFORE
        // stopping the microphone, so no remaining spoken audio is lost.
        CaptureRemainingAudioBeforeStop();
        // Send the PCM end marker while retaining queued WAVs for their ordered drain.
        EndPrayerPcm();
        StopContinuousQueue(clearQueuedChunks: false);

        if (!string.IsNullOrEmpty(micDevice))
        {
            Microphone.End(micDevice);
        }


        isRecording = false;
        isStarting = false;
        isServerReady = false;
        if (!deferPublicationStop) StopServerQuranPublishing();

        Debug.Log(
            "[ImamAudioCapture] توقف التسجيل الخام."
        );
    }

    /// <summary>
    /// Converts microphone ring position into the absolute capture clock shared by PCM admission and
    /// WAV metadata. Missing devices, unreadable positions and lost ring history fail the existing
    /// guards rather than creating synthetic samples.
    /// </summary>
    private void UpdateRecordedFrameCounter()
    {
        if (isRecording && enableAzurePrayerPcm && micClip == null)
            RecordPrayerPcmFailure(prayerDiagnostics, "MIC_READ_NULL");
        if (micClip == null ||
            string.IsNullOrEmpty(micDevice))
        {
            return;
        }

        if (isRecording && enableAzurePrayerPcm && !Microphone.IsRecording(micDevice))
        { RecordPrayerPcmFailure(prayerDiagnostics, "MIC_DEVICE_UNAVAILABLE"); return; }

        int currentPosition =
            Microphone.GetPosition(micDevice);

        if (currentPosition < 0)
        {
            if (enableAzurePrayerPcm) RecordPrayerPcmFailure(prayerDiagnostics, "MIC_POSITION_UNAVAILABLE");
            return;
        }

        int addedFrames =
            currentPosition -
            lastObservedMicPosition;

        // Convert a microphone-ring wrap into forward progress on the shared absolute capture clock.
        if (addedFrames < 0)
        {
            addedFrames += micClip.samples;
        }

        totalRecordedFrames += addedFrames;

        lastObservedMicPosition =
            currentPosition;
    }

    public float[] ExtractNextChunk(
        bool logWhenNotReady = true)
    {
        if (isStarting)
        {
            Debug.LogWarning(
                "[ImamAudioCapture] المايك ما زال يبدأ."
            );

            return null;
        }

        if (!isRecording || micClip == null)
        {
            Debug.LogWarning(
                "[ImamAudioCapture] ما فيه تسجيل شغّال حاليًا."
            );

            return null;
        }

        UpdateRecordedFrameCounter();

        int actualSampleRate =
            micClip.frequency;

        int channels =
            Mathf.Max(1, micClip.channels);

        if (
            alignFirstChunkToSpeech &&
            waitingForSpeechStart
        )
        {
            bool speechStartFound =
                TryAlignFirstChunkToSpeech(
                    actualSampleRate,
                    channels,
                    logWhenNotReady
                );

            if (!speechStartFound)
            {
                return null;
            }
        }

        bool isFirstExtractedChunk = extractedChunkCount == 0;
        float newAudioSeconds =
            isFirstExtractedChunk
                ? FirstChunkNewAudioSeconds
                : SteadyChunkNewAudioSeconds;

        int stepFrames =
            Mathf.RoundToInt(
                newAudioSeconds *
                actualSampleRate
            );

        float overlapSeconds =
            isFirstExtractedChunk
                ? FirstChunkOverlapSeconds
                : SteadyChunkOverlapSeconds;

        int overlapFrames =
            Mathf.RoundToInt(
                overlapSeconds *
                actualSampleRate
            );

        int completeChunkFrames =
            stepFrames +
            overlapFrames;

        long oldestAvailableFrame =
            Math.Max(
                0,
                totalRecordedFrames -
                micClip.samples
            );

        if (nextChunkStartFrame <
            oldestAvailableFrame)
        {
            Debug.LogWarning(
                "[ImamAudioCapture] بعض الصوت القديم تم استبداله " +
                "داخل التسجيل الدائري."
            );

            nextChunkStartFrame =
                oldestAvailableFrame;
        }

        long requiredEndFrame =
            nextChunkStartFrame +
            completeChunkFrames;

        if (totalRecordedFrames <
            requiredEndFrame)
        {
            long missingFrames =
                requiredEndFrame -
                totalRecordedFrames;

            float remainingSeconds =
                missingFrames /
                (float)actualSampleRate;
            if (logWhenNotReady)
            {
                Debug.Log(
                    "[ImamAudioCapture] ما فيه مقطع جديد جاهز بعد. " +
                    "المتبقي تقريبًا: " +
                    remainingSeconds.ToString("F2") +
                    " ثانية."
                );
            }

            return null;

        }

        // Preserve frame boundaries for the WAV we are about to extract.
        latencyLastExtractedStartFrame = nextChunkStartFrame;
        latencyLastExtractedEndFrame = requiredEndFrame;

        int circularStartFrame =
            (int)(
                nextChunkStartFrame %
                micClip.samples
            );

        float[] chunkData =
            ReadCircularAudio(
                circularStartFrame,
                completeChunkFrames,
                channels
            );

        if (chunkData == null)
        {
            Debug.LogError(
                "[ImamAudioCapture] فشل استخراج بيانات الصوت."
            );

            return null;
        }

        nextChunkStartFrame +=
            stepFrames;

        extractedChunkCount++;

        if (isFirstExtractedChunk)
        {
            Debug.Log(
                "<color=#FFD54F>⚡ [First Speech-Aligned Chunk Ready]</color> " +
                $"New audio = {newAudioSeconds:F2}s | Overlap = {overlapSeconds:F2}s | " +
                $"WAV window = {newAudioSeconds + overlapSeconds:F2}s"
            );
        }

        lastExtractedChunk =
            chunkData;

        lastExtractedSampleRate =
            actualSampleRate;

        lastExtractedChannels =
            channels;

        return chunkData;
    }

    /// <summary>
    /// Finds the first sustained voice activity and moves the first chunk start
    /// to a short pre-roll before it. This prevents initial broadcast silence
    /// from consuming most of the first Quran chunk.
    /// </summary>
    private bool TryAlignFirstChunkToSpeech(
        int actualSampleRate,
        int channels,
        bool logWhenNotReady)
    {
        int windowFrames =
            Mathf.Max(
                1,
                Mathf.RoundToInt(
                    Mathf.Max(0.02f, speechDetectionWindowSeconds) *
                    actualSampleRate
                )
            );

        int requiredWindows =
            Mathf.Max(
                1,
                requiredConsecutiveSpeechWindows
            );

        int preRollFrames =
            Mathf.Max(
                0,
                Mathf.RoundToInt(
                    Mathf.Max(0f, speechPreRollSeconds) *
                    actualSampleRate
                )
            );

        float safeThreshold =
            Mathf.Max(
                0.00001f,
                speechStartRmsThreshold
            );

        // Microphone startup may contain a short click or initialization spike.
        // Skip that brief period so it is not mistaken for the Imam's voice.
        long minimumSpeechSearchFrame =
            Mathf.RoundToInt(
                Mathf.Max(
                    0f,
                    speechDetectionIgnoreInitialSeconds
                ) *
                actualSampleRate
            );

        if (speechSearchFrame < minimumSpeechSearchFrame)
        {
            speechSearchFrame = minimumSpeechSearchFrame;
            consecutiveSpeechWindowCount = 0;
        }

        long oldestAvailableFrame =
            Math.Max(
                0,
                totalRecordedFrames -
                micClip.samples
            );

        if (speechSearchFrame < oldestAvailableFrame)
        {
            speechSearchFrame = oldestAvailableFrame;
            consecutiveSpeechWindowCount = 0;
        }

        while (
            speechSearchFrame + windowFrames <=
            totalRecordedFrames
        )
        {
            int circularStartFrame =
                (int)(
                    speechSearchFrame %
                    micClip.samples
                );

            float[] analysisWindow =
                ReadCircularAudio(
                    circularStartFrame,
                    windowFrames,
                    channels
                );

            if (analysisWindow == null)
            {
                Debug.LogError(
                    "[ImamAudioCapture] فشل قراءة نافذة كشف بداية الصوت."
                );

                return false;
            }

            float windowRms =
                CalculateRms(analysisWindow);

            if (windowRms >= safeThreshold)
            {
                consecutiveSpeechWindowCount++;

                if (
                    consecutiveSpeechWindowCount >=
                    requiredWindows
                )
                {
                    long firstSpeechWindowStart =
                        speechSearchFrame -
                        (
                            requiredWindows - 1L
                        ) *
                        windowFrames;

                    nextChunkStartFrame =
                        Math.Max(
                            oldestAvailableFrame,
                            firstSpeechWindowStart -
                            preRollFrames
                        );

                    waitingForSpeechStart = false;

                    Debug.Log(
                        "[ImamAudioCapture] تم اكتشاف بداية صوت الإمام." +
                        "\nDetected RMS: " +
                        windowRms.ToString("F6") +
                        "\nThreshold: " +
                        safeThreshold.ToString("F6") +
                        "\nPre-roll: " +
                        speechPreRollSeconds.ToString("F2") +
                        " seconds" +
                        "\nFirst chunk start: " +
                        (
                            nextChunkStartFrame /
                            (float)actualSampleRate
                        ).ToString("F2") +
                        " seconds after capture start"
                    );

                    return true;
                }
            }
            else
            {
                consecutiveSpeechWindowCount = 0;
            }

            speechSearchFrame += windowFrames;
        }

        if (logWhenNotReady)
        {
            Debug.Log(
                "[ImamAudioCapture] ما زال النظام ينتظر بداية صوت الإمام." +
                "\nSpeech threshold: " +
                safeThreshold.ToString("F6")
            );
        }

        return false;
    }

    private float CalculateRms(float[] samples)
    {
        if (samples == null || samples.Length == 0)
        {
            return 0f;
        }

        double sumSquares = 0d;

        foreach (float sample in samples)
        {
            sumSquares +=
                sample * sample;
        }

        return (float)Math.Sqrt(
            sumSquares /
            samples.Length
        );
    }

    private float[] ReadCircularAudio(
        int startFrame,
        int frameCount,
        int channels)
    {
        int clipLengthFrames =
            micClip.samples;

        float[] completeData =
            new float[
                frameCount *
                channels
            ];

        if (startFrame + frameCount <=
            clipLengthFrames)
        {
            bool readSucceeded =
                micClip.GetData(
                    completeData,
                    startFrame
                );

            return readSucceeded
                ? completeData
                : null;
        }

        int firstPartFrames =
            clipLengthFrames -
            startFrame;

        int secondPartFrames =
            frameCount -
            firstPartFrames;

        float[] firstPart =
            new float[
                firstPartFrames *
                channels
            ];

        float[] secondPart =
            new float[
                secondPartFrames *
                channels
            ];

        bool firstReadSucceeded =
            micClip.GetData(
                firstPart,
                startFrame
            );

        bool secondReadSucceeded =
            micClip.GetData(
                secondPart,
                0
            );

        if (!firstReadSucceeded ||
            !secondReadSucceeded)
        {
            return null;
        }

        Array.Copy(
            firstPart,
            0,
            completeData,
            0,
            firstPart.Length
        );

        Array.Copy(
            secondPart,
            0,
            completeData,
            firstPart.Length,
            secondPart.Length
        );

        return completeData;
    }

    // Resolve this script's physical location in the Unity Editor, so moving the
    // script within Assets does not break debug capture. Runtime builds have no
    // source .cs file, so use Unity's persistent data directory there instead.
    private string GetAudioDebugRootDirectory()
    {
#if UNITY_EDITOR
        UnityEditor.MonoScript monoScript = UnityEditor.MonoScript.FromMonoBehaviour(this);
        if (monoScript != null)
        {
            string scriptAssetPath = UnityEditor.AssetDatabase.GetAssetPath(monoScript);
            if (!string.IsNullOrEmpty(scriptAssetPath))
            {
                string projectRoot = Directory.GetParent(Application.dataPath).FullName;
                string absoluteScriptPath = Path.GetFullPath(
                    Path.Combine(projectRoot, scriptAssetPath)
                );
                return Path.Combine(Path.GetDirectoryName(absoluteScriptPath), "AudioDebug~");
            }
        }
        // Fallback for this project's known script directory if Unity cannot
        // resolve the MonoScript asset (for example, while scripts are reloading).
        return Path.Combine(Application.dataPath, "Authentication", "Scripts",
            "STT", "AudioDebug~");
#else
        return Path.Combine(Application.persistentDataPath, "AudioDebug");
#endif
    }

    private void BeginAudioDebugRun(int sessionGeneration)
    {
        activeAudioDebugRunDirectory = null;
        savedAudioDebugChunkCount = 0;

        if (!saveWavChunksForDebug)
            return;

        try
        {
            string root = GetAudioDebugRootDirectory();
            Directory.CreateDirectory(root);

            string runName = "Run_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff")
                + "_Session_" + sessionGeneration.ToString("D3")
                + "_" + Guid.NewGuid().ToString("N").Substring(0, 6);
            string runDirectory = Path.Combine(root, runName);
            Directory.CreateDirectory(runDirectory);
            activeAudioDebugRunDirectory = runDirectory;

            Debug.Log("[AudioDebug] New run folder created (previous runs are kept):\n"
                + activeAudioDebugRunDirectory);
        }
        catch (Exception exception)
        {
            // A disk error must not interrupt the microphone or HTTP upload.
            Debug.LogWarning("[AudioDebug] Could not create WAV debug folder: "
                + exception.Message + ". Recording/upload continues normally.");
        }
    }

    private void SaveDebugWavChunk(QueuedAudioChunk chunk)
    {
        if (!saveWavChunksForDebug ||
            string.IsNullOrEmpty(activeAudioDebugRunDirectory) ||
            chunk == null || chunk.wavBytes == null)
            return;

        try
        {
            // Write precisely the same PCM16 WAV byte array that is queued for
            // /upload-audio; do not regenerate, trim, or alter the audio here.
            string wavPath = Path.Combine(activeAudioDebugRunDirectory,
                "chunk_" + chunk.sequenceNumber.ToString("D4") + ".wav");
            using (FileStream stream = new FileStream(wavPath, FileMode.CreateNew,
                FileAccess.Write, FileShare.Read))
            {
                stream.Write(chunk.wavBytes, 0, chunk.wavBytes.Length);
            }
            savedAudioDebugChunkCount++;
        }
        catch (Exception exception)
        {
            // Diagnostic capture is best-effort; it must never block uploading.
            Debug.LogWarning("[AudioDebug] Could not save WAV chunk "
                + chunk.sequenceNumber + ": " + exception.Message);
        }
    }

    /// <summary>
    /// Starts automatic chunk extraction.
    ///
    /// Recording continues normally. Every complete audio chunk
    /// is converted to an independent WAV byte array and placed
    /// at the end of the local upload queue.
    /// </summary>
    private void StartContinuousQueue()
    {
        if (isDrainingUploadQueue)
        {
            Debug.LogError("[AudioDrain] New run refused while older WAVs are uploading.");
            return;
        }
        if (isContinuousQueueRunning)
        {
            return;
        }

        if (!isRecording || micClip == null)
        {
            Debug.LogWarning(
                "[ImamAudioCapture] لا يمكن بدء الطابور قبل بدء التسجيل."
            );

            return;
        }

        prayerRecoveryBlocked = false; prayerRecoveryAttempts = 0;
        uploadQueue.Clear();

        nextChunkSequenceNumber = 1;

        currentSessionGeneration++;

        int startedGeneration =
            currentSessionGeneration;

        // Create a NEW local folder for this broadcast, without deleting old runs.
        BeginAudioDebugRun(startedGeneration);

        isContinuousQueueRunning = true;

        continuousExtractionCoroutine =
            StartCoroutine(
                ContinuousChunkExtractionLoop(
                    startedGeneration
                )
            );
        sequentialUploadCoroutine =
    StartCoroutine(
        SequentialUploadLoop(
            startedGeneration
        )
    );

        Debug.Log(
            "[ImamAudioCapture] بدأ استخراج المقاطع التلقائي." +
            "\nSession generation: " +
            startedGeneration +
            "\nFirst new audio: " +
            FirstChunkNewAudioSeconds.ToString("F2") +
            " seconds" +
            "\nSteady new audio: " +
            SteadyChunkNewAudioSeconds.ToString("F2") +
            " seconds" +
            "\nFirst overlap: " +
            FirstChunkOverlapSeconds.ToString("F2") +
            " seconds" +
            "\nSteady overlap: " +
            SteadyChunkOverlapSeconds.ToString("F2") +
            " seconds"
        );
    }

    /// <summary>
    /// Continuously checks whether the next sequential chunk
    /// has become ready, without stopping microphone recording.
    /// </summary>
    /// <remarks>
    /// Extracts fresh zero-overlap audio while the microphone continues independently of HTTP
    /// inference. Speech-onset alignment applies to the first chunk; queue and generation guards
    /// preserve source ordering and pause Quran uploads while prayer transport recovery is unresolved.
    /// </remarks>
    private IEnumerator ContinuousChunkExtractionLoop(
        int sessionGeneration)
    {
        float safeCheckInterval =
            Mathf.Max(
                0.05f,
                chunkExtractionCheckInterval
            );

        WaitForSecondsRealtime wait =
            new WaitForSecondsRealtime(
                safeCheckInterval
            );

        bool queueFullWarningShown = false;

        while (
            isContinuousQueueRunning &&
            isRecording &&
            sessionGeneration ==
            currentSessionGeneration
        )
        {
            // Pause new WAV extraction while PCM recovery owns the source boundary.
            if (enableAzurePrayerPcm && (prayerRecoveryInProgress || prayerFailed || prayerRecoveryBlocked))
            { yield return wait; continue; }
            int safeMaximumQueueSize =
                Mathf.Max(
                    1,
                    maximumQueuedChunks
                );

            // Apply backpressure before extracting another WAV rather than growing the queue without bound.
            if (uploadQueue.Count >=
                safeMaximumQueueSize)
            {
                if (!queueFullWarningShown)
                {
                    Debug.LogWarning(
                        "[ImamAudioCapture] الطابور ممتلئ." +
                        "\nQueued chunks: " +
                        uploadQueue.Count +
                        "\nMaximum: " +
                        safeMaximumQueueSize +
                        "\nلن يتم استخراج مقطع إضافي حتى تتوفر مساحة."
                    );

                    queueFullWarningShown = true;
                }

                yield return wait;
                continue;
            }

            queueFullWarningShown = false;

            // False prevents the normal "chunk not ready"
            // message from being printed every 0.1 seconds.
            float[] chunk =
                ExtractNextChunk(
                    logWhenNotReady: false
                );

            if (chunk != null)
            {
                byte[] wavBytes;

                try
                {
                    wavBytes =
                        CreatePcm16Wav(
                            chunk,
                            lastExtractedSampleRate,
                            lastExtractedChannels
                        );
                }
                catch (Exception exception)
                {
                    Debug.LogError(
                        "[ImamAudioCapture] فشل تحويل المقطع التلقائي إلى WAV: " +
                        exception.Message
                    );

                    isContinuousQueueRunning = false;
                    break;
                }

                QueuedAudioChunk queuedChunk =
                    new QueuedAudioChunk
                    {
                        sequenceNumber =
                            nextChunkSequenceNumber,

                        sessionGeneration =
                            sessionGeneration,

                        wavBytes =
                            wavBytes,

                        capturedRealtime =
                            Time.realtimeSinceStartup,
                        startAudioFrame = latencyLastExtractedStartFrame,
                        endAudioFrame = latencyLastExtractedEndFrame
                    };

                uploadQueue.Enqueue(
                    queuedChunk
                );

                LogLatencyAudioChunk(queuedChunk);

                // Optional local debug copy; identical to the WAV bytes uploaded.
                // Saving failures do not affect the upload queue.
                SaveDebugWavChunk(queuedChunk);

                nextChunkSequenceNumber++;

                Debug.Log(
                    "[ImamAudioCapture] تم وضع مقطع في الطابور." +
                    "\nSequence: " +
                    queuedChunk.sequenceNumber +
                    "\nSession: " +
                    queuedChunk.sessionGeneration +
                    "\nWAV size: " +
                    queuedChunk.wavBytes.Length +
                    " bytes" +
                    "\nQueue count: " +
                    uploadQueue.Count
                );
            }

            yield return wait;
        }

        continuousExtractionCoroutine = null;

        Debug.Log(
            "[ImamAudioCapture] توقفت حلقة استخراج المقاطع."
        );
    }

    /// <summary>
    /// Enqueue the exact PCM samples that have not yet been extracted when
    /// the user stops the microphone. The last WAV may be shorter than 1.10s.
    /// Do not run this on an old/stopped or unaligned microphone session.
    /// </summary>
    private void CaptureRemainingAudioBeforeStop()
    {
        if (!isContinuousQueueRunning || !isRecording || micClip == null ||
            waitingForSpeechStart)
            return;

        // The extraction coroutine usually keeps up, but a stop click might
        // happen immediately before its next scheduled extraction tick.
        int extractedAtStop = 0;
        while (extractedAtStop < 128)
        {
            float[] ready = ExtractNextChunk(logWhenNotReady: false);
            if (ready == null) break;
            QueueStopAudioSamples(ready, lastExtractedSampleRate,
                lastExtractedChannels, false);
            extractedAtStop++;
        }

        UpdateRecordedFrameCounter();
        int hz = micClip.frequency;
        int channels = Mathf.Max(1, micClip.channels);
        long oldestAvailable = Math.Max(0, totalRecordedFrames - micClip.samples);
        if (nextChunkStartFrame < oldestAvailable)
        {
            Debug.LogError("[AudioDrain] Microphone ring buffer overrun before stop; " +
                "some unextracted audio is no longer recoverable. Check live backlog.");
            nextChunkStartFrame = oldestAvailable;
        }
        long framesLeft = totalRecordedFrames - nextChunkStartFrame;
        // Tiny tails below 80ms cannot meaningfully be recognized. Leave them
        // out rather than generating an excessive empty request.
        if (framesLeft < Mathf.CeilToInt(hz * 0.08f)) return;
        int count = (int)Math.Min(framesLeft, (long)micClip.samples);
        float[] tail = ReadCircularAudio(
            (int)(nextChunkStartFrame % micClip.samples), count, channels);
        if (tail != null && tail.Length > 0)
        {
            QueueStopAudioSamples(tail, hz, channels, true);
            nextChunkStartFrame += count;
        }
    }

    private void QueueStopAudioSamples(float[] samples, int hz, int channels,
        bool isPartialTail)
    {
        try
        {
            QueuedAudioChunk chunk = new QueuedAudioChunk
            {
                sequenceNumber = nextChunkSequenceNumber++,
                sessionGeneration = currentSessionGeneration,
                wavBytes = CreatePcm16Wav(samples, hz, channels),
                capturedRealtime = Time.realtimeSinceStartup,
                // Retain absolute source bounds so the server can compare this tail against the same PCM samples.
                startAudioFrame = isPartialTail ? nextChunkStartFrame : latencyLastExtractedStartFrame,
                endAudioFrame = isPartialTail
                    ? nextChunkStartFrame + (samples.Length / Mathf.Max(1, channels))
                    : latencyLastExtractedEndFrame
            };
            uploadQueue.Enqueue(chunk);
            if (enableAzurePrayerPcm) prayerLastQueuedQuranFrame = Math.Max(prayerLastQueuedQuranFrame, chunk.endAudioFrame);
            LogLatencyAudioChunk(chunk);
            SaveDebugWavChunk(chunk);
            Debug.Log("[AudioDrain] Stop captured seq=" + chunk.sequenceNumber +
                " duration=" + (samples.Length / (float)(hz * channels)).ToString("F2") +
                "s partialTail=" + isPartialTail + " queued=" + uploadQueue.Count);
        }
        catch (Exception ex)
        {
            Debug.LogError("[AudioDrain] Failed to queue remaining audio: " + ex.Message);
        }
    }

    /// <summary>
    /// Stop extracting. Normally leave uploads running until the FIFO queue
    /// finishes. clearQueuedChunks=true remains only an emergency/teardown path.
    /// </summary>
    private void StopContinuousQueue(bool clearQueuedChunks)
    {
        bool hadQueueActivity = isContinuousQueueRunning ||
            continuousExtractionCoroutine != null || uploadQueue.Count > 0;
        isContinuousQueueRunning = false;

        if (continuousExtractionCoroutine != null)
        {
            StopCoroutine(continuousExtractionCoroutine);
            continuousExtractionCoroutine = null;
        }

        if (clearQueuedChunks)
        {
            // Emergency cancellation: only this path invalidates the session.
            currentSessionGeneration++;
            isDrainingUploadQueue = false;
            UnityWebRequest pendingUpload = activeQueuedUploadRequest;
            activeQueuedUploadRequest = null;
            if (pendingUpload != null)
            {
                try { pendingUpload.Abort(); }
                catch (ObjectDisposedException) { /* Already cleaned up by the upload coroutine. */ }
            }
            if (queuedUploadCoroutine != null)
            {
                StopCoroutine(queuedUploadCoroutine);
                queuedUploadCoroutine = null;
            }
            pendingUpload?.Dispose();
            if (sequentialUploadCoroutine != null)
            {
                StopCoroutine(sequentialUploadCoroutine);
                sequentialUploadCoroutine = null;
            }
            uploadQueue.Clear();
            Debug.LogWarning("[AudioDrain] Upload cancelled; any unsent WAV remains " +
                "in its AudioDebug~ run folder if debug saving was enabled.");
        }
        else
        {
            isDrainingUploadQueue = uploadQueue.Count > 0 ||
                sequentialUploadCoroutine != null;
            if (uploadQueue.Count > 0 && sequentialUploadCoroutine == null)
            {
                sequentialUploadCoroutine = StartCoroutine(
                    SequentialUploadLoop(currentSessionGeneration));
            }
            Debug.Log("[AudioDrain] Microphone stopped. Continuing uploads " +
                "in original order; remaining=" + uploadQueue.Count);
        }

        if (hadQueueActivity && !string.IsNullOrEmpty(activeAudioDebugRunDirectory))
        {
            Debug.Log("[AudioDebug] Run recording finished. Saved WAV chunks: " +
                savedAudioDebugChunkCount + "\nFolder: " + activeAudioDebugRunDirectory);
        }
    }

    /// <summary>
    /// The existing Test Extract Chunk button calls this method.
    ///
    /// It extracts one chunk, creates a WAV file and uploads
    /// that single WAV file to the Quran server for testing.
    /// </summary>
    [ContextMenu("Test Extract Chunk")]
    public void TestExtractChunk()
    {
        if (isContinuousQueueRunning)
        {
            Debug.LogWarning(
                "[ImamAudioCapture] الاختبار اليدوي متوقف أثناء تشغيل المقاطع المستمرة."
            );

            return;
        }

        if (isUploadingTestChunk)
        {
            Debug.LogWarning(
                "[ImamAudioCapture] يوجد مقطع يُعالج في السيرفر الآن. " +
                "انتظري انتهاءه قبل الضغط مرة ثانية."
            );

            return;
        }
        float[] chunk =
            ExtractNextChunk();

        if (chunk == null)
        {
            return;
        }

        int frameCount =
            chunk.Length /
            Mathf.Max(
                1,
                lastExtractedChannels
            );

        float durationSeconds =
            frameCount /
            (float)lastExtractedSampleRate;

        Debug.Log(
            "[ImamAudioCapture] تم استخراج مقطع!" +
            "\nFloat values: " + chunk.Length +
            "\nSample frames: " + frameCount +
            "\nChannels: " + lastExtractedChannels +
            "\nSample rate: " +
            lastExtractedSampleRate +
            "\nDuration: " +
            durationSeconds.ToString("F2") +
            " seconds"
        );


        bool saved =
            SaveLastExtractedChunkAsWav();

        if (!saved)
        {
            return;
        }

        if (uploadAfterExtraction)
        {
            StartCoroutine(
                UploadLastExtractedWav()
            );
        }

        if (playWavAfterExtraction)
        {
            if (stopCaptureBeforePlayback &&
                isRecording)
            {
                StopCapture();
            }

            PlayLastExtractedWav();
        }
    }

    public bool SaveLastExtractedChunkAsWav()
    {
        if (lastExtractedChunk == null ||
            lastExtractedChunk.Length == 0)
        {
            Debug.LogWarning(
                "[ImamAudioCapture] لا يوجد مقطع مستخرج لحفظه."
            );

            return false;
        }

        try
        {
            byte[] wavBytes =
                CreatePcm16Wav(
                    lastExtractedChunk,
                    lastExtractedSampleRate,
                    lastExtractedChannels
                );

            lastSavedWavPath =
                Path.Combine(
                    Application.persistentDataPath,
                    testWavFileName
                );

            File.WriteAllBytes(
                lastSavedWavPath,
                wavBytes
            );

            Debug.Log(
                "[ImamAudioCapture] تم حفظ ملف WAV بنجاح:" +
                "\n" + lastSavedWavPath +
                "\nFile size: " +
                wavBytes.Length +
                " bytes"
            );

            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError(
                "[ImamAudioCapture] فشل حفظ WAV: " +
                exception.Message
            );

            return false;
        }
    }

    /// <summary>
    /// Sends queued WAV chunks one at a time and preserves
    /// the exact order in which they were captured.
    ///
    /// Recording and chunk extraction continue while this
    /// coroutine waits for the Quran server response.
    /// </summary>
    /// <remarks>
    /// Serializes queued Quran requests while capture continues. The queue head remains owned until the
    /// result/retry decision is known; stale capture generations and non-retryable admission failures
    /// must not replay audio into another session.
    /// </remarks>
    private IEnumerator SequentialUploadLoop(
        int sessionGeneration)
    {
        while (
            (isContinuousQueueRunning || isDrainingUploadQueue) &&
            sessionGeneration ==
            currentSessionGeneration
        )
        {
            // Nothing is ready yet.
            // Keep waiting without stopping microphone recording.
            if (uploadQueue.Count == 0)
            {
                if (isDrainingUploadQueue && !isContinuousQueueRunning)
                    break;
                yield return null;
                continue;
            }

            // Peek keeps the chunk inside the queue until
            // the server successfully processes it.
            QueuedAudioChunk chunkToUpload =
                uploadQueue.Peek();

            // Reject an item belonging to another session.
            if (chunkToUpload.sessionGeneration !=
                sessionGeneration)
            {
                Debug.LogWarning(
                    "[ImamAudioCapture] تم العثور على مقطع من جلسة قديمة." +
                    "\nSequence: " +
                    chunkToUpload.sequenceNumber
                );

                uploadQueue.Dequeue();
                continue;
            }

            int safeMaximumAttempts =
                Mathf.Max(
                    1,
                    maximumUploadRetries
                );

            bool uploadSucceeded = false;

            for (
                int attempt = 1;
                attempt <= safeMaximumAttempts;
                attempt++
            )
            {
                // Stop immediately if the broadcast session changed.
                if (!(isContinuousQueueRunning || isDrainingUploadQueue) ||
                    sessionGeneration !=
                    currentSessionGeneration)
                {
                    break;
                }

                bool attemptSucceeded = false;
                bool attemptRetryAllowed = true;

                queuedUploadCoroutine = StartCoroutine(
                    UploadQueuedChunk(
                        chunkToUpload,
                        sessionGeneration,
                        attempt,
                        (result, retryAllowed) =>
                        {
                            attemptSucceeded = result;
                            attemptRetryAllowed = retryAllowed;
                        }
                    )
                );
                yield return queuedUploadCoroutine;
                if (sessionGeneration == currentSessionGeneration)
                    queuedUploadCoroutine = null;

                // The session may have stopped while the
                // network request was being processed.
                if (!(isContinuousQueueRunning || isDrainingUploadQueue) ||
                    sessionGeneration !=
                    currentSessionGeneration)
                {
                    break;
                }

                if (attemptSucceeded)
                {
                    uploadSucceeded = true;
                    break;
                }

                // Non-retryable admission requires recovery or stopping, not skipping to a later request number.
                if (!attemptRetryAllowed)
                {
                    if (enableAzurePrayerPcm && isRecording)
                    { prayerFailed = true; CheckPrayerRecovery(); yield break; }
                    Debug.LogWarning("[AudioDrain] Non-retryable Azure admission; failed sequence retained. Sequence: "
                        + chunkToUpload.sequenceNumber);
                    break;
                }

                if (attempt <
                    safeMaximumAttempts)
                {
                    Debug.LogWarning(
                        "[ImamAudioCapture] ستتم إعادة محاولة رفع المقطع." +
                        "\nSequence: " +
                        chunkToUpload.sequenceNumber +
                        "\nNext attempt: " +
                        (attempt + 1) +
                        " of " +
                        safeMaximumAttempts
                    );

                    yield return
                        new WaitForSecondsRealtime(
                            Mathf.Max(
                                0f,
                                retryDelaySeconds
                            )
                        );
                }
            }

            // Session ended while the request was running.
            if (!(isContinuousQueueRunning || isDrainingUploadQueue) ||
                sessionGeneration !=
                currentSessionGeneration)
            {
                break;
            }

            if (uploadSucceeded)
            {
                // Remove the chunk only after successful processing.
                if (uploadQueue.Count > 0 &&
                    ReferenceEquals(
                        uploadQueue.Peek(),
                        chunkToUpload
                    ))
                {
                    uploadQueue.Dequeue();
                }

                Debug.Log(
                    "[ImamAudioCapture] اكتملت معالجة المقطع وانتقل النظام للتالي." +
                    "\nSequence: " +
                    chunkToUpload.sequenceNumber +
                    "\nRemaining queue count: " +
                    uploadQueue.Count
                );

                continue;
            }

            if (enableAzurePrayerPcm && isRecording)
            { prayerFailed = true; CheckPrayerRecovery(); yield break; }

            // Terminal rejection or exhausted retries: retain the same failed chunk.
            Debug.LogError("[ImamAudioCapture] Sequential upload stopped. Sequence: "
                + chunkToUpload.sequenceNumber + "; failed chunk retained without a successful response.");

            isContinuousQueueRunning = false;
            isDrainingUploadQueue = false;
            Debug.LogError("[AudioDrain] INCOMPLETE: failed sequence remains saved locally.");
            break;
        }

        if (sessionGeneration != currentSessionGeneration) yield break;
        sequentialUploadCoroutine = null;
        if (isDrainingUploadQueue)
        {
            if (uploadQueue.Count == 0)
            {
                Debug.Log("[AudioDrain] COMPLETE: all recorded WAV chunks received " +
                    "successful server responses. Safe to start another run.");
            }
            else
            {
                Debug.LogError("[AudioDrain] INCOMPLETE: " + uploadQueue.Count +
                    " unsent WAV(s). See AudioDebug~ before starting another run.");
            }
            isDrainingUploadQueue = false;
        }
        Debug.Log("[ImamAudioCapture] Sequential upload loop exited.");
    }
    /// <summary>
    /// Uploads one WAV chunk from the continuous queue.
    ///
    /// This method does not select or remove the chunk from the queue.
    /// The sequential upload loop will control that later.
    /// </summary>
    private static bool IsNonRetryableAzureAdmission(long statusCode, string responseText)
    {
        if (statusCode != 409 || string.IsNullOrEmpty(responseText)) return false;
        try
        {
            var response = Newtonsoft.Json.Linq.JObject.Parse(responseText);
            return (string)response["error"] == "AZURE_ADMISSION_FAILED"
                && response["retryable"]?.Type == Newtonsoft.Json.Linq.JTokenType.Boolean
                && (bool)response["retryable"] == false;
        }
        catch (Newtonsoft.Json.JsonException) { return false; }
    }

    /// <summary>
    /// Uploads one WAV with its original session/sequence and capture coordinates. Publication flags
    /// and authenticated generation headers bind Quran work to the admitted source ledger; response
    /// arrival time is not an acoustic boundary. Retry permission is returned to the existing queue
    /// owner.
    /// </summary>
    private IEnumerator UploadQueuedChunk(
        QueuedAudioChunk chunkToUpload,
        int sessionGeneration,
        int attemptNumber,
        Action<bool, bool> onComplete)
    {
        if (!IsRC1ContextReady)
        { onComplete?.Invoke(false, true); yield break; }
        if (chunkToUpload == null ||
            chunkToUpload.wavBytes == null ||
            chunkToUpload.wavBytes.Length == 0)
        {
            Debug.LogError(
                "[ImamAudioCapture] المقطع المطلوب رفعه فارغ."
            );

            onComplete?.Invoke(false, true);
            yield break;
        }

        if (string.IsNullOrWhiteSpace(serverBaseUrl))
        {
            Debug.LogError(
                "[ImamAudioCapture] رابط السيرفر فارغ."
            );

            onComplete?.Invoke(false, true);
            yield break;
        }

        string uploadUrl =
            serverBaseUrl
                .Trim()
                .TrimEnd('/');

        if (!uploadUrl.EndsWith(
                "/upload-audio-context",
                StringComparison.OrdinalIgnoreCase))
        {
            uploadUrl += "/upload-audio-context";
        }

        string uploadFileName =
            "imam_chunk_" +
            chunkToUpload.sequenceNumber +
            ".wav";

        List<IMultipartFormSection> formData =
            new List<IMultipartFormSection>
            {
                new MultipartFormFileSection(
                    "audio", chunkToUpload.wavBytes, uploadFileName, "audio/wav"),
                new MultipartFormDataSection("session_id", activeServerAudioSessionId),
                new MultipartFormDataSection("sequence_number",
                    chunkToUpload.sequenceNumber.ToString())
            };

        if (useServerQuranPublishing)
        {
            ImamRealtimeBroadcaster selectedPublisher = FindExistingQuranPublisher();
            // Ask for server publication only after registration has established its ownership.
            formData.Add(new MultipartFormDataSection("request_server_publication",
                serverPublishingRegistered ? "true" : "false"));
            string selectedMosque = rc1ContextRequired ? publishingMosqueId :
                (selectedPublisher != null ? selectedPublisher.SelectedMosqueId : "");
            // Unity rejects empty multipart sections; an omitted optional field
            // has the same server default. RC1 uses its admitted mosque identity.
            if (!string.IsNullOrEmpty(selectedMosque))
                formData.Add(new MultipartFormDataSection("selected_mosque_id", selectedMosque));
            // Drain requests may finish processing after capture stops without requesting new Quran publication.
            formData.Add(new MultipartFormDataSection("publish_quran",
                isRecording && isContinuousQueueRunning ? "true" : "false"));
        }

        float uploadStartRealtime =
            Time.realtimeSinceStartup;

        float queueWaitingSeconds =
            uploadStartRealtime -
            chunkToUpload.capturedRealtime;

        Debug.Log(
            "[ImamAudioCapture] بدء رفع مقطع من الطابور." +
            "\nSequence: " +
            chunkToUpload.sequenceNumber +
            "\nAttempt: " +
            attemptNumber +
            "\nQueue waiting time: " +
            queueWaitingSeconds.ToString("F2") +
            " seconds" +
            "\nQueue count: " +
            uploadQueue.Count
        );

        using (
            UnityWebRequest request =
                UnityWebRequest.Post(
                    uploadUrl,
                    formData
                )
        )
        {
            // Bind the WAV start to the microphone timeline already sent through the parallel PCM connection.
            if (enableAzurePrayerPcm) request.SetRequestHeader("X-Quran-Capture-Start", chunkToUpload.startAudioFrame.ToString(System.Globalization.CultureInfo.InvariantCulture));

            if (useServerQuranPublishing)
                request.SetRequestHeader("Authorization", publishingRegistrationAttempted
                    ? publishingAuthorization : "Bearer " + PlayerPrefs.GetString("access_token", ""));
            // Once registered, send the scoped session capability together with its original authorization.
            if (publishingRegistrationAttempted && !string.IsNullOrEmpty(publishingCapability))
            {
                request.SetRequestHeader("Authorization", publishingAuthorization);
                request.SetRequestHeader("X-Quran-Session", publishingCapability);
            }
            // Identify the backend transport lifetime so delayed uploads cannot cross a recovery boundary.
            request.SetRequestHeader("X-Prayer-Generation", prayerTransportGeneration.ToString());
            request.timeout =
                Mathf.Max(
                    30,
                    uploadTimeoutSeconds
                );

            activeQueuedUploadRequest = request;
            yield return request.SendWebRequest();
            if (ReferenceEquals(activeQueuedUploadRequest, request))
                activeQueuedUploadRequest = null;

            // The recording session may have stopped or restarted
            // while this request was processing.
            if (sessionGeneration !=
                currentSessionGeneration)
            {
                Debug.Log(
                    "[ImamAudioCapture] تم تجاهل رد مقطع من جلسة قديمة." +
                    "\nSequence: " +
                    chunkToUpload.sequenceNumber
                );

                onComplete?.Invoke(true, false);
                yield break;
            }

            if (request.result !=
                UnityWebRequest.Result.Success)
            {
                // Authorization failure is terminal for automatic recovery; reconnecting cannot restore missing permission.
                if (enableAzurePrayerPcm && (request.responseCode == 401 || request.responseCode == 403))
                {
                    prayerFailed = true; prayerRecoveryBlocked = true;
                    DisposePrayerPcm();
                    Debug.LogError("[PrayerRecovery] Authorization unavailable; automatic recovery blocked.");
                    onComplete?.Invoke(false, false); yield break;
                }
                Debug.LogError(
                    "[ImamAudioCapture] فشل رفع مقطع الطابور." +
                    "\nSequence: " +
                    chunkToUpload.sequenceNumber +
                    "\nAttempt: " +
                    attemptNumber +
                    "\nHTTP Code: " +
                    request.responseCode +
                    "\nError: " +
                    request.error +
                    "\nResponse: " +
                    request.downloadHandler.text
                );

                onComplete?.Invoke(false, !IsNonRetryableAzureAdmission(
                    request.responseCode, request.downloadHandler.text));
                yield break;
            }

            string responseText =
                request.downloadHandler.text;

            QuranUploadResponse response;

            try
            {
                response =
                    JsonUtility.FromJson<QuranUploadResponse>(
                        responseText
                    );
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    "[ImamAudioCapture] تعذر قراءة رد مقطع الطابور." +
                    "\nSequence: " +
                    chunkToUpload.sequenceNumber +
                    "\nError: " +
                    exception.Message
                );

                onComplete?.Invoke(false, true);
                yield break;
            }

            if (response == null ||
                !response.success)
            {
                Debug.LogError(
                    "[ImamAudioCapture] السيرفر رفض مقطع الطابور." +
                    "\nSequence: " +
                    chunkToUpload.sequenceNumber +
                    "\nServer error: " +
                    (
                        response != null
                            ? response.error
                            : "null response"
                    )
                );

                onComplete?.Invoke(false, true);
                yield break;
            }

            float roundTripSeconds =
                Time.realtimeSinceStartup -
                uploadStartRealtime;

            Debug.Log(
                "[ImamAudioCapture] نجح رفع مقطع الطابور." +
                "\nSequence: " +
                chunkToUpload.sequenceNumber +
                "\nQueue waiting time: " +
                queueWaitingSeconds.ToString("F2") +
                " seconds" +
                "\nInference seconds: " +
                response.inference_seconds.ToString("F2") +
                "\nTotal seconds (server): " +
                response.total_seconds.ToString("F2") +
                "\nRound-trip seconds (Unity): " +
                roundTripSeconds.ToString("F2")
            );

            HandleQuranServerResponse(
                responseText, sessionGeneration
            );

            onComplete?.Invoke(true, false);
        }
    }
    private IEnumerator UploadLastExtractedWav()
    {
        if (rc1ContextRequired)
        { Debug.LogWarning("[PrayerContext] Legacy single-WAV upload disabled; use the admitted Broadcast TEST flow."); yield break; }
        if (isUploadingTestChunk)
        {
            yield break;
        }

        if (string.IsNullOrWhiteSpace(serverBaseUrl))
        {
            Debug.LogError(
                "[ImamAudioCapture] رابط السيرفر فارغ."
            );

            yield break;
        }

        if (string.IsNullOrEmpty(lastSavedWavPath) ||
            !File.Exists(lastSavedWavPath))
        {
            Debug.LogError(
                "[ImamAudioCapture] ملف WAV غير موجود للإرسال."
            );

            yield break;
        }

        byte[] wavBytes;

        try
        {
            wavBytes =
                File.ReadAllBytes(
                    lastSavedWavPath
                );
        }
        catch (Exception exception)
        {
            Debug.LogError(
                "[ImamAudioCapture] فشل قراءة ملف WAV: " +
                exception.Message
            );

            yield break;
        }

        string uploadUrl =
            serverBaseUrl
                .Trim()
                .TrimEnd('/');

        if (!uploadUrl.EndsWith(
                "/upload-audio",
                StringComparison.OrdinalIgnoreCase))
        {
            uploadUrl +=
                "/upload-audio";
        }

        string uploadFileName =
            "imam_test_" +
            DateTime.UtcNow.ToString(
                "yyyyMMdd_HHmmss"
            ) +
            ".wav";

        List<IMultipartFormSection> formData =
            new List<IMultipartFormSection>
            {
                new MultipartFormFileSection(
                    "audio",
                    wavBytes,
                    uploadFileName,
                    "audio/wav"
                )
            };

        isUploadingTestChunk = true;

        Debug.Log(
            "[ImamAudioCapture] جاري إرسال المقطع للسيرفر..." +
            "\nURL: " + uploadUrl +
            "\nField name: audio" +
            "\nFilename: " + uploadFileName +
            "\nSize: " + wavBytes.Length + " bytes"
        );

        using (
            UnityWebRequest request =
                UnityWebRequest.Post(
                    uploadUrl,
                    formData
                )
        )
        {
            request.timeout =
                Mathf.Max(
                    30,
                    uploadTimeoutSeconds
                );

            yield return request.SendWebRequest();

            isUploadingTestChunk = false;

            if (request.result !=
                UnityWebRequest.Result.Success)
            {
                Debug.LogError(
                    "[ImamAudioCapture] فشل إرسال المقطع." +
                    "\nHTTP Code: " +
                    request.responseCode +
                    "\nError: " +
                    request.error +
                    "\nResponse: " +
                    request.downloadHandler.text
                );

                yield break;
            }

            string responseText =
                request.downloadHandler.text;

            Debug.Log(
                "[ImamAudioCapture] نجح إرسال المقطع للسيرفر." +
                "\nHTTP Code: " +
                request.responseCode +
                "\nServer response:" +
                "\n" + responseText
            );

            HandleQuranServerResponse(
                responseText
            );
        }
    }

    /// <summary>
    /// Parses processing diagnostics and safe display results without treating the raw hypothesis or
    /// shadow Locator diagnostics as confirmed Quran. Local acceptance/preview and invocation of a
    /// publisher do not establish Worshipper delivery; per-fragment ownership controls any fallback
    /// send.
    /// </summary>
    private void HandleQuranServerResponse(
     string responseText, int publicationGeneration = -1)
    {
        if (string.IsNullOrWhiteSpace(responseText))
        {
            Debug.LogWarning(
                "[ImamAudioCapture] رد السيرفر فارغ."
            );

            return;
        }

        QuranUploadResponse response;

        try
        {
            response =
                JsonUtility.FromJson<QuranUploadResponse>(
                    responseText
                );
        }
        catch (Exception exception)
        {
            Debug.LogError(
                "[ImamAudioCapture] تعذر قراءة JSON:" +
                "\n" + exception.Message +
                "\nRaw response:" +
                "\n" + responseText
            );

            return;
        }

        if (response == null)
        {
            Debug.LogError(
                "[ImamAudioCapture] تعذر تحويل رد السيرفر."
            );

            return;
        }

        if (!response.success)
        {
            Debug.LogError(
                "[ImamAudioCapture] السيرفر أعاد فشلًا:" +
                "\nError: " +
                (
                    string.IsNullOrWhiteSpace(response.error)
                        ? "[EMPTY]"
                        : response.error
                )
            );

            return;
        }

        // Raw ASR text is printed for diagnosis only.
        // Never send this value to the glasses.
        Debug.Log(
            "[ImamAudioCapture] انتهت معالجة FastConformer." +
            "\nTranscription: " +
            (
                string.IsNullOrWhiteSpace(
                    response.transcription
                )
                    ? "[EMPTY]"
                    : response.transcription
            ) +
            "\nAudio RMS: " +
            response.audio_rms.ToString("F6") +
            "\nInference seconds: " +
            response.inference_seconds.ToString("F2") +
            "\nTotal seconds: " +
            response.total_seconds.ToString("F2") +
            "\nAudio context epoch: " + response.buffer_epoch +
            " | Verified ayah boundary: " + response.ayah_buffer_committed +
            " | Inference window capped: " + response.inference_context_truncated +
            " | Quran word cursor: " + response.word_cursor_surah + ":" + response.word_cursor_ayah +
            " | Confirmed verse words: " + response.confirmed_word_count +
            "\n[Adaptive Rolling] Window: " + response.inference_window_seconds.ToString("F2") +
            "s | Mode: " + response.inference_window_mode +
            " | Pending updates: " + response.no_new_word_updates +
            " | Emitted offset: " + response.emitted_word_cursor
        );

        // Shadow-mode Continuous Quran Locator diagnostics.
        // This result is for evaluation only and must never be sent
        // to the worshipper or used to replace the existing safety gate.
        if (response.experimental_span != null)
        {
            QuranContinuousSpan span =
                response.experimental_span;

            Debug.Log(
                "[ImamAudioCapture] نتيجة Continuous Locator التجريبية." +
                "\nStart Surah: " +
                span.start_surah +
                "\nStart Ayah: " +
                span.start_ayah +
                "\nStart Word: " +
                span.start_word +
                "\nEnd Surah: " +
                span.end_surah +
                "\nEnd Ayah: " +
                span.end_ayah +
                "\nEnd Word: " +
                span.end_word +
                "\nMatched Words: " +
                span.matched_word_count +
                "\nTotal Input Words: " +
                span.total_input_words +
                "\nInput Start Word: " +
                span.input_start_word +
                "\nSkipped Input Words: " +
                span.skipped_input_words
            );
        }
        else if (!string.IsNullOrWhiteSpace(
                     response.experimental_span_error))
        {
            Debug.LogWarning(
                "[ImamAudioCapture] خطأ في Continuous Locator:" +
                "\n" +
                response.experimental_span_error
            );
        }
        else
        {
            Debug.Log(
                "[ImamAudioCapture] Continuous Locator " +
                "لم يجد تطابقًا لهذا المقطع."
            );
        }

        if (response.messages == null ||
            response.messages.Length == 0)
        {
            Debug.LogWarning(
                "[ImamAudioCapture] السيرفر لم يُرجع messages."
            );

            return;
        }

        foreach (
            QuranServerMessage message
            in response.messages
        )
        {
            if (message == null)
            {
                continue;
            }

            bool safeToDisplay =
                string.Equals(
                    message.safety,
                    "SAFE_TO_DISPLAY",
                    StringComparison.OrdinalIgnoreCase
                );

            string diagnosticDetails =
                "\nMatched Surah: " + message.surah +
                "\nMatched Ayah: " + message.ayah +
                "\nMatched Text: " +
                (
                    string.IsNullOrWhiteSpace(message.text)
                        ? "[EMPTY]"
                        : message.text
                ) +
                "\nScore: " +
                message.score.ToString("F2") +
                "\nOverlap Count: " +
                message.overlap_count +
                "\nDisplay Mode: " + message.display_mode +
                " | Word span: [" + message.matched_start_word + ", " + message.matched_end_word + ")" +
                "\nDecision: " +
                (
                    string.IsNullOrWhiteSpace(message.decision)
                        ? "[EMPTY]"
                        : message.decision
                ) +
                "\nSafety: " +
                (
                    string.IsNullOrWhiteSpace(message.safety)
                        ? "[EMPTY]"
                        : message.safety
                ) +
                "\nSafety Reason: " +
                (
                    string.IsNullOrWhiteSpace(
                        message.safety_reason
                    )
                        ? "[EMPTY]"
                        : message.safety_reason
                ) +
                "\nTracker Reason: " +
                (
                    string.IsNullOrWhiteSpace(
                        message.tracker_reason
                    )
                        ? "[EMPTY]"
                        : message.tracker_reason
                ) +
                "\nMessage Transcription: " +
                (
                    string.IsNullOrWhiteSpace(
                        message.transcription
                    )
                        ? "[EMPTY]"
                        : message.transcription
                );

            if (safeToDisplay &&
                !string.IsNullOrWhiteSpace(message.text))
            {
                // Exact measurement endpoint: this is when Unity's existing
                // SAFE_TO_DISPLAY branch accepts text. NOT yet AR rendering.
                double safeDisplayUnityClock = Time.realtimeSinceStartupAsDouble;
                double safeDisplayAudioTime = latencyClockReady
                    ? safeDisplayUnityClock - latencyMicTimeZero : -1.0;
                Debug.Log("[LATENCY_SAFE] " +
                    "t_safe_audio_s=" + safeDisplayAudioTime.ToString("F6", System.Globalization.CultureInfo.InvariantCulture) +
                    " surah=" + message.surah + " ayah=" + message.ayah +
                    " word_start_index=" + message.matched_start_word +
                    " word_end_exclusive=" + message.matched_end_word +
                    " decision=" + message.decision +
                    " text=" + message.text);

                // Keep the existing acceptance check; publish only canonical server text.
                PublishAcceptedQuranResult(message, publicationGeneration);
                Debug.Log(
                    "[ImamAudioCapture] نتيجة قرآنية آمنة." +
                    diagnosticDetails
                );
            }
            else
            {
                // Rejected results must never be displayed.
                Debug.LogWarning(
                    "[ImamAudioCapture] النتيجة لن تُعرض." +
                    diagnosticDetails
                );
            }
        }
    }


    private ImamRealtimeBroadcaster FindExistingQuranPublisher()
    {
        if (quranPublisher != null && quranPublisher.isActiveAndEnabled)
            return quranPublisher;
        quranPublisher = null;
        foreach (ImamRealtimeBroadcaster candidate in FindObjectsByType<ImamRealtimeBroadcaster>(FindObjectsSortMode.None))
        {
            if (!candidate.isActiveAndEnabled) continue;
            if (quranPublisher != null)
            {
                quranPublisher = null;
                Debug.LogError("[QuranPublish] Multiple active broadcasters; selected mosque is ambiguous.");
                return null;
            }
            quranPublisher = candidate;
        }
        return quranPublisher;
    }

    /// <summary>
    /// Honors the server result ownership before invoking a Unity fallback. Server ownership prevents
    /// duplication; unknown or skipped publication cannot be retried as a new send. Current capture and
    /// assigned broadcast ownership are rechecked, and the async-void sender offers no delivery
    /// acknowledgement to this caller.
    /// </summary>
    private void PublishAcceptedQuranResult(QuranServerMessage message, int publicationGeneration)
    {
        // Ownership is explicit per fragment; never suppress based only on the Inspector flag.
        if (message.publication_owner == "server")
        {
            Debug.Log("[QuranPublish] Python REST accepted this fragment; Unity will not duplicate it.");
            return;
        }
        if (message.publication_owner == "unknown" || message.publication_owner == "skip")
        {
            if (message.publication_owner == "unknown")
                Debug.LogError("[QuranPublish] Python send outcome uncertain: " + message.publication_error +
                    ". No duplicate retry; stop/start and inspect server logs.");
            return;
        }
        if (!string.IsNullOrEmpty(message.publication_error))
            Debug.LogWarning("[QuranPublish] Explicit Unity fallback before server send: " + message.publication_error);
        string context = "generation=" + publicationGeneration + " surah=" + message.surah +
            " ayah=" + message.ayah + " span=[" + message.matched_start_word + "," +
            message.matched_end_word + ") chars=" + message.text.Length;
        Debug.Log("[QuranPublish] Accepted server result: " + context);

        // Stop still drains HTTP, but drained/manual/old-run results cannot publish.
        if (publicationGeneration != currentSessionGeneration ||
            !isActiveAndEnabled || !isRecording || !isContinuousQueueRunning)
        {
            Debug.Log("[QuranPublish] Skipped: capture stopped or result is not from the current continuous run. " + context);
            return;
        }

        // Retain the existing assigned-capture ownership; do not manage the session here.
        ImamBroadcastSessionManager session = GetComponent<ImamBroadcastSessionManager>();
        if (session == null || !session.isActiveAndEnabled || session.imamAudioCapture != this)
        {
            Debug.LogWarning("[QuranPublish] Skipped: this is not the session's assigned active capture. " + context);
            return;
        }

        try
        {
            if (quranPublisher == null || !quranPublisher.isActiveAndEnabled)
            {
                ImamRealtimeBroadcaster[] publishers = FindObjectsByType<ImamRealtimeBroadcaster>(FindObjectsSortMode.None);
                quranPublisher = null;
                foreach (ImamRealtimeBroadcaster candidate in publishers)
                {
                    if (!candidate.isActiveAndEnabled) continue;
                    if (quranPublisher != null)
                    {
                        quranPublisher = null;
                        Debug.LogError("[QuranPublish] Publisher ambiguous: multiple active broadcasters. " + context);
                        return;
                    }
                    quranPublisher = candidate;
                }
            }

            if (quranPublisher == null)
            {
                Debug.LogWarning("[QuranPublish] Publisher unavailable: no active ImamRealtimeBroadcaster. " + context);
                return;
            }
            Debug.Log("[QuranPublish] Publisher available: " + quranPublisher.name + ". Socket readiness is checked by the existing broadcaster.");

            BroadcastPacket packet = new BroadcastPacket
            {
                action = "SHOW_QURAN",
                text = message.text,
                // Tracking metadata is unknown here; do not fabricate a legacy prayer state.
                currentState = ""
            };
            string packetJson = JsonUtility.ToJson(packet);
            Debug.Log("[QuranPublish] Packet prepared: action=SHOW_QURAN currentState=<unknown> " + context);
            // Preserve every accepted progressive update, including legitimate repeated text.
            // This async-void API exposes no completion/acknowledgement to this caller.
            Debug.Log("[QuranPublish] Publication attempt: BroadcastPrayerPacket. " + context);
            quranPublisher.BroadcastPrayerPacket(packetJson);
        }
        catch (Exception exception)
        {
            // Asynchronous errors inside the broadcaster cannot be caught by this caller.
            Debug.LogError("[QuranPublish] Packet preparation/invocation failed: " + exception + " " + context);
        }
    }
    public void PlayLastExtractedWav()
    {
        if (string.IsNullOrEmpty(
            lastSavedWavPath))
        {
            Debug.LogWarning(
                "[ImamAudioCapture] لا يوجد ملف WAV محفوظ لتشغيله."
            );

            return;
        }

        if (!File.Exists(lastSavedWavPath))
        {
            Debug.LogError(
                "[ImamAudioCapture] ملف WAV غير موجود:" +
                "\n" + lastSavedWavPath
            );

            return;
        }

        if (audioSource == null)
        {
            audioSource =
                GetComponent<AudioSource>();
        }

        if (audioSource == null)
        {
            Debug.LogError(
                "[ImamAudioCapture] أضيفي Audio Source " +
                "واربطيه في Inspector أولًا."
            );

            return;
        }

        StartCoroutine(
            LoadAndPlayWav(
                lastSavedWavPath
            )
        );
    }

    private IEnumerator LoadAndPlayWav(
        string filePath)
    {
        string fileUri =
            new Uri(filePath).AbsoluteUri;

        using (
            UnityWebRequest request =
                UnityWebRequestMultimedia
                    .GetAudioClip(
                        fileUri,
                        AudioType.WAV
                    )
        )
        {
            yield return request.SendWebRequest();

            if (request.result !=
                UnityWebRequest.Result.Success)
            {
                Debug.LogError(
                    "[ImamAudioCapture] فشل تحميل WAV: " +
                    request.error
                );

                yield break;
            }

            AudioClip newClip =
                DownloadHandlerAudioClip
                    .GetContent(request);

            if (newClip == null)
            {
                Debug.LogError(
                    "[ImamAudioCapture] AudioClip was null."
                );

                yield break;
            }

            if (loadedWavClip != null)
            {
                Destroy(loadedWavClip);
            }

            loadedWavClip =
                newClip;

            audioSource.Stop();
            audioSource.clip =
                loadedWavClip;

            audioSource.Play();

            Debug.Log(
                "[ImamAudioCapture] تشغيل ملف WAV المستخرج." +
                "\nLength: " +
                loadedWavClip.length.ToString("F2") +
                " seconds" +
                "\nChannels: " +
                loadedWavClip.channels +
                "\nFrequency: " +
                loadedWavClip.frequency
            );
        }
    }

    /// <summary>
    /// Encodes captured samples into the existing PCM16 WAV request format. Encoding changes
    /// representation only; it must not manufacture overlap, resample the capture clock implicitly or
    /// become Quran evidence.
    /// </summary>
    private byte[] CreatePcm16Wav(
        float[] samples,
        int wavSampleRate,
        int channels)
    {
        const short bitsPerSample = 16;
        const short pcmFormat = 1;

        int safeChannels =
            Mathf.Max(1, channels);

        int bytesPerSample =
            bitsPerSample / 8;

        int audioDataSize =
            samples.Length *
            bytesPerSample;

        int byteRate =
            wavSampleRate *
            safeChannels *
            bytesPerSample;

        short blockAlign =
            (short)(
                safeChannels *
                bytesPerSample
            );

        using (
            MemoryStream memoryStream =
                new MemoryStream(
                    44 + audioDataSize
                )
        )
        using (
            BinaryWriter writer =
                new BinaryWriter(
                    memoryStream
                )
        )
        {
            writer.Write(
                Encoding.ASCII.GetBytes(
                    "RIFF"
                )
            );

            writer.Write(
                36 + audioDataSize
            );

            writer.Write(
                Encoding.ASCII.GetBytes(
                    "WAVE"
                )
            );

            writer.Write(
                Encoding.ASCII.GetBytes(
                    "fmt "
                )
            );

            writer.Write(16);
            writer.Write(pcmFormat);

            writer.Write(
                (short)safeChannels
            );

            writer.Write(wavSampleRate);
            writer.Write(byteRate);
            writer.Write(blockAlign);
            writer.Write(bitsPerSample);

            writer.Write(
                Encoding.ASCII.GetBytes(
                    "data"
                )
            );

            writer.Write(audioDataSize);

            foreach (float sample in samples)
            {
                float clampedSample =
                    Mathf.Clamp(
                        sample,
                        -1f,
                        1f
                    );

                short pcmSample;

                // Use the asymmetric signed PCM16 range to avoid overflowing positive full-scale samples.
                if (clampedSample < 0f)
                {
                    pcmSample =
                        (short)(
                            clampedSample *
                            32768f
                        );
                }
                else
                {
                    pcmSample =
                        (short)(
                            clampedSample *
                            32767f
                        );
                }

                writer.Write(pcmSample);
            }

            writer.Flush();

            return memoryStream.ToArray();
        }
    }

    private void LogLatencyAudioChunk(QueuedAudioChunk chunk)
    {
        if (chunk == null || micClip == null || micClip.frequency <= 0) return;
        double rate = micClip.frequency;
        Debug.Log("[LATENCY_CHUNK] " +
            "seq=" + chunk.sequenceNumber +
            " audio_start_s=" + (chunk.startAudioFrame / rate).ToString("F6", System.Globalization.CultureInfo.InvariantCulture) +
            " audio_end_s=" + (chunk.endAudioFrame / rate).ToString("F6", System.Globalization.CultureInfo.InvariantCulture) +
            " wav=chunk_" + chunk.sequenceNumber.ToString("D4") + ".wav");
    }

    private void ResetRecordingTracking()
    {
        latencyClockReady = false;
        latencyMicTimeZero = 0;
        latencyLastExtractedStartFrame = 0;
        latencyLastExtractedEndFrame = 0;
        lastObservedMicPosition = 0;
        totalRecordedFrames = 0;
        nextChunkStartFrame = 0;
        extractedChunkCount = 0;

        waitingForSpeechStart =
            alignFirstChunkToSpeech;

        speechSearchFrame = 0;
        consecutiveSpeechWindowCount = 0;

        lastExtractedChunk = null;
        lastExtractedSampleRate = sampleRate;
        lastExtractedChannels = 1;
        lastSavedWavPath = "";
        uploadQueue.Clear();
        nextChunkSequenceNumber = 1;
    }

    private void OnDestroy()
    {
        CancelPrayerRecovery();
        DisposePrayerPcm();
        CancelRC1Preparation();
        if (activeQueuedUploadRequest != null || queuedUploadCoroutine != null ||
            sequentialUploadCoroutine != null || uploadQueue.Count > 0)
            StopContinuousQueue(clearQueuedChunks: true);
        if (!string.IsNullOrEmpty(micDevice) &&
            Microphone.IsRecording(micDevice))
        {
            Microphone.End(micDevice);
        }

        if (loadedWavClip != null)
        {
            Destroy(loadedWavClip);
        }
    }
    [Header("Unified Server RC1 (enable only after deployment)")]
    [SerializeField] private bool enableUnifiedRC1PrayerContext = false;
    public bool UnifiedRC1PrayerContextEnabled => enableUnifiedRC1PrayerContext;
    private bool rc1ContextRequired;
    private string rc1ReadyAudioId = "", rc1ReadyBroadcastId = "";
    private int rc1Generation;
    private bool rc1ContextRequestInProgress;
    private UnityWebRequest rc1Request;
    private UnityWebRequest rc1ResetRequest;
    public bool IsRC1ContextReady => !rc1ContextRequired ||
        (!string.IsNullOrEmpty(rc1ReadyAudioId) && rc1ReadyAudioId == activeServerAudioSessionId &&
         rc1ReadyBroadcastId == publishingBroadcastSessionId && serverPublishingRegistered);

    private void CancelRC1Preparation()
    {
        if (!isRecording && !isStarting) DisposePrayerPcm();
        rc1Generation++;
        if (rc1Request != null) rc1Request.Abort();
        if (rc1ResetRequest != null)
        {
            rc1ResetRequest.Abort();
            rc1ResetRequest = null;
            isResettingServerSession = false;
            isServerPreparing = false;
            isServerReady = false;
        }
        // Keep acknowledged context during the existing audio-drain lifecycle.
    }

    private bool RC1AttemptMatches(int generation, string sid, string bid)
    {
        return generation == rc1Generation && activeServerAudioSessionId == sid &&
            publishingAudioSessionId == sid && publishingBroadcastSessionId == bid &&
            serverPublishingRegistered && !publishingRegistrationCancelled;
    }

    // Never called when the explicit deployment gate is disabled.
    /// <summary>
    /// Checks that the deployed endpoint advertises the exact supported prayer/context and audio-
    /// transport capabilities before startup proceeds. A reachable HTTP server alone is insufficient
    /// compatibility evidence.
    /// </summary>
    public IEnumerator VerifyUnifiedRC1Capabilities(Action<bool, string> done)
    {
        if (!rc1ContextRequired) { done(true, null); yield break; }
        if (!useServerQuranPublishing) { done(false, "RC1 requires server Quran publication registration."); yield break; }
        int generation = rc1Generation;
        using (var request = UnityWebRequest.Get(serverBaseUrl.Trim().TrimEnd('/') + "/prayer-state-capabilities"))
        {
            rc1Request = request;
            request.timeout = 10;
            try
            {
                yield return request.SendWebRequest();
                if (generation != rc1Generation) { done(false, "RC1 preflight cancelled."); yield break; }
                Newtonsoft.Json.Linq.JObject reply = null;
                if (request.result == UnityWebRequest.Result.Success)
                    try { reply = Newtonsoft.Json.Linq.JObject.Parse(request.downloadHandler.text); } catch (Exception) { }
                bool ok = reply != null && reply["enabled"]?.Type == Newtonsoft.Json.Linq.JTokenType.Boolean && (bool)reply["enabled"] &&
                    (string)reply["releaseId"] == "unified-server-rc1-staging-20261027" &&
                    (string)reply["referenceRevision"] == "a5d82009d7e462cb8d68c5e3e3fa5b0075f3e24c" &&
                    (!enableAzurePrayerPcm || (string)reply["prayerAudioTransport"] == "PCM16_MONO_16000_WEBSOCKET");
                done(ok, ok ? null : "RC1 capabilities unavailable/mismatched. Keep RC1 disabled on Baseline.");
            }
            finally { if (rc1Request == request) rc1Request = null; }
        }
    }

    private static bool HasAcknowledgedPrayerStructure(Newtonsoft.Json.Linq.JObject reply, string requestedStructureMode)
    {
        if (reply == null) return false;
        var acknowledgedMode = reply["structureMode"];
        // Existing deployments omit this additive field for PLANNED sessions.
        if (requestedStructureMode == "PLANNED")
            return acknowledgedMode == null ||
                (acknowledgedMode.Type == Newtonsoft.Json.Linq.JTokenType.String && (string)acknowledgedMode == "PLANNED");
        return requestedStructureMode == "OPEN_ENDED" &&
            acknowledgedMode?.Type == Newtonsoft.Json.Linq.JTokenType.String && (string)acknowledgedMode == "OPEN_ENDED" &&
            reply["group_count"]?.Type == Newtonsoft.Json.Linq.JTokenType.Null;
    }

    /// <summary>
    /// Initializes the immutable context using the registered audio/broadcast identity and the same
    /// authenticated proof on permitted retries. The acknowledgement must agree on identity, structure
    /// and recognizer readiness; the prayer PCM connection is established before capture may start.
    /// Stale or cancelled generations cannot install readiness.
    /// </summary>
    public IEnumerator InitializeServerPrayerContext(string contextJson, Action<bool, string> done)
    {
        if (!rc1ContextRequired) { done(false, "RC1 deployment gate is disabled."); yield break; }
        if (rc1ContextRequestInProgress) { done(false, "Prayer Context request already running."); yield break; }
        string sid = publishingAudioSessionId, bid = publishingBroadcastSessionId;
        int generation = rc1Generation;
        if (string.IsNullOrEmpty(sid) || string.IsNullOrEmpty(bid) ||
            !RC1AttemptMatches(generation, sid, bid))
        { done(false, "Exact active Broadcast registration required."); yield break; }
        if (rc1ReadyAudioId == sid)
        { done(false, "Context already initialized; restart audio session to change it."); yield break; }
        string expectedMode = null, expectedStructureMode = null;
        string expectedPrayerName = null;
        bool expectedNightPrayer = false;
        try
        {
            var envelope = Newtonsoft.Json.Linq.JObject.Parse(contextJson);
            expectedMode = (string)envelope["mode"];
            expectedStructureMode = (string)envelope["structureMode"] ?? "PLANNED";
            expectedPrayerName = (string)envelope["context"]?["prayerName"];
            expectedNightPrayer = expectedPrayerName == "Taraweeh" || expectedPrayerName == "Qiyam";
        }
        catch (Exception) { }
        if (expectedMode != "PRAYER" && expectedMode != "TEST")
        { done(false, "Explicit PRAYER or TEST envelope required."); yield break; }
        if (expectedStructureMode != "PLANNED" && expectedStructureMode != "OPEN_ENDED")
        { done(false, "Invalid prayer structure mode."); yield break; }
        string authorization = publishingAuthorization, capability = publishingCapability;
        // Built from the exact string posted below; clock provenance is separate.
        var contextDiagnostic = PrayerContextDiagnostics.Sent(contextJson,
            RamadanEvaluationClock.IsEnabled, RamadanEvaluationClock.HasTestTime,
            RamadanEvaluationClock.Now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
        string submittedDigest = (string)contextDiagnostic["submitted_context_digest"];
        rc1ContextRequestInProgress = true;
        try
        {
            // Identical payload and identity on retry: RC1 initialization is idempotent.
            for (int attempt = 0; attempt < 2; attempt++)
            {
                if (!RC1AttemptMatches(generation, sid, bid))
                { done(false, "Broadcast changed before context initialization."); yield break; }
                var form = new WWWForm();
                form.AddField("session_id", sid);
                form.AddField("broadcast_session_id", bid);
                form.AddField("context_json", contextJson);
                Debug.Log("[PrayerContextSent] " + contextDiagnostic.ToString(Newtonsoft.Json.Formatting.None));
                using (var request = UnityWebRequest.Post(serverBaseUrl.Trim().TrimEnd('/') + "/initialize-prayer-context", form))
                {
                    rc1Request = request;
                    request.SetRequestHeader("Authorization", authorization);
                    request.SetRequestHeader("X-Quran-Session", capability);
                    request.timeout = 20;
                    try
                    {
                        yield return request.SendWebRequest();
                        if (!RC1AttemptMatches(generation, sid, bid))
                        { done(false, "Broadcast changed during context initialization."); yield break; }
                        Newtonsoft.Json.Linq.JObject reply = null;
                        try { reply = Newtonsoft.Json.Linq.JObject.Parse(request.downloadHandler.text); } catch (Exception) { }
                        bool ok = request.result == UnityWebRequest.Result.Success && reply != null && reply["success"]?.Type == Newtonsoft.Json.Linq.JTokenType.Boolean && (bool)reply["success"] &&
                            (string)reply["session_id"] == sid && (string)reply["broadcast_id"] == bid &&
                            !string.IsNullOrEmpty((string)reply["context_digest"]) &&
                            (string)reply["mode"] == expectedMode &&
                            HasAcknowledgedPrayerStructure(reply, expectedStructureMode) &&
                            (!expectedNightPrayer || ((int?)reply["nightPrayerBehaviorVersion"] == 1 &&
                                (int?)reply["duaSnapshotVersion"] == 1 &&
                                (string)reply["prayerName"] == expectedPrayerName &&
                                (string)reply["duaPolicy"] == "CONTEXTUAL_POST_RUKU_EXPLICIT_PHRASE")) &&
                            (!enableAzurePrayerPcm || (bool?)reply["azure_recognizer_started"] == true);
                        Debug.Log("[PrayerContextAck] " + PrayerContextDiagnostics.Ack(reply, submittedDigest, ok,
                            request.responseCode).ToString(Newtonsoft.Json.Formatting.None));
                        if (ok)
                        {
                            rc1ReadyAudioId = sid; rc1ReadyBroadcastId = bid;
                            Debug.Log("[PrayerContext] Exact audio/Broadcast context acknowledged before microphone.");
                            bool pcmReady = false;
                            yield return ConnectPrayerPcm(okPcm => pcmReady = okPcm);
                            if (!RC1AttemptMatches(generation, sid, bid)) { done(false, "Broadcast changed during PCM startup."); yield break; }
                            if (!pcmReady) { rc1ReadyAudioId = rc1ReadyBroadcastId = ""; done(false, "Prayer PCM stream unavailable."); yield break; }
                            done(true, null); yield break;
                        }
                        bool retry = request.result == UnityWebRequest.Result.ConnectionError ||
                            request.responseCode == 408 || request.responseCode == 429 || request.responseCode >= 500;
                        if (!retry || attempt == 1)
                        { done(false, "Prayer Context rejected/unconfirmed (HTTP " + request.responseCode + ")."); yield break; }
                    }
                    finally { if (rc1Request == request) rc1Request = null; }
                }
                yield return new WaitForSecondsRealtime(0.5f);
            }
        }
        finally { rc1ContextRequestInProgress = false; }
    }

}

// Pure initialization diagnostics, kept in the existing capture script. Never
// include credentials, database ownership IDs, audio, or speech in these records.
internal static class PrayerContextDiagnostics
{
    private static void Fields(Newtonsoft.Json.Linq.JObject source, Newtonsoft.Json.Linq.JObject target,
        string names, string prefix, Newtonsoft.Json.Linq.JArray missing)
    {
        foreach (string name in names.Split(','))
        {
            Newtonsoft.Json.Linq.JToken value;
            if (source != null && source.TryGetValue(name, out value))
                target[name] = value is Newtonsoft.Json.Linq.JValue ? value.DeepClone() : new Newtonsoft.Json.Linq.JValue("INVALID_" + value.Type);
            else missing.Add(prefix + name);
        }
    }

    internal static Newtonsoft.Json.Linq.JObject Sent(string raw, bool simulation, bool timeOverride, string effectiveDate)
    {
        string digest;
        using (var sha = System.Security.Cryptography.SHA256.Create())
            digest = System.BitConverter.ToString(sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes(raw))).Replace("-", "").ToLowerInvariant();
        var envelope = Newtonsoft.Json.Linq.JObject.Parse(raw);
        var context = envelope["context"] as Newtonsoft.Json.Linq.JObject;
        var missing = new Newtonsoft.Json.Linq.JArray();
        var submitted = new Newtonsoft.Json.Linq.JObject();
        Fields(envelope, submitted, "mode,broadcastIntent,structureMode,structureIntent,planLoadStatus,duaPolicy,tilawahPolicy", "", missing);
        var prayer = new Newtonsoft.Json.Linq.JObject();
        Fields(context, prayer, "prayerName,prayerId,gregorianDate,hasPrayer,hasPlan,tasleemCount,mainRakahCount,totalRakahCount", "context.", missing);
        var rows = context?["rakahs"] as Newtonsoft.Json.Linq.JArray;
        var ordered = new Newtonsoft.Json.Linq.JArray();
        bool witr=false, shaf=false;
        var mainGroups = new System.Collections.Generic.HashSet<string>();
        if (rows != null) foreach (var row in rows)
        {
            var r = row as Newtonsoft.Json.Linq.JObject;
            var projected = new Newtonsoft.Json.Linq.JObject();
            string path = "context.rakahs[" + ordered.Count + "].";
            Fields(r, projected, "section,tasleemNumber,rakahNumber", path, missing);
            string section = r?["section"]?.Type == Newtonsoft.Json.Linq.JTokenType.String ? (string)r["section"] : null;
            witr |= section == "witr"; shaf |= section == "shaf";
            if (section == "main") mainGroups.Add(r?["tasleemNumber"]?.ToString(Newtonsoft.Json.Formatting.None) ?? "MISSING");
            var recitations = r?["recitations"] as Newtonsoft.Json.Linq.JArray;
            if (recitations != null)
            {
                var ranges = new Newtonsoft.Json.Linq.JArray();
                foreach (var recitation in recitations)
                {
                    var range = new Newtonsoft.Json.Linq.JObject();
                    Fields(recitation as Newtonsoft.Json.Linq.JObject, range, "surahId,startAyah,endAyah", path + "recitations[" + ranges.Count + "].", missing);
                    ranges.Add(range);
                }
                projected["recitations"] = ranges;
            }
            else if (r != null && r["recitations"] != null) projected["recitations"] = r["recitations"] is Newtonsoft.Json.Linq.JValue ? r["recitations"].DeepClone() : new Newtonsoft.Json.Linq.JValue("INVALID_" + r["recitations"].Type);
            else missing.Add(path + "recitations");
            ordered.Add(projected);
        }
        if (rows != null) prayer["rakahs"] = ordered;
        else if (context != null && context["rakahs"] != null) prayer["rakahs"] = context["rakahs"] is Newtonsoft.Json.Linq.JValue ? context["rakahs"].DeepClone() : new Newtonsoft.Json.Linq.JValue("INVALID_" + context["rakahs"].Type);
        else missing.Add("context.rakahs");
        if (context != null) submitted["context"] = prayer;
        else if (envelope["context"] is Newtonsoft.Json.Linq.JValue) submitted["context"] = envelope["context"].DeepClone();
        else missing.Add("context");
        return new Newtonsoft.Json.Linq.JObject {
            ["diagnostic_id"] = digest.Substring(0,16), ["submitted_context_digest"] = digest,
            ["submitted"] = submitted, ["missingFields"] = missing,
            ["clientExpectedStructureMode"] = envelope["structureMode"]?.Type == Newtonsoft.Json.Linq.JTokenType.String ? (string)envelope["structureMode"] : "PLANNED",
            ["observedMainGroupCount"] = rows == null ? Newtonsoft.Json.Linq.JValue.CreateNull() : new Newtonsoft.Json.Linq.JValue(mainGroups.Count),
            ["hasWitr"] = rows == null ? Newtonsoft.Json.Linq.JValue.CreateNull() : new Newtonsoft.Json.Linq.JValue(witr),
            ["hasShaf"] = rows == null ? Newtonsoft.Json.Linq.JValue.CreateNull() : new Newtonsoft.Json.Linq.JValue(shaf),
            ["clockProvenanceOnly"] = new Newtonsoft.Json.Linq.JObject {
                ["ramadanSimulationActive"] = simulation, ["timeOverrideActive"] = timeOverride,
                ["effectiveDate"] = effectiveDate, ["dateSource"] = simulation ? "RamadanEvaluationClock.Simulated" : "SystemLocalDate",
                ["simulationMetadataTransmitted"] = false }
        };
    }

    internal static Newtonsoft.Json.Linq.JObject Ack(Newtonsoft.Json.Linq.JObject reply, string sentDigest, bool compatible, long http)
    {
        var result = new Newtonsoft.Json.Linq.JObject { ["httpStatus"] = http, ["compatibilityAccepted"] = compatible,
            ["sentDiagnosticId"] = sentDigest.Substring(0,16),
            ["submittedDigestMatches"] = reply?["submitted_context_digest"] == null ? Newtonsoft.Json.Linq.JValue.CreateNull() :
                new Newtonsoft.Json.Linq.JValue((string)reply["submitted_context_digest"] == sentDigest) };
        var missing = new Newtonsoft.Json.Linq.JArray();
        Fields(reply,result,"success,diagnostic_id,submitted_context_digest,context_digest,prayerName,gregorianDate,structureMode,group_count,duaPolicy,tilawahPolicy,nightPrayerBehaviorVersion,duaSnapshotVersion,backendRevision", "",missing);
        result["missingFields"] = missing;
        return result;
    }
}
