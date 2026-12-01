using NativeWebSocket;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using System.Collections;
using Newtonsoft.Json.Linq;
/// <summary>
/// Owns Worshipper transport lifecycle and applies admitted model changes on the main thread.
/// REST anchors broadcast identity; the display model rejects stale or malformed packets.
/// Connectivity warnings use separate scene indicators and never replace Quran captions.
/// </summary>
public class WorshipperRealtimeReceiver : MonoBehaviour
{
    // --- إضافة: متغير لربط شاشة النظارة ---
    public ArabicDisplay arabicDisplay;
    public static bool showBroadcastEndedPopup = false;
    public static bool isWorshipperInsideBroadcast = false;
    // ------------------------------------
    [Header("Broadcast Status Check")]
    [SerializeField] private float broadcastStatusCheckInterval = 1f;
    [SerializeField] private string mosqueId = "mosque1";

    [Header("Worshipper warning indicators")]
    [SerializeField] private GameObject internetIndicator;
    [SerializeField] private RectTransform synchronizationIndicator;
    private static WorshipperRealtimeReceiver warningPresentationOwner;
    public static bool HasWarningPresentation => warningPresentationOwner != null
        && warningPresentationOwner.isActiveAndEnabled && !warningPresentationOwner.hasHandledBroadcastEnd
        && !warningPresentationOwner.realtimeDisposed && warningPresentationOwner.internetIndicator != null;
    private readonly WorshipperInternetEvidence internetEvidence = new WorshipperInternetEvidence();
    private Coroutine internetProbeCoroutine;
    private UnityWebRequest internetProbeRequest;
    private int internetProbeGeneration;
    private float nextDeviceConnectivityCheck;
    private bool? lastSynchronizationVisible;
    private bool? lastInternetVisible;
    private readonly WorshipperRealtimeLiveness realtimeLiveness = new WorshipperRealtimeLiveness();

    private bool hasHandledBroadcastEnd = false;
    private readonly WorshipperDisplayState displayState = new WorshipperDisplayState();
    private long duaDisplayLeaseToken = -1;
    private bool checkingUnscopedEnd;
#if UNITY_EDITOR
    private bool editorSimulation;
    private string editorBroadcastStatus;
    public WorshipperDisplayState EditorSimulationState => editorSimulation ? displayState : null;

    // Only a fresh, inactive receiver may become a simulator. No live receiver
    // can be converted, and this entire API is absent in every player build.
    public void EditorConfigureSimulation(string logicalChannel, string initialStatus)
    {
        if (isActiveAndEnabled || websocket != null || editorSimulation || realtimeDisposed)
            throw new System.InvalidOperationException("Configure only a fresh inactive simulation receiver.");
        editorSimulation = true;
        channelName = logicalChannel;
        EditorSimulateBroadcastStatus(initialStatus);
    }

    public WorshipperDisplayState.BroadcastStatus EditorSimulateBroadcastStatus(string json)
    {
        if (!editorSimulation) throw new System.InvalidOperationException("Not a simulation receiver.");
        editorBroadcastStatus = json;
        var status = displayState.ObserveActiveBroadcasts(json);
        if (status == WorshipperDisplayState.BroadcastStatus.Ended) HandleBroadcastEnded();
        return status;
    }
#endif
    private string restUrl = "https://oiffeqmclxydfohpsgmj.supabase.co";
    private WebSocket websocket;
    private bool realtimeDisposed;
    private bool realtimeConnecting;
    private bool realtimeBroadcastActive;
    private int realtimeConnectionAttempts;
    private const int MaxRealtimeConnectionAttempts = 3;
    private string supabaseUrl = "wss://oiffeqmclxydfohpsgmj.supabase.co/realtime/v1/websocket";
    private string apiKey = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJpc3MiOiJzdXBhYmFzZSIsInJlZiI6Im9pZmZlcW1jbHh5ZGZvaHBzZ21qIiwicm9sZSI6ImFub24iLCJpYXQiOjE3NzMyOTQ4NzIsImV4cCI6MjA4ODg3MDg3Mn0.1fz6UL7CQmse1F2HcIAhXdKoimxMBvwBOuxH6uxjWrg";

    // تم تعديل اسم القناة ليطابق اسم القناة التي يرسل عليها الإمام
    private string channelName = "mosque-mosque1";

    IEnumerator Start()
    {
#if UNITY_EDITOR
        if (editorSimulation) yield break;
#endif


        // Listening Mode:
        // الاستماع مستقل عن بث الإمام، لذلك لا نبدأ فحص البث
        // ولا نفتح اتصال Supabase في هذا الوضع.
        if (WorshipperEntryMode.IsListeningMode)
        {
            Debug.Log("[Listening] Prayer broadcast receiver skipped.");
            yield break;
        }

        // أخذ المسجد الذي اختاره المصلي قبل دخول مشهد البث
        if (!string.IsNullOrEmpty(SelectedMosqueManager.MosqueId))
        {
            mosqueId = SelectedMosqueManager.MosqueId;
            channelName = "mosque-" + mosqueId;

            Debug.Log($"[WorshipperRealtime] Mosque ID: {mosqueId}");
            Debug.Log($"[WorshipperRealtime] Channel: {channelName}");
        }
        else
        {
            Debug.LogError("[WorshipperRealtime] No selected mosque found.");
            SetRealtimeUnavailable(true);
            yield break;
        }


        // Resolve the admitted broadcast before subscribing, so the first live
        // Basmala/Quran packet is not dropped while REST is still pending.
        SetRealtimeUnavailable(true);
        while (displayState.BroadcastId == null && !hasHandledBroadcastEnd && !realtimeDisposed)
        {
            yield return StartCoroutine(CheckBroadcastStillActive());
            if (displayState.BroadcastId == null && !hasHandledBroadcastEnd)
                yield return new WaitForSecondsRealtime(broadcastStatusCheckInterval);
        }
        if (hasHandledBroadcastEnd || realtimeDisposed) yield break;
        StartCoroutine(CheckBroadcastStillActiveLoop());
        ConnectRealtime();
    }

    private async void ConnectRealtime()
    {
#if UNITY_EDITOR
        if (editorSimulation) throw new System.InvalidOperationException("Simulation cannot connect to Supabase.");
#endif
        if (!isActiveAndEnabled || realtimeDisposed || hasHandledBroadcastEnd || realtimeConnecting ||
            !realtimeBroadcastActive || realtimeConnectionAttempts >= MaxRealtimeConnectionAttempts) return;
        realtimeConnecting = true;
        realtimeConnectionAttempts++;
        realtimeLiveness.Begin(Time.unscaledTimeAsDouble);
        SetRealtimeUnavailable(true);
        // أضفنا vsn=1.0.0 لأن Supabase Realtime WebSocket يحتاج نسخة البروتوكول
        string fullUrl = supabaseUrl + "?apikey=" + apiKey + "&vsn=1.0.0";

        var connection = new WebSocket(fullUrl);
        websocket = connection;

        connection.OnOpen += async () =>
        {
            if (realtimeDisposed || hasHandledBroadcastEnd || connection != websocket) return;
            Debug.Log("WebSocket Connected");

            // هذه الإضافة مهمة:
            // الاتصال وحده لا يكفي، لازم المصلي يدخل قناة البث باستخدام phx_join
            string joinMessage =
    "{"
    + "\"topic\":\"realtime:" + channelName + "\","
    + "\"event\":\"phx_join\","
    + "\"payload\":{"
        + "\"config\":{"
            + "\"broadcast\":{\"self\":false},"
            + "\"presence\":{},"
            + "\"postgres_changes\":[]"
        + "}"
    + "},"
    + "\"ref\":\"1\""
    + "}";

            try { await connection.SendText(joinMessage); }
            catch (System.Exception)
            {
                if (!realtimeDisposed && connection == websocket) connection.CancelConnection();
                return;
            }
            if (realtimeDisposed || hasHandledBroadcastEnd || connection != websocket) return;
           



            Debug.Log("Join request sent: realtime:" + channelName);
        };

        connection.OnMessage += (bytes) =>
        {
            if (realtimeDisposed || hasHandledBroadcastEnd || connection != websocket) return;
            string message = Encoding.UTF8.GetString(bytes);
            try
            {
                var reply = JObject.Parse(message);
                if ((string)reply["topic"] == "realtime:" + channelName
                    && ((string)reply["event"] == "phx_error" || (string)reply["event"] == "phx_close"))
                {
                    SetRealtimeUnavailable(true);
                    connection.CancelConnection();
                    return;
                }
                if ((string)reply["event"] == "phx_reply" && (string)reply["topic"] == "phoenix"
                    && (string)reply["payload"]?["status"] == "ok")
                    realtimeLiveness.Acknowledge((string)reply["ref"], Time.unscaledTimeAsDouble);
                if ((string)reply["event"] == "phx_reply" && (string)reply["ref"] == "1"
                    && (string)reply["topic"] == "realtime:" + channelName)
                {
                    string replyStatus = (string)(reply["payload"]?["status"]);
                    if (replyStatus == "error")
                    {
                        Debug.LogWarning("[WorshipperRealtime] Channel join rejected; bounded retry pending.");
                        SetRealtimeUnavailable(true);
                        connection.CancelConnection();
                        return;
                    }
                    if (replyStatus == "ok" && (string)reply["topic"] == "realtime:" + channelName)
                    { realtimeLiveness.Joined(Time.unscaledTimeAsDouble); SetRealtimeUnavailable(false); Debug.Log("Joined channel: realtime:" + channelName); }
                }
            }
            catch (Newtonsoft.Json.JsonException) { } // Existing packet parser handles malformed envelopes.

            Debug.Log("Received Message: " + message);
            Debug.Log("IS PRAYER PACKET? " + message.Contains("\"event\":\"prayer_packet\""));
            Debug.Log("<color=magenta>📩 WORSHIPPER RECEIVED RAW:</color> " + message);

            ProcessIncomingData(message);
        };

        connection.OnError += (e) =>
        {
            if (realtimeDisposed || hasHandledBroadcastEnd || connection != websocket) return;
            SetRealtimeUnavailable(true);
            connection.CancelConnection();
            Debug.LogError("WebSocket Error: " + e);
        };

        connection.OnClose += (e) =>
        {
            if (realtimeDisposed || hasHandledBroadcastEnd || connection != websocket) return;
            SetRealtimeUnavailable(true);
            Debug.Log("WebSocket Closed");
        };

        try { await connection.Connect(); }
        catch (System.Exception e)
        {
            if (!realtimeDisposed && connection == websocket)
                Debug.LogWarning("[WorshipperRealtime] Connection failed: " + e.GetType().Name);
        }
        finally
        {
            if (connection == websocket) realtimeConnecting = false;
            if (!realtimeDisposed && !hasHandledBroadcastEnd && connection == websocket &&
                connection.State == WebSocketState.Closed && realtimeConnectionAttempts >= MaxRealtimeConnectionAttempts)
                Debug.LogWarning("[WorshipperRealtime] Connection retry budget exhausted; re-enter broadcast to retry.");
        }
    }

    void Update()
    {
        // في وضع الاستماع لا نعالج رسائل أو حالة اتصال بث الإمام.
        if (WorshipperEntryMode.IsListeningMode)
            return;
            ExpireGeneralSpeech();
        // هذه الإضافة ضرورية مع NativeWebSocket
        // عشان Unity يعالج الرسائل المستقبلة داخل الـ Main Thread
#if !UNITY_WEBGL || UNITY_EDITOR
        if (websocket != null)
            websocket.DispatchMessageQueue();
#endif
        CheckRealtimeLiveness();
    }
    
    


    private void CheckRealtimeLiveness()
    {
        if (!isActiveAndEnabled || realtimeDisposed || hasHandledBroadcastEnd || websocket == null) return;
        double now = Time.unscaledTimeAsDouble;
        if (realtimeLiveness.Expired(now))
        {
            var stale = websocket;
            websocket = null; // Invalidate callbacks before canceling the silent connection.
            realtimeConnecting = false;
            realtimeLiveness.Stop();
            SetRealtimeUnavailable(true);
            stale.CancelConnection();
            Debug.LogWarning("[WorshipperRealtime] Join/heartbeat deadline exceeded; existing bounded reconnect budget applies.");
            if (realtimeConnectionAttempts >= MaxRealtimeConnectionAttempts)
                Debug.LogWarning("[WorshipperRealtime] Connection retry budget exhausted; re-enter broadcast to retry.");
            return;
        }
        string reference = realtimeLiveness.TakeHeartbeat(now);
        if (reference != null) SendRealtimeHeartbeat(websocket, reference);
    }

    private async void SendRealtimeHeartbeat(WebSocket connection, string reference)
    {
        try
        {
            await connection.SendText(new JObject { ["topic"] = "phoenix", ["event"] = "heartbeat",
                ["payload"] = new JObject(), ["ref"] = reference }.ToString(Newtonsoft.Json.Formatting.None));
        }
        catch (System.Exception)
        {
            if (!realtimeDisposed && !hasHandledBroadcastEnd && connection == websocket)
                connection.CancelConnection(); // Main-thread watchdog also bounds a silent failed send.
        }
    }
    IEnumerator CheckBroadcastStillActiveLoop()
    {
        // نعطي المشهد والاتصال فرصة يجهزون
        yield return new WaitForSeconds(1f);

        while (!hasHandledBroadcastEnd && !realtimeDisposed)
        {
            yield return StartCoroutine(CheckBroadcastStillActive());
            if (!hasHandledBroadcastEnd && !realtimeDisposed && realtimeBroadcastActive &&
                !realtimeConnecting && (websocket == null || websocket.State == WebSocketState.Closed))
                ConnectRealtime();
            yield return new WaitForSecondsRealtime(broadcastStatusCheckInterval);
        }
    }

    IEnumerator CheckBroadcastStillActive()
    {
        realtimeBroadcastActive = false;
#if UNITY_EDITOR
        if (editorSimulation)
        {
            EditorSimulateBroadcastStatus(editorBroadcastStatus);
            yield break;
        }
#endif
        string checkUrl = restUrl + "/rest/v1/broadcast_sessions?mosque_id=eq." + mosqueId + "&status=eq.active&select=id";

        using (UnityWebRequest request = UnityWebRequest.Get(checkUrl))
        {
            request.timeout = 10;
            request.SetRequestHeader("apikey", apiKey);
            request.SetRequestHeader("Authorization", "Bearer " + apiKey);
            long internetProofRevision = internetEvidence.Revision;
            yield return request.SendWebRequest();
            if (hasHandledBroadcastEnd || realtimeDisposed) yield break;

            // An HTTPS error response still proves Internet reachability; it
            // does not prove that this broadcast/session request succeeded.
            if (request.responseCode >= 100 && request.responseCode <= 599)
                NoteVerifiedInternetResponse(internetProofRevision);

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError("AR broadcast status check failed: " + request.error);
                yield break;
            }

            var status = displayState.ObserveActiveBroadcasts(request.downloadHandler.text);
            realtimeBroadcastActive = status == WorshipperDisplayState.BroadcastStatus.Active;
            if (status == WorshipperDisplayState.BroadcastStatus.Ended) HandleBroadcastEnded();
            else if (status != WorshipperDisplayState.BroadcastStatus.Active)
                Debug.LogWarning("[WorshipperDisplay] Invalid/ambiguous broadcast status; retaining existing content without adopting another stream.");
        }
    }
    private void HandleBroadcastEnded()
    {
        if (hasHandledBroadcastEnd)
            return;

        hasHandledBroadcastEnd = true;
        StopWarningPresentation();
        realtimeBroadcastActive = false;
        websocket?.CancelConnection();
        displayState.End();

        if (arabicDisplay != null)
        {
            arabicDisplay.ClearTextData();
            arabicDisplay.SetSynchronizationUncertain(false);
        }

#if UNITY_EDITOR
        // Exercise real state/renderer cleanup without touching global flags or
        // navigating away from the developer's preview/test environment.
        if (editorSimulation) return;
#endif
        showBroadcastEndedPopup = true;
        isWorshipperInsideBroadcast = false;

        SceneManager.LoadScene("WorshipperHomeScene");
    }

    // Scene destruction must release this subscription, not just application quit.
    private void OnDestroy()
    {
        if (realtimeDisposed) return;
        realtimeDisposed = true;
        StopWarningPresentation();
        websocket?.CancelConnection();
        Debug.Log("[RealtimeLifecycle] Scene-owned subscription canceled: " + GetInstanceID());
    }

    private async void OnApplicationQuit()
    {
        realtimeDisposed = true;
        StopWarningPresentation();
        websocket?.CancelConnection();
        if (websocket != null)
        {
            try { await websocket.Close(); }
            catch (System.Exception) { } // Application shutdown; no retry.
        }
    }

    // Optional explicit admission hook for a trusted lifecycle integration. A
    // packet can never use it to replace the currently pinned session.
    public bool AdmitDisplaySession(string broadcastSessionId, string sessionId)
    {
        return displayState.AdmitSession(broadcastSessionId, sessionId);
    }

    private bool realtimeUnavailable;
    private void SetRealtimeUnavailable(bool unavailable)
    {
        realtimeUnavailable = unavailable;
        // Visibility is applied atomically by LateUpdate on the Unity main thread.
    }

    /// <summary>
    /// Processes a topic-matched envelope through the display model before touching renderers.
    /// Call on the Unity main thread. DUA END may contain no text: only the lease captured
    /// for that admitted transcript may be dismissed, leaving newer overlays untouched.
    /// </summary>
    public void ProcessIncomingData(string incomingMessage)
    {

        if (WorshipperEntryMode.IsListeningMode ||
            !isActiveAndEnabled ||
            realtimeDisposed ||
            hasHandledBroadcastEnd)
        {
            return;
        }

        try
        {
            JObject packet;
            if (!WorshipperDisplayState.TryEnvelope(incomingMessage, "realtime:" + channelName, out packet)) return;
            ExpireGeneralSpeech();
            WorshipperDisplayState.Change change = displayState.Apply(packet, Time.unscaledTimeAsDouble);
            if (!string.IsNullOrEmpty(displayState.Diagnostic))
                Debug.LogWarning("[WorshipperDisplay] " + displayState.Diagnostic);

            switch (change)
            {
                case WorshipperDisplayState.Change.Quran:
                case WorshipperDisplayState.Change.QuranPreview:
                    if (arabicDisplay != null)
                    {
                        if (displayState.QuranReanchored && !displayState.QuranPreviewHandoff) arabicDisplay.ClearTextData();
                        arabicDisplay.UpdateConfirmedQuranText(displayState.QuranText);
                    }
                    break;
                case WorshipperDisplayState.Change.Basmala:
                    if (arabicDisplay != null)
                        arabicDisplay.ShowStandaloneBasmala(displayState.TemporaryText);
                    break;
                case WorshipperDisplayState.Change.Dua:
                    if (arabicDisplay != null)
                    {
                        if (displayState.DuaActive && !string.IsNullOrEmpty(displayState.DuaText))
                        {
                            arabicDisplay.ShowQunootTranscript(displayState.DuaText);
                            duaDisplayLeaseToken = arabicDisplay.CurrentTransientLeaseToken;
                        }
                        else arabicDisplay.DismissDuaTranscript(duaDisplayLeaseToken);
                    }
                    break;
                case WorshipperDisplayState.Change.Speech:
                    if (arabicDisplay != null)
                        arabicDisplay.ShowQunootTranscript(displayState.SpeechText);
                    break;
                case WorshipperDisplayState.Change.Phrase:
                    if (arabicDisplay != null)
                        arabicDisplay.ShowTemporaryPrayerPhrase(displayState.TemporaryText);
                    break;
                case WorshipperDisplayState.Change.LegacyInfo:
                    if (arabicDisplay != null)
                        arabicDisplay.UpdatePartialText(displayState.TemporaryText);
                    break;
                case WorshipperDisplayState.Change.SyncStatus:
                    Debug.Log("[WorshipperIndicators] Accepted sync status: quran=" + displayState.QuranSynchronizationUncertain
                        + " recitation=" + displayState.RecitationSynchronizationUncertain);
                    // LateUpdate combines the unchanged synchronization flags with local connectivity.
                    break;
                case WorshipperDisplayState.Change.Clear:
                    if (arabicDisplay != null)
                    {
                        arabicDisplay.ClearTextData();
                        // LateUpdate restores only the current warning, without touching caption state.
                    }
                    break;
                case WorshipperDisplayState.Change.End:
                    HandleBroadcastEnded();
                    break;
                case WorshipperDisplayState.Change.VerifyEnd:
                    // The actual handoff END has no session identity. An old END
                    // cannot terminate a newer active broadcast on this channel.
                    if (!checkingUnscopedEnd) StartCoroutine(VerifyUnscopedEnd());
                    break;
            }
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("Failed to process incoming message: " + e.Message);
        }
    }

    private void ExpireGeneralSpeech()
    {
        if (displayState.ExpireSpeech(Time.unscaledTimeAsDouble) && arabicDisplay != null)
            arabicDisplay.ClearGeneralSpeechCaption();
    }

    private void OnEnable()
    {
        // إذا المستخدم دخل من زر "استماع"
        if (WorshipperEntryMode.IsListeningMode)
        {
            // ما نشغل مراقبة بث الإمام في وضع الاستماع
            Debug.Log("[Listening] Prayer receiver skipped.");

            return; // نخرج من الدالة بدون تنفيذ بقية أوامرها
        }
        if (internetIndicator == null || hasHandledBroadcastEnd || realtimeDisposed) return;
        if (warningPresentationOwner != null && warningPresentationOwner != this) return;
        warningPresentationOwner = this;
        internetEvidence.Reset();
        lastSynchronizationVisible = lastInternetVisible = null;
        nextDeviceConnectivityCheck = 0;
        Debug.Log("[WorshipperIndicators] Receiver enabled: internetBound=" + (internetIndicator != null)
            + " syncBound=" + (synchronizationIndicator != null) + " captionBound=" + (arabicDisplay != null));
        RefreshWarningIndicators();
#if UNITY_EDITOR
        if (editorSimulation) return;
#endif
        int generation = ++internetProbeGeneration;
        internetProbeCoroutine = StartCoroutine(CheckWorshipperInternet(generation));
    }

    private void OnDisable()
    {
        StopWarningPresentation();
        var stale = websocket;
        websocket = null;
        realtimeConnecting = false;
        SetRealtimeUnavailable(true);
        stale?.CancelConnection();
    }

    private void LateUpdate()
    {

        // منع تحديث مؤشرات بث الصلاة أثناء وضع الاستماع.
        if (WorshipperEntryMode.IsListeningMode)
            return;

        if (internetIndicator == null) { RefreshWarningIndicators(); return; } // Legacy scene compatibility.
#if UNITY_EDITOR
        if (!editorSimulation)
#endif
        if (!hasHandledBroadcastEnd && !realtimeDisposed && Time.unscaledTime >= nextDeviceConnectivityCheck)
        {
            nextDeviceConnectivityCheck = Time.unscaledTime + 0.5f;
            internetEvidence.ObserveDevice(ReadDeviceConnectivity(), Time.unscaledTimeAsDouble);
        }
        RefreshWarningIndicators();
        if (internetIndicator.activeSelf && synchronizationIndicator != null)
            ((RectTransform)internetIndicator.transform).anchoredPosition = synchronizationIndicator.anchoredPosition;
    }

    // Apply warning priority together: confirmed local internet loss wins visually.
    // Restoring internet does not resolve an independently active Quran/pipeline warning.
    private void RefreshWarningIndicators()
    {
        bool active = isActiveAndEnabled && !hasHandledBroadcastEnd && !realtimeDisposed;
        bool showInternet = active && internetIndicator != null && internetEvidence.Unavailable;
        bool showSync = active && !showInternet && (realtimeUnavailable
            || (displayState.BroadcastId != null && displayState.RecitationSynchronizationUncertain));
        // Hide the lower-priority layer first. Never render overlapping warnings.
        if (showInternet)
        {
            if (lastSynchronizationVisible != false || (synchronizationIndicator != null && synchronizationIndicator.gameObject.activeSelf))
                arabicDisplay?.SetSynchronizationUncertain(false);
            if (!internetIndicator.activeSelf) internetIndicator.SetActive(true);
        }
        else
        {
            if (internetIndicator != null && internetIndicator.activeSelf) internetIndicator.SetActive(false);
            if (lastSynchronizationVisible != showSync || (synchronizationIndicator != null && synchronizationIndicator.gameObject.activeSelf != showSync))
                arabicDisplay?.SetSynchronizationUncertain(showSync);
        }
        if (lastInternetVisible != showInternet || lastSynchronizationVisible != showSync)
            Debug.Log("[WorshipperIndicators] internet=" + showInternet + " synchronization=" + showSync);
        lastInternetVisible = showInternet;
        lastSynchronizationVisible = showSync;
    }

    private void StopWarningPresentation()
    {
        ++internetProbeGeneration; // Invalidate every in-flight completion before abort/cleanup.
        realtimeLiveness.Stop();
        internetEvidence.Reset();
        internetProbeRequest?.Abort();
        if (internetProbeCoroutine != null) StopCoroutine(internetProbeCoroutine);
        internetProbeCoroutine = null;
        internetProbeRequest?.Dispose();
        internetProbeRequest = null;
        if (internetIndicator != null) internetIndicator.SetActive(false);
        arabicDisplay?.SetSynchronizationUncertain(false);
        lastSynchronizationVisible = lastInternetVisible = false;
        if (warningPresentationOwner == this) warningPresentationOwner = null;
    }

    private void NoteVerifiedInternetResponse(long revision)
    {
        if (!isActiveAndEnabled || hasHandledBroadcastEnd || realtimeDisposed) return;
        internetEvidence.ObserveDevice(ReadDeviceConnectivity(), Time.unscaledTimeAsDouble);
        internetEvidence.AcceptInternetProof(revision, Time.unscaledTimeAsDouble);
    }

    // The generation invalidates late probe callbacks after disable/reconnect cleanup.
    // A failed service socket alone is not proof that this device has lost internet.
    private IEnumerator CheckWorshipperInternet(int generation)
    {
        while (generation == internetProbeGeneration && !hasHandledBroadcastEnd && !realtimeDisposed)
        {
            var device = ReadDeviceConnectivity();
            internetEvidence.ObserveDevice(device, Time.unscaledTimeAsDouble);
            // An attached interface is not proof of WAN access (Editor virtual
            // adapters and Android routers can survive loss of the Internet).
            if (device == WorshipperInternetEvidence.DeviceState.Unknown)
            {
                long revision = internetEvidence.Revision;
                bool allConnectionFailures = true;
                foreach (string endpoint in new[] { "https://connectivitycheck.gstatic.com/generate_204", "https://www.msftconnecttest.com/connecttest.txt" })
                {
                    using (var request = UnityWebRequest.Get(endpoint))
                    {
                        internetProbeRequest = request;
                        request.timeout = 4;
                        request.redirectLimit = 0;
                        request.SetRequestHeader("Cache-Control", "no-cache, no-store");
                        yield return request.SendWebRequest();
                        if (generation != internetProbeGeneration || hasHandledBroadcastEnd || realtimeDisposed) yield break;
                        bool proof = request.responseCode >= 100 && request.responseCode <= 599;
                        if (proof) NoteVerifiedInternetResponse(revision);
                        allConnectionFailures &= request.result == UnityWebRequest.Result.ConnectionError;
                        if (internetProbeRequest == request) internetProbeRequest = null;
                        if (proof) break;
                    }
                }
                internetEvidence.ObserveProbeRound(revision, allConnectionFailures, Time.unscaledTimeAsDouble);
            }
            yield return new WaitForSecondsRealtime(5f);
        }
    }

    private static WorshipperInternetEvidence.DeviceState ReadDeviceConnectivity()
    {
        try
        {
            if (Application.internetReachability == NetworkReachability.NotReachable)
                return WorshipperInternetEvidence.DeviceState.Unavailable;
#if UNITY_ANDROID && !UNITY_EDITOR
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var connectivity = activity.Call<AndroidJavaObject>("getSystemService", "connectivity"))
            using (var network = connectivity.Call<AndroidJavaObject>("getActiveNetwork"))
            {
                if (network == null) return WorshipperInternetEvidence.DeviceState.Unavailable;
                using (var capabilities = connectivity.Call<AndroidJavaObject>("getNetworkCapabilities", network))
                {
                    if (capabilities == null) return WorshipperInternetEvidence.DeviceState.Unknown;
                    // Android NET_CAPABILITY_INTERNET=12, NET_CAPABILITY_VALIDATED=16.
                    if (!capabilities.Call<bool>("hasCapability", 12)) return WorshipperInternetEvidence.DeviceState.Unavailable;
                    return capabilities.Call<bool>("hasCapability", 16)
                        ? WorshipperInternetEvidence.DeviceState.Available : WorshipperInternetEvidence.DeviceState.Unknown;
                }
            }
#elif !UNITY_WEBGL
            // Interface attachment is not internet proof. Only absence is negative
            // evidence; a positive HTTPS response is required to confirm restoration.
            return System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable()
                ? WorshipperInternetEvidence.DeviceState.Unknown : WorshipperInternetEvidence.DeviceState.Unavailable;
#else
            return WorshipperInternetEvidence.DeviceState.Unknown;
#endif
        }
        catch (System.Exception) { return WorshipperInternetEvidence.DeviceState.Unknown; }
    }

    private IEnumerator VerifyUnscopedEnd()
    {
        checkingUnscopedEnd = true;
        yield return StartCoroutine(CheckBroadcastStillActive());
        checkingUnscopedEnd = false;
    }
}

// Local UI evidence only: never reads or modifies Quran/prayer recovery state.
/// <summary>
/// Combines device evidence and bounded probes without treating network attachment as internet proof.
/// Revisions prevent a stale failed probe from undoing newer connectivity evidence.
/// </summary>
public sealed class WorshipperInternetEvidence
{
    public enum DeviceState { Unknown, Unavailable, Available }
    public bool Unavailable { get; private set; }
    public long Revision { get; private set; }
    private DeviceState device = DeviceState.Unknown;
    private double unavailableSince = -1;
    private int failedProbeRounds;
    private double lastInternetProof = double.NegativeInfinity;

    public void Reset()
    {
        ++Revision;
        device = DeviceState.Unknown;
        unavailableSince = -1;
        failedProbeRounds = 0;
        lastInternetProof = double.NegativeInfinity;
        Unavailable = false;
    }

    public void ObserveDevice(DeviceState value, double now)
    {
        if (device != value) { device = value; ++Revision; failedProbeRounds = 0; }
        if (value == DeviceState.Unavailable)
        {
            if (unavailableSince < 0) unavailableSince = now;
            if (now - unavailableSince >= 1.0) Unavailable = true;
        }
        else
        {
            unavailableSince = -1;
            if (value == DeviceState.Available) { Unavailable = false; failedProbeRounds = 0; lastInternetProof = now; }
        }
    }

    public bool AcceptInternetProof(long revision, double now = 0)
    {
        if (revision != Revision || device == DeviceState.Unavailable) return false;
        Unavailable = false;
        failedProbeRounds = 0;
        lastInternetProof = now;
        return true;
    }

    public void ObserveProbeRound(long revision, bool bothConnectionFailures, double now)
    {
        if (revision != Revision || device != DeviceState.Unknown) return;
        if (!bothConnectionFailures || now - lastInternetProof < 15) { failedProbeRounds = 0; return; }
        if (++failedProbeRounds >= 2) Unavailable = true;
    }
}

// Phoenix transport liveness, independent of recitation silence and packet rate.
/// <summary>
/// Bounds join and outstanding-heartbeat waits using matching Phoenix acknowledgement references.
/// Missing Quran output is not a transport heartbeat failure or an internet-loss diagnosis.
/// </summary>
public sealed class WorshipperRealtimeLiveness
{
    private bool running, joined;
    private double deadline, nextHeartbeat;
    private string pendingReference;
    private long sequence;
    public void Begin(double now) { running = true; joined = false; pendingReference = null; deadline = now + 15; }
    public void Joined(double now) { joined = true; pendingReference = null; nextHeartbeat = now + 5; }
    public bool Expired(double now) => running && (!joined || pendingReference != null) && now >= deadline;
    public string TakeHeartbeat(double now)
    {
        if (!running || !joined || pendingReference != null || now < nextHeartbeat) return null;
        pendingReference = "worshipper-hb-" + (++sequence);
        deadline = now + 15;
        return pendingReference;
    }
    public bool Acknowledge(string reference, double now)
    {
        if (!running || pendingReference == null || reference != pendingReference) return false;
        pendingReference = null;
        nextHeartbeat = now + 5;
        return true;
    }
    public void Stop() { running = joined = false; pendingReference = null; }
}
