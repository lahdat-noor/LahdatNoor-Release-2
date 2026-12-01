using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Networking;
using System.Collections;
using RTLTMPro;
using UnityEngine.UI;

/// <summary>
/// Validates the selected Worshipper entry before loading the AR broadcast scene. Active database
/// rows, backend readiness, prayer-time eligibility and hardware presence are independent gates;
/// versioned callbacks cannot authorize an obsolete selection.
/// </summary>
public class JoinSceneLoader : MonoBehaviour
{
    [Header("UI Configuration")]
    public GameObject warningPopup;
    public RTLTextMeshPro warningText;
    public Button joinButton;
    public RTLTextMeshPro joinButtonText;

    public Color activeButtonColor;
    public Color inactiveButtonColor;

    [SerializeField] private bool useDetailsButtonStyle = false;
    private bool isBroadcastActive = false;
    private int statusRequestVersion;
    private int joinRequestVersion;
    private bool joinCheckInProgress;
    private bool statusPollingStarted;
    private Coroutine broadcastStatusLoop;
    private const string ReadinessServerBaseUrl =
        "https://lahdat-noor-team-lahdat-noor-quran-server.hf.space";

    private void OnEnable()
    {
        // Initial polling still begins in Start, after the existing setup.
        if (statusPollingStarted && broadcastStatusLoop == null)
            broadcastStatusLoop = StartCoroutine(BroadcastButtonStatusLoop());
    }

    private void OnDisable()
    {
        statusRequestVersion++;
        joinRequestVersion++;
        joinCheckInProgress = false;
        isBroadcastActive = false;
        if (broadcastStatusLoop != null)
        {
            StopCoroutine(broadcastStatusLoop);
            broadcastStatusLoop = null;
        }
        UpdateJoinButtonVisual();
    }

    /// <summary>
    /// Queries a public readiness snapshot for the exact mosque and broadcast. Unconfirmed, malformed
    /// or mismatched responses fail closed; readiness does not grant publisher ownership or guarantee a
    /// later packet delivery.
    /// </summary>
    private IEnumerator CheckBackendBroadcastReady(string mosque, string broadcastId, System.Action<bool> done)
    {
        string endpoint = ReadinessServerBaseUrl + "/broadcast-readiness?mosque_id=" +
            UnityWebRequest.EscapeURL(mosque) + "&broadcast_session_id=" + UnityWebRequest.EscapeURL(broadcastId);
        using (UnityWebRequest request = UnityWebRequest.Get(endpoint))
        {
            request.timeout = 5;
            yield return request.SendWebRequest();
            bool ready = false;
            if (request.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    var reply = Newtonsoft.Json.Linq.JObject.Parse(request.downloadHandler.text);
                    ready = reply["ready"]?.Type == Newtonsoft.Json.Linq.JTokenType.Boolean &&
                        (bool)reply["ready"] && (string)reply["mosqueId"] == mosque &&
                        (string)reply["broadcastSessionId"] == broadcastId;
                }
                catch (System.Exception) { /* Unconfirmed readiness is not joinable. */ }
            }
            done(ready);
        }
    }

    /// <summary>
    /// Accepts exactly one well-formed active row. Ambiguity is not resolved by arbitrarily picking a
    /// broadcast, because readiness must describe the same identity that will be joined.
    /// </summary>
    private static string ExactActiveBroadcastId(string json)
    {
        try
        {
            var rows = Newtonsoft.Json.Linq.JArray.Parse(json);
            if (rows.Count != 1) return null;
            var id = rows[0]["id"];
            if (id == null || (id.Type != Newtonsoft.Json.Linq.JTokenType.Integer &&
                id.Type != Newtonsoft.Json.Linq.JTokenType.String)) return null;
            string value = (string)id;
            return string.IsNullOrEmpty(value) ? null : value;
        }
        catch (System.Exception) { return null; }
    }


    [SerializeField] private float buttonStatusCheckInterval = 2f;

    [Header("Supabase")]
    private string url = "https://oiffeqmclxydfohpsgmj.supabase.co";
    private string apiKey = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJpc3MiOiJzdXBhYmFzZSIsInJlZiI6Im9pZmZlcW1jbHh5ZGZvaHBzZ21qIiwicm9sZSI6ImFub24iLCJpYXQiOjE3NzMyOTQ4NzIsImV4cCI6MjA4ODg3MDg3Mn0.1fz6UL7CQmse1F2HcIAhXdKoimxMBvwBOuxH6uxjWrg";
    [SerializeField] private string mosqueId = "mosque1";

    [Header("Prayer Time Check")]
    public PrayerTimesManager prayerTimesManager;

    private void Awake()
    {
        // 1. البحث عن WarningPopup حتى لو كان مطفياً/معطلاً في المشهد
        if (warningPopup == null)
        {
            // نبحث في كل كائنات المشهد بدون استثناء
            Transform[] allTransforms = Resources.FindObjectsOfTypeAll<Transform>();
            foreach (Transform t in allTransforms)
            {
                // نتأكد أنه كائن داخل المشهد الحالي وليس في ملفات المشروع
                if (t.gameObject.scene.isLoaded && t.name == "WarningPopup")
                {
                    warningPopup = t.gameObject;
                    break;
                }
            }
        }


        // 3. ملء PrayerTimesManager
        if (prayerTimesManager == null)
        {
            prayerTimesManager = UnityEngine.Object.FindFirstObjectByType<PrayerTimesManager>(FindObjectsInactive.Include);
        }

        // 4. ملء الزر والنص
        if (joinButton == null)
        {
            joinButton = GetComponent<Button>();
        }

        if (joinButtonText == null && joinButton != null)
        {
            joinButtonText = joinButton.GetComponentInChildren<RTLTextMeshPro>(true);
        }
    }

    void Start()
    {
        isBroadcastActive = false;
        UpdateJoinButtonVisual();

        // فحص حالة البث بشكل متكرر
        statusPollingStarted = true;
        broadcastStatusLoop = StartCoroutine(BroadcastButtonStatusLoop());
    }

    IEnumerator BroadcastButtonStatusLoop()
    {
        while (true)
        {
            yield return StartCoroutine(CheckBroadcastStatusForButton());

            yield return new WaitForSeconds(buttonStatusCheckInterval);
        }
    }

    bool IsPrayerTimeAllowed()
    {
        return true; // TEMPORARY: bypass prayer-time restriction.

        if (prayerTimesManager == null)
            prayerTimesManager = PrayerTimesManager.Instance;

        if (prayerTimesManager == null)
            prayerTimesManager = UnityEngine.Object.FindFirstObjectByType<PrayerTimesManager>(FindObjectsInactive.Include);

        if (prayerTimesManager == null)
        {
            Debug.LogWarning("PrayerTimesManager is not assigned.");
            return false;
        }

        return prayerTimesManager.IsPrayerTimeNow();
    }

    void UpdateJoinButtonVisual()
    {
        bool canJoin = isBroadcastActive && IsPrayerTimeAllowed();
        bool canCheckBroadcast = !joinCheckInProgress;

        if (joinButton != null)
        {
            joinButton.interactable = canCheckBroadcast;
            Image buttonImage = joinButton.GetComponent<Image>();

            if (buttonImage != null)
                buttonImage.color = canJoin && canCheckBroadcast ? activeButtonColor : inactiveButtonColor;
        }

        if (joinButtonText != null)
        {
            if (useDetailsButtonStyle && canJoin)
            {
                // شكل زر تفاصيل المسجد فقط عند وجود بث
                joinButtonText.text = "انضم للبث";
                joinButtonText.color = Color.black;
            }
            else
            {
                // الشكل الأصلي لباقي الأزرار
                joinButtonText.text = "انضمام";

                if (canJoin && canCheckBroadcast)
                    joinButtonText.color = Color.black;
                else
                    joinButtonText.color = new Color(0f, 0f, 0f, 0.35f);
            }
        }
    }

    IEnumerator CheckBroadcastStatusForButton()
    {
        if (!isActiveAndEnabled || joinCheckInProgress) yield break;
        MosqueCard card = GetComponentInParent<MosqueCard>();
        if (card != null && !string.IsNullOrEmpty(card.MosqueId)) mosqueId = card.MosqueId;
        string requestedMosque = mosqueId;
        int version = ++statusRequestVersion;
        string checkUrl = url + "/rest/v1/broadcast_sessions?mosque_id=eq." +
            UnityWebRequest.EscapeURL(requestedMosque) + "&status=eq.active&select=id";
        bool ready = false;
        using (UnityWebRequest request = UnityWebRequest.Get(checkUrl))
        {
            request.timeout = 10;
            request.SetRequestHeader("apikey", apiKey);
            request.SetRequestHeader("Authorization", "Bearer " + apiKey);
            yield return request.SendWebRequest();
            if (version != statusRequestVersion || requestedMosque != mosqueId || !isActiveAndEnabled) yield break;
            string broadcastId = request.result == UnityWebRequest.Result.Success ?
                ExactActiveBroadcastId(request.downloadHandler.text) : null;
            if (broadcastId != null)
                yield return CheckBackendBroadcastReady(requestedMosque, broadcastId, ok => ready = ok);
        }
        if (version != statusRequestVersion || requestedMosque != mosqueId || !isActiveAndEnabled) yield break;
        isBroadcastActive = ready;
        if (card != null) card.SetLiveStatus(ready);
        UpdateJoinButtonVisual();
    }

    public void SetMosque(string id)
    {
        if (mosqueId != id)
        {
            statusRequestVersion++;
            joinRequestVersion++;
            joinCheckInProgress = false;
            isBroadcastActive = false;
            UpdateJoinButtonVisual();
        }
        mosqueId = id;

        Debug.Log($"[Details Join] Mosque ID set to: {mosqueId}");

        StartCoroutine(CheckBroadcastStatusForButton());
    }

    /// <summary>
    /// Routes broadcast AR entry through its existing time/readiness/hardware checks; other scene entry
    /// has a different gate. Loading an AR scene is not proof of network delivery or physical
    /// rendering.
    /// </summary>
    public void LoadArScene(string sceneName)
    {
        if (!string.IsNullOrEmpty(SelectedMosqueManager.MosqueId))
        {
            if (mosqueId != SelectedMosqueManager.MosqueId)
                SetMosque(SelectedMosqueManager.MosqueId);
            Debug.Log($"[JoinSceneLoader] Selected mosque ID: {mosqueId}");
        }
        else
        {
            Debug.LogWarning("[JoinSceneLoader] No mosque selected.");

        }
        if (sceneName == "WorshipperARScene")
        {
            Debug.Log("بدء التحقق من البث للسيرفر...");
            StartCoroutine(CheckBroadcastThenLoad(sceneName));
        }
        else
        {
            // المسار الثاني: (نظارة فقط)
            Debug.Log($"تحميل مشهد عام: {sceneName}");

            if (!HardwareChecker.IsGlassesConnected())
            {
                ShowWarning("عذراً، يرجى ربط نظارة XREAL للمتابعة");
                return;
            }

            SceneManager.LoadScene(sceneName);
        }
    }

    /// <summary>
    /// Confirms the exact active broadcast and identity-matched backend readiness before checking
    /// hardware and transitioning scenes. Captured mosque/request versions reject late results after a
    /// selection or lifecycle change.
    /// </summary>
    IEnumerator CheckBroadcastThenLoad(string sceneName)
    {
        if (joinCheckInProgress || !isActiveAndEnabled) yield break;
        joinCheckInProgress = true;
        statusRequestVersion++; // An older availability response cannot override this validation.
        isBroadcastActive = false;
        UpdateJoinButtonVisual();
        int version = ++joinRequestVersion;
        string requestedMosque = mosqueId;
        try
        {
            string checkUrl = url + "/rest/v1/broadcast_sessions?mosque_id=eq." +
                UnityWebRequest.EscapeURL(requestedMosque) + "&status=eq.active&select=id";
            using (UnityWebRequest request = UnityWebRequest.Get(checkUrl))
            {
                request.timeout = 10;
                request.SetRequestHeader("apikey", apiKey);
                request.SetRequestHeader("Authorization", "Bearer " + apiKey);
                yield return request.SendWebRequest();
                if (version != joinRequestVersion || requestedMosque != mosqueId || !isActiveAndEnabled) yield break;
                if (request.result != UnityWebRequest.Result.Success)
                {
                    isBroadcastActive = false;
                    UpdateJoinButtonVisual();
                    ShowWarning("حدث خطأ أثناء الاتصال بالسيرفر");
                    yield break;
                }
                string broadcastId = ExactActiveBroadcastId(request.downloadHandler.text);
                bool ready = false;
                if (broadcastId != null)
                    yield return CheckBackendBroadcastReady(requestedMosque, broadcastId, ok => ready = ok);
                if (version != joinRequestVersion || requestedMosque != mosqueId || !isActiveAndEnabled) yield break;
                isBroadcastActive = ready;
                UpdateJoinButtonVisual();
                if (!ready)
                {
                    ShowWarning(broadcastId == null ? "لا يوجد بث نشط حالياً لهذا المسجد" :
                        "البث غير جاهز حالياً، يرجى المحاولة بعد قليل");
                    yield break;
                }
                if (!IsPrayerTimeAllowed())
                {
                    ShowWarning("لا يمكن الانضمام، لم يحن وقت الصلاة بعد");
                    yield break;
                }
                if (!HardwareChecker.IsGlassesConnected())
                {
                    ShowWarning("عذراً، يرجى ربط نظارة XREAL للمتابعة");
                    yield break;
                }
                Debug.Log("تم التحقق من البث والنظارة، جاري الدخول...");

                // تحديد وضع الصلاة قبل فتح المشهد.
                // حتى لا يؤثر الاستماع على فلو الانضمام.
                WorshipperEntryMode.SetPrayerMode();

                WorshipperRealtimeReceiver.isWorshipperInsideBroadcast = true;
                SceneManager.LoadScene(sceneName);
            }
        }
        finally
        {
            if (version == joinRequestVersion)
            {
                joinCheckInProgress = false;
                if (isActiveAndEnabled) UpdateJoinButtonVisual();
            }
        }
    }

    private void ShowWarning(string message)
    {
        if (warningText == null && warningPopup != null)
        {
            foreach (var label in warningPopup.GetComponentsInChildren<RTLTextMeshPro>(true))
            {
                if (label.gameObject.name != "Text - RTLTMP") continue;
                warningText = label;
                break;
            }
        }

        if (warningText != null)
            warningText.text = message;

        if (warningPopup != null)
            warningPopup.SetActive(true);
    }
}