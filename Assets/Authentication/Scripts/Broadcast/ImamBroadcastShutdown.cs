using System;
using System.Collections;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

public partial class ImamBroadcastSessionManager
{
    private bool activationMayExist;
    private bool shutdownCleanupRequired;
    private bool shutdownAudioHandled;
    private bool shutdownCaptureStopped;
    private bool shutdownDatabaseConfirmed; // Fresh exact absence confirmation after a verified DELETE attempt.
    private bool shutdownDeleteAttempted;
    private bool shutdownPublicationConfirmed;
    private string shutdownMosqueId;
    private string shutdownImamId;
    private string shutdownBroadcastId;
    private ImamAudioCaptureManager shutdownCapture;
    private Coroutine shutdownAttempt;

    /// <summary>
    /// Disabling the coordinator releases its overlay without declaring success. Remote work may have
    /// completed without a response, so the same retained identity must be reconciled by the next Stop.
    /// </summary>
    private void SuspendShutdownAttempt()
    {
        if (!isBroadcastStopping) return;
        shutdownDatabaseConfirmed = false;
        if (shutdownAttempt != null) StopCoroutine(shutdownAttempt);
        shutdownAttempt = null;
        isBroadcastStopping = false;
        shutdownCleanupRequired = true;
        GlobalUIManager.Instance?.ReleaseLoading(this);
    }

    /// <summary>
    /// Acquisition must be stopped and both remote checks confirmed before navigation clears credentials
    /// or Start replaces the session. Incomplete final audio is reported separately from remote teardown.
    /// </summary>
    public bool IsBroadcastShutdownComplete => !isBroadcastStartingOrActive && !isBroadcastStopping &&
        !shutdownCleanupRequired && !broadcastStartRequestInProgress && !activationMayExist;

    /// <summary>
    /// Runs bounded cleanup with exception-safe UI release. The retained identity belongs to the old
    /// session until both remote checks succeed; retries must never target a later selection or owner.
    /// </summary>
    private IEnumerator RunShutdownAttempt(int generation)
    {
        var work = new Stack<IEnumerator>();
        work.Push(StopBroadcastCoroutine(generation));
        bool failed = false;
        bool finished = false;
        try
        {
            while (work.Count > 0)
            {
                object next = null;
                bool moved = false;
                try
                {
                    moved = work.Peek().MoveNext();
                    if (moved) next = work.Peek().Current;
                }
                catch (Exception exception)
                {
                    // Do not log request bodies or credentials from a failed transport operation.
                    Debug.LogError("[Broadcast Stop] Cleanup interrupted: " + exception.GetType().Name);
                    failed = true;
                    break;
                }
                if (!moved)
                {
                    (work.Pop() as IDisposable)?.Dispose();
                    continue;
                }
                if (next is IEnumerator nested) work.Push(nested);
                else yield return next;
            }
            finished = !failed;
        }
        finally
        {
            while (work.Count > 0) (work.Pop() as IDisposable)?.Dispose();
            isBroadcastStopping = false;
            bool complete = finished && generation == broadcastStartupGeneration &&
                !broadcastStartRequestInProgress && !isBroadcastStartingOrActive &&
                shutdownCaptureStopped && shutdownPublicationConfirmed && shutdownDatabaseConfirmed;
            bool audioIncomplete = shutdownCapture != null && !shutdownCapture.LastBroadcastAudioDrainSucceeded;
            if (complete && prayerStateManager != null)
            {
                try { prayerStateManager.ResetForNewBroadcast(); }
                catch (Exception exception)
                {
                    complete = false;
                    Debug.LogError("[Broadcast Stop] Local reset unconfirmed: " + exception.GetType().Name);
                }
            }
            shutdownCleanupRequired = !complete;
            if (complete)
            {
                activationMayExist = false;
                broadcastDatabaseStartSucceeded = false;
                activatedBroadcastSessionId = "";
                shutdownBroadcastId = shutdownMosqueId = shutdownImamId = null;
                shutdownCapture = null;
                Debug.Log("[Broadcast Stop] Current session shutdown and exact deletion confirmed; Start unlocked.");
            }
            if (startButton != null) startButton.SetActive(complete);
            if (stopButton != null) stopButton.SetActive(!complete);
            GlobalUIManager.Instance?.ReleaseLoading(this);
            if (complete && audioIncomplete)
                GlobalUIManager.Instance?.ShowTransientWarning("تم إيقاف البث، لكن لم يتم تأكيد اكتمال معالجة الصوت الأخير.");
            if (!complete)
            {
                // The existing panel briefly explains the failure, then exposes Stop for retry.
                string message = activationMayExist && !broadcastStartRequestInProgress && string.IsNullOrEmpty(shutdownBroadcastId)
                    ? "تعذر تحديد رقم جلسة البث. يلزم التحقق من الجلسة قبل بدء بث جديد."
                    : "لم يتم تأكيد إيقاف البث. تحقق من الاتصال ثم اضغط إيقاف البث لإعادة المحاولة.";
                GlobalUIManager.Instance?.ShowTransientWarning(message);
                Debug.LogWarning("[Broadcast Stop] Cleanup unconfirmed; Start remains blocked. Retry Stop.");
            }
        }
    }

    /// <summary>
    /// Preserves final-audio ordering and sends END once. Every attempt, including retries, performs
    /// fresh database reads. Deactivation still runs if publication teardown is unconfirmed, but deletion waits for it.
    /// </summary>
    private IEnumerator StopBroadcastCoroutine(int generation)
    {
        if (!shutdownAudioHandled)
        {
            if (shutdownCapture != null)
                yield return shutdownCapture.WaitForBroadcastAudioDrain(sceneExitInProgress ? SceneExitDrainTimeoutSeconds : 70f);
            if (generation != broadcastStartupGeneration) yield break;
            if (shutdownCapture != null && !shutdownCapture.LastBroadcastAudioDrainSucceeded)
                Debug.LogWarning("[Broadcast Stop] Final audio incomplete; bounded remote cleanup continues.");
            shutdownAudioHandled = true;
            SendEndBroadcastToWorshippers();
        }

        if (!shutdownPublicationConfirmed)
        {
            if (shutdownCapture != null)
            {
                yield return shutdownCapture.WaitForServerQuranPublishingStop();
                shutdownPublicationConfirmed = shutdownCapture.IsServerQuranPublishingStopConfirmed;
            }
            // A missing capture component cannot attest publication teardown.
        }
        if (generation != broadcastStartupGeneration) yield break;

        // An activation already sent before Stop must settle before the exact row is deactivated.
        float deadline = Time.realtimeSinceStartup + 25f;
        while (broadcastStartRequestInProgress && Time.realtimeSinceStartup < deadline) yield return null;
        if (broadcastStartRequestInProgress) yield break;
        if (string.IsNullOrEmpty(shutdownBroadcastId)) shutdownBroadcastId = activatedBroadcastSessionId;
        if (!activationMayExist && string.IsNullOrEmpty(shutdownBroadcastId))
        {
            // This run never attempted activation and owns no database row to deactivate.
            shutdownDatabaseConfirmed = true;
            yield break;
        }
        yield return DeactivateExactShutdownSession();
    }

    /// <summary>
    /// Exact PATCH, fresh inactive GET, conditional DELETE and fresh absence GET.
    /// A retained delete-attempt stage permits an absent-row retry only after this lifecycle verified
    /// inactive and attempted deletion. Other missing rows never authorize Start.
    /// </summary>
    private IEnumerator DeactivateExactShutdownSession()
    {
        shutdownDatabaseConfirmed = false;
        if (string.IsNullOrEmpty(shutdownBroadcastId) || string.IsNullOrEmpty(shutdownMosqueId) ||
            string.IsNullOrEmpty(shutdownImamId)) yield break;
        string exactUrl = url + "?id=eq." + UnityWebRequest.EscapeURL(shutdownBroadcastId) +
            "&mosque_id=eq." + UnityWebRequest.EscapeURL(shutdownMosqueId) +
            "&imam_id=eq." + UnityWebRequest.EscapeURL(shutdownImamId);
        for (int attempt = 0; attempt < 2 && !shutdownDatabaseConfirmed; attempt++)
        {
            if (!shutdownDeleteAttempted)
            {
                using (var patch = new UnityWebRequest(exactUrl + "&status=eq.active", "PATCH"))
                {
                    patch.uploadHandler = new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes("{\"status\":\"inactive\"}"));
                    patch.downloadHandler = new DownloadHandlerBuffer();
                    SetShutdownHeaders(patch);
                    patch.SetRequestHeader("Content-Type", "application/json");
                    patch.SetRequestHeader("Prefer", "return=representation");
                    yield return patch.SendWebRequest();
                    Debug.Log("[Broadcast Stop] Deactivation broadcast=" + shutdownBroadcastId + " http=" + patch.responseCode);
                }
            }
            bool exactInactive = false;
            bool exactActive = false;
            using (var get = UnityWebRequest.Get(exactUrl + "&select=id,mosque_id,imam_id,status"))
            {
                SetShutdownHeaders(get);
                yield return get.SendWebRequest();
                if (get.result == UnityWebRequest.Result.Success)
                {
                    exactInactive = IsExactInactiveSession(get.downloadHandler.text, shutdownBroadcastId, shutdownMosqueId, shutdownImamId);
                    exactActive = IsExactSessionWithStatus(get.downloadHandler.text, shutdownBroadcastId, shutdownMosqueId, shutdownImamId, "active");
                    // Only a previously verified/attempted DELETE can explain an absent session.
                    shutdownDatabaseConfirmed = shutdownDeleteAttempted && IsEmptySessionResult(get.downloadHandler.text);
                }
                Debug.Log("[Broadcast Stop] Exact read broadcast=" + shutdownBroadcastId +
                    " inactive=" + exactInactive + " deleted=" + shutdownDatabaseConfirmed);
            }
            if (shutdownDatabaseConfirmed) yield break;
            if (exactInactive)
            {
                // Never delete before acquisition and backend publication shutdown are confirmed.
                if (!shutdownCaptureStopped || !shutdownPublicationConfirmed) yield break;
                shutdownDeleteAttempted = true;
                using (var delete = new UnityWebRequest(exactUrl + "&status=eq.inactive", "DELETE"))
                {
                    SetShutdownHeaders(delete);
                    delete.downloadHandler = new DownloadHandlerBuffer();
                    yield return delete.SendWebRequest();
                    Debug.Log("[Broadcast Stop] Delete broadcast=" + shutdownBroadcastId + " http=" + delete.responseCode);
                }
                using (var get = UnityWebRequest.Get(exactUrl + "&select=id,mosque_id,imam_id,status"))
                {
                    SetShutdownHeaders(get);
                    yield return get.SendWebRequest();
                    shutdownDatabaseConfirmed = get.result == UnityWebRequest.Result.Success && IsEmptySessionResult(get.downloadHandler.text);
                    Debug.Log("[Broadcast Stop] Deletion read broadcast=" + shutdownBroadcastId +
                        " http=" + get.responseCode + " absent=" + shutdownDatabaseConfirmed);
                }
            }
            else if (shutdownDeleteAttempted && exactActive)
            {
                // Reconcile a changed/unconfirmed row through deactivation on the next round/Stop.
                shutdownDeleteAttempted = false;
            }
            if (!shutdownDatabaseConfirmed && attempt == 0) yield return new WaitForSecondsRealtime(1f);
        }
    }

    private static bool IsEmptySessionResult(string json)
    {
        try { return JArray.Parse(json).Count == 0; }
        catch (Newtonsoft.Json.JsonException) { return false; }
        catch (ArgumentException) { return false; }
    }

    private void SetShutdownHeaders(UnityWebRequest request)
    {
        request.timeout = 5;
        request.SetRequestHeader("apikey", apiKey);
        request.SetRequestHeader("Authorization", "Bearer " + apiKey);
        request.SetRequestHeader("Cache-Control", "no-cache, no-store");
        request.SetRequestHeader("Pragma", "no-cache");
    }

    /// <summary>Accepts one inactive row with the original session, mosque and Imam identity.</summary>
    internal static bool IsExactInactiveSession(string json, string broadcast, string mosque, string imam)
    {
        return IsExactSessionWithStatus(json, broadcast, mosque, imam, "inactive");
    }

    private static bool IsExactSessionWithStatus(string json, string broadcast, string mosque, string imam, string status)
    {
        if (string.IsNullOrEmpty(broadcast) || string.IsNullOrEmpty(mosque) || string.IsNullOrEmpty(imam)) return false;
        try
        {
            var rows = JArray.Parse(json);
            if (rows.Count != 1 || !(rows[0] is JObject row)) return false;
            return MatchesIdentity(row["id"], broadcast) && MatchesIdentity(row["mosque_id"], mosque) &&
                MatchesIdentity(row["imam_id"], imam) && row["status"]?.Type == JTokenType.String &&
                (string)row["status"] == status;
        }
        catch (Newtonsoft.Json.JsonException) { return false; }
        catch (ArgumentException) { return false; }
    }

    private static bool MatchesIdentity(JToken value, string expected)
    {
        return value != null && (value.Type == JTokenType.String || value.Type == JTokenType.Integer) &&
            (string)value == expected;
    }
}
