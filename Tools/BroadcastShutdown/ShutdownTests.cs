// Offline transport and Unity stubs exercise production coroutine code without live services.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Networking;

namespace UnityEngine
{
    public class Coroutine { public IEnumerator work; public Coroutine(IEnumerator value = null) { work = value; } }
    public class MonoBehaviour
    {
        public Coroutine StartCoroutine(IEnumerator work)
        {
            if (this is ImamBroadcastSessionManager && Harness.DeferManager && work.GetType().Name.Contains("RunShutdownAttempt"))
                Harness.Pending.Enqueue(work);
            else Harness.Run(work);
            return new Coroutine(work);
        }
        public void StopCoroutine(Coroutine coroutine)
        {
            Harness.Pending = new Queue<IEnumerator>(Harness.Pending.Where(x => x != coroutine.work));
            (coroutine.work as IDisposable)?.Dispose();
        }
    }
    public class GameObject { public bool active; public void SetActive(bool value) { active = value; } }
    public static class Time { public static float realtimeSinceStartup; }
    public class WaitForSecondsRealtime { public WaitForSecondsRealtime(float value) { } }
    public static class Debug
    {
        public static void Log(string text) { }
        public static void LogWarning(string text) { }
        public static void LogError(string text) { }
    }
    public class WWWForm { public void AddField(string key, string value) { } }
}

namespace UnityEngine.Networking
{
    public class DownloadHandlerBuffer { public string text; }
    public class UploadHandlerRaw { public UploadHandlerRaw(byte[] bytes) { } }
    public class UnityWebRequestAsyncOperation { public bool isDone = true; }
    public class UnityWebRequest : IDisposable
    {
        public enum Result { Success, ConnectionError, ProtocolError }
        public Result result;
        public long responseCode;
        public string error = "offline test response";
        public int timeout;
        public string url, method;
        public DownloadHandlerBuffer downloadHandler = new DownloadHandlerBuffer();
        public UploadHandlerRaw uploadHandler;
        public UnityWebRequest(string url, string method) { this.url = url; this.method = method; }
        public static string EscapeURL(string text) { return Uri.EscapeDataString(text); }
        public static UnityWebRequest Get(string url) { return new UnityWebRequest(url, "GET"); }
        public static UnityWebRequest Post(string url, WWWForm form) { return new UnityWebRequest(url, "POST"); }
        public void SetRequestHeader(string key, string value) { }
        public UnityWebRequestAsyncOperation SendWebRequest()
        {
            Harness.Events.Add(method == "POST" ? "publication" : method);
            Harness.Urls.Add(url);
            var reply = Harness.Replies.Dequeue();
            if (reply.body == "THROW") throw new InvalidOperationException("Simulated transport failure");
            result = reply.code == 200 ? Result.Success : Result.ProtocolError;
            responseCode = reply.code;
            downloadHandler.text = reply.body;
            return new UnityWebRequestAsyncOperation();
        }
        public void Abort() { }
        public void Dispose() { }
    }
}

public partial class GlobalUIManager
{
    public static GlobalUIManager Instance;
    public bool loading, error;
    public object owner;
    private int warningVersion;
    private bool isInternetLost;
    private Queue<IEnumerator> warnings = new Queue<IEnumerator>();
    public Coroutine StartCoroutine(IEnumerator warning) { warnings.Enqueue(warning); return new Coroutine(); }
    public void ExpireWarnings() { while (warnings.Count > 0) Harness.Run(warnings.Dequeue()); }
    public void Offline() { isInternetLost = true; ShowNoInternet("offline"); }
    public void AcquireLoading(object value) { owner = value; }
    public void ReleaseLoading(object value) { if (owner == value) { owner = null; loading = false; } }
    public void ShowLoading(string message) { loading = true; }
    public void HideLoading() { if (owner == null) loading = false; }
    public void HideNoInternet() { warningVersion++; error = false; }
    public void ShowNoInternet(string message) { warningVersion++; error = true; }
}
public class PrayerStateManager { public int resets; public void ResetForNewBroadcast() { resets++; } }
public class ImamSTT { public void StopListening() { } }
public static class JsonHelper
{
    public static T[] FromJson<T>(string json) { return Newtonsoft.Json.JsonConvert.DeserializeObject<T[]>(json); }
}

public partial class ImamAudioCaptureManager : MonoBehaviour
{
    private bool publishingRegistrationCancelled, publishingStopRequested, publishingStopPending, publishingStopConfirmed;
    private bool publishingRegistrationAttempted = true;
    private string publishingCapability = "proof", publishingAudioSessionId = "audio", publishingBroadcastSessionId = "189";
    private string publishingAuthorization = "Bearer test", serverBaseUrl = "https://offline.invalid";
    private int publishingStopGeneration, broadcastAudioDrainGeneration, currentSessionGeneration;
    private const float PublishingStopTimeoutSeconds = 10f;
    public bool LastBroadcastAudioDrainSucceeded = true;
    public bool IsRecording => false;
    public bool IsStarting => false;
    public bool FailStop;
    public bool IsServerQuranPublishingStopConfirmed => !publishingRegistrationAttempted || publishingStopConfirmed;
    private class PublishingSessionResponse { public bool success; public string session_id, broadcast_id, status; }
    private void CancelPublishingHeartbeat() { Harness.Events.Add("heartbeat-cancel"); }
    private IEnumerator DrainPrayerPcm() { yield break; }
    public IEnumerator WaitForBroadcastAudioDrain(float timeout) { Harness.Events.Add("drain"); yield return null; }
    public void StopCapture(bool deferPublicationStop)
    {
        Harness.Events.Add("capture-stop");
        if (FailStop) { FailStop = false; throw new InvalidOperationException("capture stop"); }
    }
    public void StopCapture() { StopCapture(false); }
    public void NoRegistration() { publishingRegistrationAttempted = false; }
}
namespace UnityEngine
{
    public static class JsonUtility
    {
        public static T FromJson<T>(string json) { return Newtonsoft.Json.JsonConvert.DeserializeObject<T>(json); }
    }
}

public partial class ImamBroadcastSessionManager : MonoBehaviour
{
    private bool isBroadcastStartingOrActive = true, isBroadcastStopping, broadcastStartRequestInProgress;
    private bool broadcastDatabaseStartSucceeded = true, sceneExitInProgress, sceneExitStopPending;
    private bool useAzureSTT;
    private string activatedBroadcastSessionId = "189", mosqueId = "29", imamId = "imam";
    private string url = "https://offline.invalid/broadcast_sessions", apiKey = "test";
    private int broadcastStartupGeneration;
    private class BroadcastSessionRecord { public long id; }
    private const float SceneExitDrainTimeoutSeconds = 15f;
    private string activeBroadcastDisplayName;
    private enum ManualBroadcastType { None }
    private ManualBroadcastType activeManualBroadcastType, selectedManualBroadcastType;
    public GameObject startButton = new GameObject(), stopButton = new GameObject();
    public PrayerStateManager prayerStateManager = new PrayerStateManager();
    public ImamAudioCaptureManager imamAudioCapture = new ImamAudioCaptureManager();
    public ImamSTT imamSTT;
    private void UpdateBroadcastScheduleCard() { }
    private void SendEndBroadcastToWorshippers() { Harness.Events.Add("END"); }
    public void NoActivation() { activationMayExist = false; activatedBroadcastSessionId = ""; }
    public void MissingIdentity() { activatedBroadcastSessionId = ""; }
    public void ChangedSelection() { mosqueId = "999"; imamId = "other"; }
    public void ActivationPending() { broadcastStartRequestInProgress = true; }
    public void ActivationSettled() { broadcastStartRequestInProgress = false; }
    public void Setup() { activationMayExist = true; }
    public IEnumerator Activate() { activationMayExist = false; activatedBroadcastSessionId = ""; return StartBroadcastCoroutine(); }
    public bool ActivationInFlight => broadcastStartRequestInProgress;
    public void DisableShutdown() { SuspendShutdownAttempt(); }
}

public static class Harness
{
    public static List<string> Events = new List<string>(), Urls = new List<string>();
    public static Queue<(int code, string body)> Replies = new Queue<(int, string)>();
    public static bool DeferManager;
    public static Queue<IEnumerator> Pending = new Queue<IEnumerator>();
    const string Inactive = "[{\"id\":189,\"mosque_id\":29,\"imam_id\":\"imam\",\"status\":\"inactive\"}]";
    const string Ack = "{\"success\":true,\"session_id\":\"audio\",\"broadcast_id\":\"189\",\"status\":\"stopped\"}";
    static int passed;
    public static int StartRequests;
    public static void Run(IEnumerator work)
    {
        int ticks = 0;
        while (work.MoveNext())
        {
            if (++ticks > 1000) throw new Exception("Unbounded coroutine");
            if (work.Current is IEnumerator nested) Run(nested);
            Time.realtimeSinceStartup += 1;
        }
    }
    static void Check(bool condition, string message) { if (!condition) throw new Exception(message); }
    static ImamBroadcastSessionManager Fresh()
    {
        Events.Clear(); Urls.Clear(); Replies.Clear(); Pending.Clear(); DeferManager = false; StartRequests = 0; Time.realtimeSinceStartup = 0;
        GlobalUIManager.Instance = new GlobalUIManager();
        var manager = new ImamBroadcastSessionManager(); manager.Setup(); return manager;
    }
    static void Reply(int code, string body) { Replies.Enqueue((code, body)); }
    static void Test(string name, Action action) { action(); passed++; Console.WriteLine("PASS " + name); }
    static void Failed(ImamBroadcastSessionManager m)
    {
        Check(!m.IsBroadcastShutdownComplete && !m.startButton.active && m.stopButton.active, "Start must remain blocked");
        Check(!GlobalUIManager.Instance.loading && GlobalUIManager.Instance.error, "Failure must release overlay and display error");
        Check(m.prayerStateManager.resets == 0, "No premature Prayer State reset");
    }
    public static int Main()
    {
        Test("normal stop verifies ownership and row before Start", () => {
            var m = Fresh(); Reply(200, Ack); Reply(200, Inactive); m.StopBroadcast();
            Check(m.IsBroadcastShutdownComplete && m.startButton.active && !m.stopButton.active, "Successful completion");
            Check(!GlobalUIManager.Instance.loading && m.prayerStateManager.resets == 1, "UI and Prayer State completion");
            Check(Events.IndexOf("capture-stop") < Events.IndexOf("drain") && Events.IndexOf("drain") < Events.IndexOf("END") &&
                Events.IndexOf("END") < Events.IndexOf("publication") && Events.IndexOf("publication") < Events.IndexOf("PATCH"), "Audio/publication ordering");
        });
        Test("lost PATCH response reconciles inactive exact row", () => {
            var m = Fresh(); Reply(200, Ack); Reply(503, ""); Reply(200, Inactive); m.StopBroadcast();
            Check(m.IsBroadcastShutdownComplete && Events.Contains("GET"), "Exact reconciliation required");
        });
        Test("empty successful PATCH does not confirm shutdown", () => {
            var m = Fresh(); Reply(200, Ack);
            for (int i = 0; i < 4; i++) Reply(200, "[]"); m.StopBroadcast(); Failed(m);
        });
        Test("database retry preserves original identity and skips final audio", () => {
            var m = Fresh(); Reply(200, Ack); for (int i = 0; i < 4; i++) Reply(503, "");
            m.StopBroadcast(); Failed(m); m.ChangedSelection(); Reply(200, Inactive); m.StopBroadcast();
            Check(m.IsBroadcastShutdownComplete, "Retry should complete");
            Check(Events.Count(x => x == "drain") == 1 && Events.Count(x => x == "END") == 1 && Events.Count(x => x == "publication") == 1, "Retry repeated completed work");
            Check(Urls.Where(x => x.Contains("broadcast_sessions")).All(x => x.Contains("id=eq.189") && x.Contains("mosque_id=eq.29") && !x.Contains("999")), "Retargeted cleanup");
        });
        Test("unconfirmed publication still deactivates DB and remains blocked", () => {
            var m = Fresh(); Reply(503, ""); Reply(503, ""); Reply(200, Inactive); m.StopBroadcast(); Failed(m);
            Reply(200, Ack); m.StopBroadcast(); Check(m.IsBroadcastShutdownComplete, "Publication retry should complete");
            Check(Events.Count(x => x == "PATCH") == 1 && Events.Count(x => x == "END") == 1, "Completed DB/audio repeated");
        });
        Test("wrong publication ACK cannot authorize Start", () => {
            var m = Fresh(); Reply(200, Ack.Replace("189", "190")); Reply(200, "{}"); Reply(200, Inactive);
            m.StopBroadcast(); Failed(m);
        });
        Test("missing exact ID never broadens PATCH", () => {
            var m = Fresh(); m.MissingIdentity(); Reply(200, Ack); m.StopBroadcast(); Failed(m);
            Check(!Events.Contains("PATCH") && !Events.Contains("GET"), "Broad cleanup sent");
        });
        Test("pre-activation cancellation needs no remote mutation", () => {
            var m = Fresh(); m.NoActivation(); m.imamAudioCapture.NoRegistration(); m.StopBroadcast();
            Check(m.IsBroadcastShutdownComplete && Urls.Count == 0, "Pre-activation stop");
        });
        Test("activation wait is bounded and can retry after it settles", () => {
            var m = Fresh(); m.ActivationPending(); Reply(200, Ack); m.StopBroadcast(); Failed(m);
            Check(Time.realtimeSinceStartup < 40 && !Events.Contains("PATCH"), "Activation race");
            m.ActivationSettled(); Reply(200, Inactive); m.StopBroadcast(); Check(m.IsBroadcastShutdownComplete, "Settled activation retry");
        });
        Test("transport exception releases loading and retains retry state", () => {
            var m = Fresh(); Reply(200, Ack); Reply(200, "THROW"); m.StopBroadcast(); Failed(m);
            Reply(200, Inactive); m.StopBroadcast(); Check(m.IsBroadcastShutdownComplete, "Exception recovery");
        });
        Test("capture stop exception cannot strand loading or authorize Start", () => {
            var m = Fresh(); m.imamAudioCapture.FailStop = true;
            Reply(200, Ack); Reply(200, Inactive); m.StopBroadcast(); Failed(m);
            m.StopBroadcast(); Check(m.IsBroadcastShutdownComplete && Events.Count(x => x == "capture-stop") == 2,
                "Acquisition failure must remain retryable");
        });
        Test("audio drain failure still performs bounded verified teardown", () => {
            var m = Fresh(); m.imamAudioCapture.LastBroadcastAudioDrainSucceeded = false;
            Reply(200, Ack); Reply(200, Inactive); m.StopBroadcast(); Check(m.IsBroadcastShutdownComplete, "Drain failure should not strand remote owner");
        });
        Test("duplicate completed Stop has no requests or Prayer State resets", () => {
            var m = Fresh(); Reply(200, Ack); Reply(200, Inactive); m.StopBroadcast(); int count = Events.Count;
            m.StopBroadcast(); Check(count == Events.Count && m.prayerStateManager.resets == 1, "Duplicate Stop changed completed state");
        });
        Test("overlapping Stop clicks join one attempt with loading held", () => {
            var m = Fresh(); DeferManager = true; m.StopBroadcast(); m.StopBroadcast();
            m.TryStartGuardForTest(); Check(StartRequests == 0, "Start accepted during shutdown");
            Check(Pending.Count == 1 && GlobalUIManager.Instance.loading && GlobalUIManager.Instance.owner == m &&
                !m.IsBroadcastShutdownComplete && !m.startButton.active, "Concurrent stop or premature UI completion");
            Reply(200, Ack); Reply(200, Inactive); Run(Pending.Dequeue());
            Check(m.IsBroadcastShutdownComplete && Events.Count(x => x == "END") == 1, "Duplicate shutdown");
        });
        Test("real Start guard rejects unresolved cleanup and accepts verified completion", () => {
            var m = Fresh(); m.TryStartGuardForTest(); Check(StartRequests == 0, "Overlapping Start accepted");
            Reply(200, Ack); for (int i = 0; i < 4; i++) Reply(503, ""); m.StopBroadcast();
            m.TryStartGuardForTest(); Check(StartRequests == 0, "Unresolved cleanup allowed Start");
            Reply(200, Inactive); m.StopBroadcast(); m.TryStartGuardForTest();
            Check(StartRequests == 1 && m.IsBroadcastShutdownComplete, "Verified completion did not unlock Start");
        });
        Test("failed scene-exit boundary retains retryable manager", () => {
            var m = Fresh(); Reply(200, Ack); for (int i = 0; i < 4; i++) Reply(503, "");
            Run(m.StopBroadcastAndWait()); Failed(m); Reply(200, Inactive);
            Run(m.StopBroadcastAndWait()); Check(m.IsBroadcastShutdownComplete, "Exit retry should complete");
        });
        Test("disabled coordinator releases overlay and retains cleanup identity", () => {
            var m = Fresh(); DeferManager = true; m.StopBroadcast(); m.DisableShutdown();
            Check(!GlobalUIManager.Instance.loading && !m.IsBroadcastShutdownComplete && Pending.Count == 0,
                "Disabled attempt stranded UI or falsely completed");
            Reply(200, Ack); Reply(200, Inactive); m.StopBroadcast(); Run(Pending.Dequeue());
            Check(m.IsBroadcastShutdownComplete, "Interrupted attempt could not reconcile original session");
        });
        Test("exact row validator rejects malformed and mismatched data", () => {
            foreach (string bad in new[] { "", "null", "{}", "[]", "[null]", "[1]", "invalid", Inactive.Replace("189", "190"), Inactive.Replace("29", "30"), Inactive.Replace("imam\"", "other\""), Inactive.Replace("inactive", "active"), "[" + Inactive.Trim('[', ']') + "," + Inactive.Trim('[', ']') + "]" })
                Check(!ImamBroadcastSessionManager.IsExactInactiveSession(bad, "189", "29", "imam"), "Accepted invalid row: " + bad);
            Check(ImamBroadcastSessionManager.IsExactInactiveSession(Inactive, "189", "29", "imam"), "Valid row rejected");
            Check(!ImamBroadcastSessionManager.IsExactInactiveSession(Inactive, "", "29", "imam"), "Missing identity accepted");
        });
        Test("existing warning panel uncovers Stop after bounded failure notice", () => {
            Fresh(); var ui = GlobalUIManager.Instance; ui.ShowTransientWarning("retry");
            Check(ui.error, "Warning not shown"); ui.ExpireWarnings(); Check(!ui.error, "Retry controls remain covered");
        });
        Test("old transient warning cannot hide a newer network failure", () => {
            Fresh(); var ui = GlobalUIManager.Instance; ui.ShowTransientWarning("retry"); ui.Offline();
            ui.ExpireWarnings(); Check(ui.error, "Network-loss panel hidden by old timer");
        });
        Test("activation PATCH targets one selected historical row", () => {
            var m = Fresh(); Reply(200, "[{\"id\":189}]"); Reply(200, "[{\"id\":189}]"); Run(m.Activate());
            Check(!m.ActivationInFlight && Urls[0].Contains("limit=1") && Urls[1].Contains("&id=eq.189"), "Broad activation or stuck flag");
            Reply(200, Ack); Reply(200, Inactive); m.StopBroadcast(); Check(m.IsBroadcastShutdownComplete, "Activation-stop cycle");
        });
        Test("lost activation PATCH response retains exact ID for cleanup", () => {
            var m = Fresh(); DeferManager = true;
            Reply(200, "[{\"id\":189}]"); Reply(503, ""); Run(m.Activate());
            Check(!m.ActivationInFlight && Pending.Count == 1, "Failure did not enter verified shutdown");
            Reply(200, Ack); Reply(200, Inactive); Run(Pending.Dequeue());
            Check(m.IsBroadcastShutdownComplete && Urls.Last().Contains("id=eq.189"), "Lost response identity discarded");
        });
        Test("lost creation response fails closed without broad cleanup", () => {
            var m = Fresh(); DeferManager = true;
            Reply(200, "[]"); Reply(503, ""); Run(m.Activate());
            Reply(200, Ack); Run(Pending.Dequeue()); Failed(m);
            Check(Events.Count(x => x == "PATCH") == 0, "Unknown created identity caused broad mutation");
        });
        Test("activation exception always releases in-flight tracking", () => {
            var m = Fresh(); Reply(200, "THROW");
            try { Run(m.Activate()); } catch (InvalidOperationException) { }
            Check(!m.ActivationInFlight, "Exception stranded activation flag");
        });
        Console.WriteLine("Passed " + passed + " offline regression groups."); return 0;
    }
}
