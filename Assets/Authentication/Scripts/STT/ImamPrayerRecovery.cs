using System;
using System.Collections;
using System.Threading;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

// Same component and same microphone. Only the transport generation is replaced.
/// <summary>
/// Replaces a failed prayer audio transport generation while preserving the existing capture and
/// broadcast identity. Backend recovery owns count-confidence invalidation and posture proof; the
/// client never reconstructs lost prayer movements.
/// </summary>
public partial class ImamAudioCaptureManager
{
    private volatile int prayerTransportGeneration;
    private long prayerSourceOrigin;
    private bool prayerRecoveryInProgress, prayerRecoveryBlocked;
    private volatile bool prayerRecoveryAwaitingProof;
    private volatile int prayerRecoveryAttempts;
    private float prayerRecoveryProofDeadline;
    private Coroutine prayerRecoveryCoroutine;
    private UnityWebRequest prayerRecoveryRequest;

    /// <summary>
    /// Separates unavailable microphone/ring history from recoverable transport failure. Recovery is
    /// gated by active recording and publication ownership; exceeding the actual-processing proof
    /// deadline remains a failure, not assumed health.
    /// </summary>
    private void CheckPrayerRecovery()
    {
        if (!enableAzurePrayerPcm || !isRecording || publishingRegistrationCancelled) return;
        if (prayerRecoveryAwaitingProof && Time.realtimeSinceStartup > prayerRecoveryProofDeadline)
            prayerFailed = true;
        if (!prayerFailed || prayerRecoveryInProgress || prayerRecoveryBlocked) return;
        string failure = prayerDiagnostics?.FirstFailure ?? "";
        if (failure.Contains("MIC_FORMAT_GUARD") || failure.Contains("MIC_RING_OVERRUN") || failure.Contains("MIC_READ_NULL") || failure.Contains("MIC_DEVICE_UNAVAILABLE") || failure.Contains("MIC_POSITION_UNAVAILABLE"))
        {
            // The existing clip is genuinely unavailable; do not invent audio.
            DisposePrayerPcm(); StopCapture(); return;
        }
        prayerRecoveryInProgress = true;
        prayerRecoveryCoroutine = StartCoroutine(RecoverPrayerAudio(currentSessionGeneration));
    }

    /// <summary>
    /// Performs bounded same-session recovery using the authenticated expected generation and
    /// idempotency ID. Queued audio across the gap is discarded, then START binds a fresh absolute
    /// origin before Quran uploads resume. Handshake success is provisional until backend processing
    /// proof arrives; it does not certify missing rakahs.
    /// </summary>
    private IEnumerator RecoverPrayerAudio(int captureGeneration)
    {
        // Cancel only the old requests/workers. Keep capture and broadcast alive.
        DisposePrayerPcm();
        activeQueuedUploadRequest?.Abort();
        if (queuedUploadCoroutine != null) StopCoroutine(queuedUploadCoroutine);
        if (sequentialUploadCoroutine != null) StopCoroutine(sequentialUploadCoroutine);
        queuedUploadCoroutine = sequentialUploadCoroutine = null;
        int lostChunks = uploadQueue.Count;
        uploadQueue.Clear();
        Debug.LogWarning("[PrayerRecovery] Starting bounded same-broadcast recovery; queued audio gap chunks=" + lostChunks);
        string recoveryId = Guid.NewGuid().ToString("N");
        while (prayerRecoveryAttempts < 3 && isRecording && captureGeneration == currentSessionGeneration && !publishingRegistrationCancelled)
        {
            prayerRecoveryAttempts++;
            if (prayerRecoveryAttempts > 1) yield return new WaitForSecondsRealtime(prayerRecoveryAttempts - 1);
            if (!isRecording || captureGeneration != currentSessionGeneration || publishingRegistrationCancelled) break;
            var form = new WWWForm();
            form.AddField("session_id", publishingAudioSessionId);
            form.AddField("broadcast_session_id", publishingBroadcastSessionId);
            form.AddField("expected_generation", prayerTransportGeneration);
            form.AddField("recovery_id", recoveryId);
            using (var request = UnityWebRequest.Post(serverBaseUrl.Trim().TrimEnd('/') + "/recover-prayer-audio", form))
            {
                prayerRecoveryRequest = request;
                request.SetRequestHeader("Authorization", publishingAuthorization);
                request.SetRequestHeader("X-Quran-Session", publishingCapability);
                request.timeout = 15;
                yield return request.SendWebRequest();
                prayerRecoveryRequest = null;
                if (!isRecording || captureGeneration != currentSessionGeneration || publishingRegistrationCancelled) break;
                JObject reply = null;
                try { reply = JObject.Parse(request.downloadHandler.text); } catch (Newtonsoft.Json.JsonException) { }
                if (request.result != UnityWebRequest.Result.Success || reply == null || (bool?)reply["success"] != true)
                {
                    Debug.LogWarning("[PrayerRecovery] Handshake not confirmed; HTTP " + request.responseCode + ", attempt " + prayerRecoveryAttempts);
                    if (request.responseCode == 401 || request.responseCode == 403 || request.responseCode == 404 || (bool?)reply?["retryable"] == false) break;
                    continue;
                }
                int? nextSequence = (int?)reply["next_quran_sequence"];
                if ((string)reply["sessionId"] != publishingAudioSessionId || (string)reply["broadcastSessionId"] != publishingBroadcastSessionId
                    || (int?)reply["transport_generation"] != prayerTransportGeneration + 1 || !nextSequence.HasValue || nextSequence.Value < 1)
                    break;
                prayerTransportGeneration = (int)reply["transport_generation"];
                nextChunkSequenceNumber = nextSequence.Value;
                if ((bool?)reply["source_prepared"] != true) { recoveryId = Guid.NewGuid().ToString("N"); continue; }
            }
            bool connected = false;
            yield return ConnectPrayerPcm(ok => connected = ok, true);
            if (!isRecording || captureGeneration != currentSessionGeneration || publishingRegistrationCancelled) break;
            if (!connected) { DisposePrayerPcm(); recoveryId = Guid.NewGuid().ToString("N"); continue; }
            // START was acknowledged at a fresh absolute microphone boundary.
            // Never upload earlier chunks against the new source ledger.
            nextChunkStartFrame = prayerSourceOrigin;
            speechSearchFrame = prayerSourceOrigin;
            waitingForSpeechStart = false;
            prayerRecoveryAwaitingProof = true;
            prayerRecoveryProofDeadline = Time.realtimeSinceStartup + 20f;
            prayerRecoveryInProgress = false;
            sequentialUploadCoroutine = StartCoroutine(SequentialUploadLoop(currentSessionGeneration));
            prayerRecoveryCoroutine = null;
            Debug.Log("[PrayerRecovery] Fresh generation bound; awaiting actual processing proof. generation=" + prayerTransportGeneration);
            yield break;
        }
        prayerRecoveryInProgress = false;
        prayerRecoveryBlocked = true;
        prayerRecoveryAwaitingProof = false;
        prayerRecoveryCoroutine = null;
        Debug.LogError("[PrayerRecovery] Recovery unavailable or bounded attempts exhausted. Broadcast identity retained; audio processing remains unavailable.");
    }

    /// <summary>
    /// Cancels pending recovery work and prevents abandoned asynchronous requests from installing
    /// replacement resources. Cleanup preserves the existing capture/broadcast ownership contract
    /// rather than opening a new prayer.
    /// </summary>
    private void CancelPrayerRecovery()
    {
        bool preparing = prayerRecoveryInProgress;
        var pending = prayerRecoveryRequest; prayerRecoveryRequest = null;
        try { pending?.Abort(); } catch (ObjectDisposedException) { }
        if (preparing) DisposePrayerPcm();
        if (prayerRecoveryCoroutine != null) StopCoroutine(prayerRecoveryCoroutine);
        prayerRecoveryCoroutine = null;
        prayerRecoveryInProgress = false;
        prayerRecoveryAwaitingProof = false;
    }
}
