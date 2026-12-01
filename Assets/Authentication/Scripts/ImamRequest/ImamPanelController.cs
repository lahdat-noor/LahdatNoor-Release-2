using RTLTMPro;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>
/// Manages the Imam's panel, handles request status tracking with dynamic UI updates,
/// and implements automated navigation for approved users.
/// </summary>
public class ImamPanelController : MonoBehaviour
{
    public static ImamPanelController Instance;

    [Header("Supabase Configuration")]
    public SupabaseConfig config;

    private string requestSupabaseUrl;
    private string requestPublishableKey;

    private bool HasRequestConfiguration =>
        !string.IsNullOrWhiteSpace(requestSupabaseUrl) &&
        !string.IsNullOrWhiteSpace(requestPublishableKey);

    [Header("Main Panels")]
    public GameObject requestFormPanel;
    public GameObject trackingStatusPanel;
    public GameObject mainImamWorkspacePanel;

    [Header("Initial Loading UI")]
    public GameObject initialStatusLoadingPanel;

    [Header("Bottom Navigation")]
    public GameObject bottomNavPanel;

    [Header("Tracking Status Display")]
    public RTLTextMeshPro mosqueNameText;
    public RTLTextMeshPro nationalAddressText;
    public RTLTextMeshPro associationIdText;
    public RTLTextMeshPro dateText;
    public RTLTextMeshPro statusTitleText;
    public Image statusBackground;

    [Header("Tracking Notes")]
    public GameObject approvedNoteObject;
    public GameObject rejectedNoteObject;
    public RTLTextMeshPro rejectionReasonText;
    public Button startJourneyButton;

    // Defined colors based on project design requirements
    [Header("Status Color Settings")]
    private readonly Color PendingBg = new Color32(246, 230, 190, 255); // #F6E6BE
    private readonly Color PendingTxt = new Color32(219, 166, 82, 255); // #DBA652
    private readonly Color approvedBg = new Color32(0xDD, 0xF3, 0xDF, 255); // #DDF3DF
    private readonly Color approvedTxt = new Color32(0x50, 0x9F, 0x5D, 255); // #509F5D
    private readonly Color rejectedBg = new Color32(0xF8, 0xDC, 0xDC, 255); // #F8DCDC
    private readonly Color rejectedTxt = new Color32(0xC7, 0x45, 0x45, 255); // #C74545

    [Header("Reusable Popup")]
    public GameObject popupContainer;
    public RTLTextMeshPro popupMessageText;
    public Button popupActionButton;

    [Header("Edit UI Reference")]
    public GameObject editFormPanel; // البانيل التي تحتوي على الـ InputFields
    public TMP_InputField editMosqueNameInput;
    public TMP_InputField editNationalAddressInput;
    public TMP_InputField editAssociationIdInput;


    private string userId;
    private string accessToken;
    private System.Action onPopupCloseCallback;

    // Ensures HTTP requests do not use a locally cached, expired access token.
    // No scene changes or sign-out actions are performed here.
    private IEnumerator EnsureImamAccessToken(System.Action<bool> onComplete)
    {
        bool valid = false;
        yield return SupabaseSessionManager.EnsureValidAccessToken(
            config,
            success => valid = success,
            "refresh_token"
        );

        if (valid && PlayerPrefs.GetString("user_id", "") == userId)
        {
            accessToken = PlayerPrefs.GetString("access_token", "");
            onComplete?.Invoke(!string.IsNullOrWhiteSpace(accessToken));
        }
        else
        {
            onComplete?.Invoke(false);
        }
    }

    private string lastFetchedName;
    private string lastFetchedAddress;
    private string lastFetchedAssociation;

    private void Awake()
    {
        // Capture before deferred destruction of the scene-owned configuration host.
        if (config != null)
        {
            requestSupabaseUrl = config.supabaseUrl;
            requestPublishableKey = config.publishableKey;
        }
        Instance = this;
        // Disable the footer before its Start() can open the default home tab.
        InitializeUI();
    }

    private void SetFooterVisible(bool visible)
    {
        if (bottomNavPanel == null)
        {
            GameObject header = GameObject.Find("HeaderPanel");

            if (header != null)
            {
                Transform footer = header.transform.Find("BottomNavPanel (1)");

                if (footer != null)
                    bottomNavPanel = footer.gameObject;
            }
        }

        if (bottomNavPanel != null)
            bottomNavPanel.SetActive(visible);
    }

    public void Start() => RefreshRequestStatus();

    public void RefreshRequestStatus() => RefreshRequestStatus(false);

    private void RefreshRequestStatus(bool forceFetch)
    {
        string currentRole = PlayerPrefs.GetString("role", "").Trim();

        if (currentRole == "Worshipper")
        {
            Debug.Log("[Imam] Worshipper account detected.");
            SceneManager.LoadScene("WorshipperHomeScene");
            return;
        }

        if (currentRole == "Admin")
        {
            Debug.Log("[Imam] Admin account detected.");
            SceneManager.LoadScene("AdminScene");
            return;

        }
        PollDebug($"foreground refresh requested; alreadyRefreshing={isRefreshing}");
        if (isRefreshing) return;
        isRefreshing = true;
        ShowStatusLoading();
        InitializeUI();
        editFormPanel?.SetActive(false);
        userId = PlayerPrefs.GetString("user_id", "");
        accessToken = PlayerPrefs.GetString("access_token", "");

        // [Our Fix] Always verify the current imam's status from Supabase.
        // Do not rely on a saved approval flag from a previous login.
        if (!string.IsNullOrEmpty(userId) && !string.IsNullOrEmpty(accessToken))
        {
            // Resolve the request before allowing any workspace navigation.
            StartCoroutine(CheckMosqueRequestStatusCoroutine());
        }
        else
        {
            Debug.LogWarning("[Imam] No saved login session.");

            FinishStatusLoading();

            // Return to authentication scene
            SceneManager.LoadScene(0);
        }
    }

    private void InitializeUI()
    {
        requestFormPanel?.SetActive(false);
        trackingStatusPanel?.SetActive(false);
        mainImamWorkspacePanel?.SetActive(false);
        approvedNoteObject?.SetActive(false);
        rejectedNoteObject?.SetActive(false);
        popupContainer?.SetActive(false);
        SetFooterVisible(false);
    }

    private bool isRefreshing;
    private bool isFetchingRequestStatus;
    private Coroutine statusPollingCoroutine;
    private UnityWebRequest activeStatusRequest;
    private string lastDisplayedStatus;

    // Temporary diagnostics only; these fields never control polling or navigation.
    private bool pollDebugRunning;
    private int pollDebugBlockers = -1;
    private float pollDebugLastReport;

    private void PollDebug(string message)
    {
        Debug.Log($"[IMAM_POLL_DEBUG] t={Time.realtimeSinceStartup:F1} frame={Time.frameCount} {message}");
    }

    private string PollDebugStatus(string status)
    {
        return status == "Pending" || status == "Rejected" || status == "Approved"
            ? status : string.IsNullOrEmpty(status) ? "<none>" : "<unknown>";
    }

    private string PollDebugPanelState(GameObject panel)
    {
        if (panel == null) return "missing";
        return $"self:{panel.activeSelf}/hierarchy:{panel.activeInHierarchy}";
    }
    private void TracePollDebugState(string source, bool force = false)
    {
        int blockers = 0;
        if (!isActiveAndEnabled) blockers |= 1;
        if (isRefreshing) blockers |= 2;
        if (!HasRequestConfiguration) blockers |= 4;
        if (string.IsNullOrEmpty(userId)) blockers |= 8;
        if (string.IsNullOrEmpty(accessToken)) blockers |= 16;
        if (trackingStatusPanel == null || !trackingStatusPanel.activeInHierarchy) blockers |= 32;
        if (requestFormPanel != null && requestFormPanel.activeInHierarchy) blockers |= 64;
        if (editFormPanel != null && editFormPanel.activeInHierarchy) blockers |= 128;
        if (popupContainer != null && popupContainer.activeInHierarchy) blockers |= 256;
        if (!force && blockers == pollDebugBlockers && Time.realtimeSinceStartup - pollDebugLastReport < 30f)
            return;
        pollDebugBlockers = blockers;
        pollDebugLastReport = Time.realtimeSinceStartup;
        string reasons = "";
        if ((blockers & 1) != 0) reasons += "controller-disabled,";
        if ((blockers & 2) != 0) reasons += "foreground-refresh,";
        if ((blockers & 4) != 0) reasons += "config-missing,";
        if ((blockers & 8) != 0) reasons += "user-session-missing,";
        if ((blockers & 16) != 0) reasons += "token-missing,";
        if ((blockers & 32) != 0) reasons += "tracking-hidden,";
        if ((blockers & 64) != 0) reasons += "create-form-visible,";
        if ((blockers & 128) != 0) reasons += "edit-form-visible,";
        if ((blockers & 256) != 0) reasons += "popup-visible,";
        PollDebug($"{source} allowed={blockers == 0} blocked=[{reasons.TrimEnd(',')}] running={pollDebugRunning} handle={statusPollingCoroutine != null} fetching={isFetchingRequestStatus} baseline={PollDebugStatus(lastDisplayedStatus)} tracking={PollDebugPanelState(trackingStatusPanel)} form={PollDebugPanelState(requestFormPanel)} edit={PollDebugPanelState(editFormPanel)} popup={PollDebugPanelState(popupContainer)}");
    }

    private void OnPollDebugLogMessage(string condition, string stackTrace, LogType type)
    {
        // Observe Unity-reported iterator exceptions without catching or changing them.
        // Do not repeat exception contents, which could contain sensitive data.
        if (type == LogType.Exception && stackTrace != null && stackTrace.Contains("ImamPanelController"))
            PollDebug("Unity reported an ImamPanelController exception; inspect the original Console exception.");
    }

    private void OnEnable()
    {
        Application.logMessageReceived += OnPollDebugLogMessage;
        PollDebug("controller enabled");
        if (statusPollingCoroutine == null)
            statusPollingCoroutine = StartCoroutine(PollRequestStatusCoroutine());
        TracePollDebugState("enabled", true);
    }

    private bool CanPollRequestStatus()
    {
        TracePollDebugState("eligibility");
        return isActiveAndEnabled && !isRefreshing && HasRequestConfiguration &&
            !string.IsNullOrEmpty(userId) && !string.IsNullOrEmpty(accessToken) &&
            trackingStatusPanel != null && trackingStatusPanel.activeInHierarchy &&
            (requestFormPanel == null || !requestFormPanel.activeInHierarchy) &&
            (editFormPanel == null || !editFormPanel.activeInHierarchy) &&
            (popupContainer == null || !popupContainer.activeInHierarchy);
    }

    private bool CanPollWorkspaceMosque()
    {
        return isActiveAndEnabled &&
               !isRefreshing &&
               HasRequestConfiguration &&
               !string.IsNullOrEmpty(userId) &&
               !string.IsNullOrEmpty(accessToken) &&
               !string.IsNullOrEmpty(lastFetchedAssociation) &&
               mainImamWorkspacePanel != null &&
               mainImamWorkspacePanel.activeInHierarchy &&
               (requestFormPanel == null || !requestFormPanel.activeInHierarchy) &&
               (editFormPanel == null || !editFormPanel.activeInHierarchy) &&
               (popupContainer == null || !popupContainer.activeInHierarchy);
    }

    private IEnumerator PollRequestStatusCoroutine()
    {
        pollDebugRunning = true;
        PollDebug("poll coroutine started");
        try
        {
            var interval = new WaitForSecondsRealtime(15f);
            while (true)
            {
                yield return new WaitUntil(() =>
                    CanPollRequestStatus() || CanPollWorkspaceMosque());

                PollDebug("eligible; waiting 15s");
                yield return interval;

                TracePollDebugState("poll interval elapsed", true);

                if (CanPollRequestStatus())
                {
                    yield return FetchMosqueRequestStatusCoroutine(true);
                }
                else if (CanPollWorkspaceMosque())
                {
                    yield return CheckApprovedMosqueStatusCoroutine(true);
                }
            }
        }
        finally
        {
            pollDebugRunning = false;
            PollDebug($"poll coroutine ended; controllerEnabled={isActiveAndEnabled}");
        }
    }

    private void ShowStatusLoading()
    {
        GlobalUIManager.Instance?.HideLoading();

        if (initialStatusLoadingPanel != null)
        {
            initialStatusLoadingPanel.SetActive(true);
        }
    }

    private void LateUpdate()
    {
        TracePollDebugState("heartbeat");
    }

    private void FinishStatusLoading()
    {
        Canvas.ForceUpdateCanvases();

        // Hide the small loading panel
        if (initialStatusLoadingPanel != null)
        {
            initialStatusLoadingPanel.SetActive(false);
        }
        if (GlobalUIManager.Instance != null)
        {
            GlobalUIManager.Instance.HideLoading();
        }

        isRefreshing = false;

        TracePollDebugState(
            "foreground refresh finished", true);
    }

    public void RefreshRequestStatusAfterSubmission()
    {
        PollDebug("post-submission OK callback: refreshing status");
        RefreshRequestStatus(true);
    }

    private void OnDisable()
    {
        PollDebug("controller disabled; stopping coroutines");
        activeStatusRequest?.Abort();
        StopAllCoroutines();
        statusPollingCoroutine = null;
        activeStatusRequest = null;
        isFetchingRequestStatus = false;
        if (isRefreshing) FinishStatusLoading();
        TracePollDebugState("disabled", true);
        Application.logMessageReceived -= OnPollDebugLogMessage;
    }

    // Recovery only: an active mosque may remain after an approved request is removed.
    private IEnumerator CheckActiveMosqueCoroutine()
    {
        if (!HasRequestConfiguration)
        {
            PollDebug("recovery request blocked: configuration snapshot missing or empty");
            TriggerDynamicPopup("تعذر التحقق من حالة المسجد. يرجى المحاولة مجدداً.", RefreshRequestStatusAfterSubmission);
            yield break;
        }
        bool tokenReady = false;
        yield return EnsureImamAccessToken(success => tokenReady = success);
        if (!tokenReady)
        {
            TriggerDynamicPopup("تعذر التحقق من حالة المسجد. يرجى المحاولة مجدداً.", RefreshRequestStatusAfterSubmission);
            yield break;
        }

        string url = $"https://{requestSupabaseUrl}.supabase.co/rest/v1/mosque?imam_id=eq.{userId}&status=eq.Active&select=mosque_id&limit=2";

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.timeout = 30;
            request.SetRequestHeader("apikey", requestPublishableKey);
            request.SetRequestHeader("Authorization", $"Bearer {accessToken}");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                string json = request.downloadHandler.text.Trim();

                if (!json.StartsWith("[") || !json.EndsWith("]") ||
                    (json != "[]" && !System.Text.RegularExpressions.Regex.IsMatch(json, @"^\[\s*\]$") && !json.Contains("\"mosque_id\"")))
                {
                    TriggerDynamicPopup("تعذر التحقق من حالة المسجد. يرجى المحاولة مجدداً.", RefreshRequestStatusAfterSubmission);
                    yield break;
                }
                if (!System.Text.RegularExpressions.Regex.IsMatch(json, @"^\[\s*\]$"))
                {
                    var activeMosques = JsonHelper.FromJson<MosqueStatusRecord>(json);
                    if (activeMosques == null || activeMosques.Length != 1 || activeMosques[0].mosque_id <= 0)
                    {
                        TriggerDynamicPopup("تعذر تحديد مسجد نشط واحد لهذا الحساب", RefreshRequestStatusAfterSubmission);
                        yield break;
                    }

                    Debug.Log("[Imam] Active mosque found. Opening imam workspace.");

                    EnterWorkspace();

                    yield break;
                }

                ActivateRequestFormWithGuide();
            }
            else
            {
                Debug.LogError("[Our Fix] Active mosque check failed: " + request.error);

                TriggerDynamicPopup(
                    "تعذر التحقق من حالة المسجد. يرجى المحاولة مجدداً.",
                    RefreshRequestStatusAfterSubmission
                );
            }
        }
    }


    private IEnumerator CheckMosqueRequestStatusCoroutine()
    {
        ShowStatusLoading();
        try
        {
            yield return FetchMosqueRequestStatusCoroutine();
        }
        finally
        {
            FinishStatusLoading();
        }
    }

    private IEnumerator FetchMosqueRequestStatusCoroutine(bool background = false)
    {
        PollDebug($"fetch requested; background={background} busy={isFetchingRequestStatus}");
        if (background && isFetchingRequestStatus) yield break;
        // A foreground refresh waits for any cancelled background fetch to finish.
        while (isFetchingRequestStatus) yield return null;
        if (background && !CanPollRequestStatus()) yield break;

        isFetchingRequestStatus = true;
        try
        {
            yield return ReadMosqueRequestStatusCoroutine(background);
        }
        finally
        {
            activeStatusRequest = null;
            isFetchingRequestStatus = false;
            PollDebug($"fetch finished; background={background} guardReleased=true");
        }
    }

    private IEnumerator ReadMosqueRequestStatusCoroutine(bool background, bool retriedAfterRefresh = false)
    {
        if (!HasRequestConfiguration)
        {
            PollDebug("status request blocked: configuration snapshot missing or empty");
            if (!background)
                TriggerDynamicPopup("تعذر تحميل حالة الطلب. اضغط للمحاولة مجدداً.", RefreshRequestStatusAfterSubmission);
            yield break;
        }
        bool tokenReady = false;
        yield return EnsureImamAccessToken(success => tokenReady = success);
        if (!tokenReady)
        {
            if (!background)
                TriggerDynamicPopup("تعذر تحميل حالة الطلب. اضغط للمحاولة مجدداً.", RefreshRequestStatusAfterSubmission);
            yield break;
        }
        if (background && !CanPollRequestStatus()) yield break;

        string url = $"https://{requestSupabaseUrl}.supabase.co/rest/v1/mosque_request?imam_id=eq.{userId}&select=status,rejection_reason,mosque_name,national_address,association_id,created_at&order=created_at.desc,request_id.desc&limit=1";
        using UnityWebRequest request = UnityWebRequest.Get(url);
        request.timeout = 30;
        request.SetRequestHeader("apikey", requestPublishableKey);
        request.SetRequestHeader("Authorization", $"Bearer {accessToken}");

        activeStatusRequest = request;
        PollDebug($"HTTP send; background={background}");
        float pollDebugRequestStarted = Time.realtimeSinceStartup;
        var operation = request.SendWebRequest();
        if (background)
        {
            while (!operation.isDone)
            {
                if (!CanPollRequestStatus())
                {
                    PollDebug("background HTTP aborted: tracking eligibility lost");
                    request.Abort();
                    yield break;
                }
                yield return null;
            }
            if (!CanPollRequestStatus()) yield break;
        }
        else
        {
            yield return operation;
        }

        PollDebug($"HTTP completed; background={background} http={request.responseCode} result={request.result} success={request.result == UnityWebRequest.Result.Success} elapsed={Time.realtimeSinceStartup - pollDebugRequestStarted:F2}s");

        // A token can expire between the preflight check and the actual request.
        // Retry this read only once, and only for an expired-JWT response.
        if (!retriedAfterRefresh && request.responseCode == 401 &&
            request.downloadHandler != null &&
            request.downloadHandler.text.Contains("JWT expired"))
        {
            bool refreshed = false;
            yield return SupabaseSessionManager.RefreshAccessToken(
                config,
                success => refreshed = success,
                "refresh_token"
            );
            if (refreshed && PlayerPrefs.GetString("user_id", "") == userId)
            {
                accessToken = PlayerPrefs.GetString("access_token", "");
                yield return ReadMosqueRequestStatusCoroutine(background, true);
                yield break;
            }
        }

        if (request.result == UnityWebRequest.Result.Success)
        {
            string response = request.downloadHandler.text.Trim();
            RequestStatusRecord[] records = null;
            try
            {
                if (response.StartsWith("[") && response.EndsWith("]"))
                    records = JsonHelper.FromJson<RequestStatusRecord>(response);
            }
            catch (Exception exception)
            {
                PollDebug("request-status parsing exception; inspect existing Console error");
                Debug.LogError("[ImamPanelController] Invalid request status response: " + exception.Message);
            }

            PollDebug($"status response; background={background} rows={(records == null ? -1 : records.Length)}");
            if (records == null)
            {
                if (!background)
                    TriggerDynamicPopup("تعذر تحميل حالة الطلب. اضغط للمحاولة مجدداً.", RefreshRequestStatusAfterSubmission);
                yield break;
            }
            if (records.Length == 0)
            {
                if (!background) yield return CheckActiveMosqueCoroutine();
                yield break;
            }
            string status = records[0]?.status;
            if (status != "Pending" && status != "Approved" && status != "Rejected")
            {
                if (!background)
                    TriggerDynamicPopup("تعذر تحميل حالة الطلب. اضغط للمحاولة مجدداً.", RefreshRequestStatusAfterSubmission);
                yield break;
            }
            string json = response.Trim('[', ']');

            PollDebug($"status retrieved; background={background} status={PollDebugStatus(status)} baseline={PollDebugStatus(lastDisplayedStatus)} action={(background && status == lastDisplayedStatus ? "unchanged-skip" : "apply")}");
            if (background && status == lastDisplayedStatus) yield break;
            PollDebug($"ApplyRequestStatus: {PollDebugStatus(lastDisplayedStatus)} -> {PollDebugStatus(status)}; background={background}");
            ApplyRequestStatus(status, json);
            lastDisplayedStatus = status;
            TracePollDebugState("status applied", true);

            if (status == "Approved")
            {
                yield return CheckApprovedMosqueStatusCoroutine();
            }
        }
        else
        {
            if (background) yield break;
            Debug.LogError(request.error);
            TriggerDynamicPopup("تعذر تحميل حالة الطلب. اضغط للمحاولة مجدداً.", RefreshRequestStatusAfterSubmission);
        }
    }

    private void ApplyRequestStatus(string status, string json)
    {
        approvedNoteObject?.SetActive(false);
        rejectedNoteObject?.SetActive(false);

        FillTrackingData(json);

        // Apply UI updates based on exact status value
        if (status == "Pending")
        {
            UpdateStatusUI("قيد المراجعة", PendingBg, PendingTxt);
        }
        else if (status == "Approved")
        {
            PlayerPrefs.SetInt("is_approved", 1);
            UpdateStatusUI("تم القبول", approvedBg, approvedTxt);
            return;
        }
        else if (status == "Rejected")
        {
            Debug.Log("<color=red>DEBUG: تم اكتشاف حالة الرفض، جاري استدعاء التحديث...</color>");
            UpdateStatusUI("تم الرفض", rejectedBg, rejectedTxt);
            rejectedNoteObject?.SetActive(true);
            if (rejectionReasonText) rejectionReasonText.text = ExtractValue(json, "rejection_reason");
        }
        trackingStatusPanel?.SetActive(true);
    }

    private void UpdateStatusUI(string title, Color bgColor, Color txtColor)
    {
        Debug.Log("تم استدعاء الدالة بقيمة: " + title);
        // العزل: التغيير يطال فقط الكائن المربوط بـ statusTitleText ولا شيء غيره
        if (statusTitleText != null)
        {
            statusTitleText.text = title;
            statusTitleText.color = txtColor;
        }

        // العزل: التغيير يطال فقط الكائن المربوط بـ statusBackground
        if (statusBackground != null)
        {
            statusBackground.color = bgColor;
        }
    }

    private void FillTrackingData(string json)
    {
        // خزني القيم الخام هنا
        lastFetchedName = ExtractValue(json, "mosque_name");
        lastFetchedAddress = ExtractValue(json, "national_address");
        lastFetchedAssociation = ExtractValue(json, "association_id");

        string name = ExtractValue(json, "mosque_name");
        string address = ExtractValue(json, "national_address");
        string association = ExtractValue(json, "association_id");
        string rawDate = ExtractValue(json, "created_at");

        if (DateTime.TryParse(rawDate, out DateTime dt))
            rawDate = dt.ToString("yyyy/MM/dd");

        if (mosqueNameText) mosqueNameText.text = $"اسم المسجد: {name}";
        if (nationalAddressText) nationalAddressText.text = $"العنوان الوطني: {address}";
        if (associationIdText) associationIdText.text = $"رقم رخصة المسجد: {association}";
        if (dateText) dateText.text = $"تاريخ الإرسال: {rawDate}";

        Canvas.ForceUpdateCanvases();
    }

    [Serializable]
    private class RequestStatusRecord
    {
        public string status;
    }


    [Serializable]
    private class MosqueStatusRecord
    {
        public long mosque_id;
        public string status;
    }

    private IEnumerator CheckApprovedMosqueStatusCoroutine(bool fromWorkspace = false)
    {
        if (!HasRequestConfiguration ||
            string.IsNullOrEmpty(userId) ||
            string.IsNullOrEmpty(accessToken) ||
            string.IsNullOrEmpty(lastFetchedAssociation))
        {
            TriggerDynamicPopup(
                "تعذر التحقق من حالة المسجد. يرجى المحاولة مجدداً.",
                RefreshRequestStatusAfterSubmission
            );
            yield break;
        }

        bool tokenReady = false;
        yield return EnsureImamAccessToken(success => tokenReady = success);
        if (!tokenReady)
        {
            if (!fromWorkspace)
                TriggerDynamicPopup("تعذر التحقق من حالة المسجد. يرجى المحاولة مجدداً.", RefreshRequestStatusAfterSubmission);
            yield break;
        }

        string association = Uri.EscapeDataString(lastFetchedAssociation);

        string url =
            $"https://{requestSupabaseUrl}.supabase.co/rest/v1/mosque" +
            $"?imam_id=eq.{userId}" +
            $"&association_id=eq.{association}" +
$"&select=mosque_id,status";
        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            request.timeout = 30;
            request.SetRequestHeader("apikey", requestPublishableKey);
            request.SetRequestHeader("Authorization", $"Bearer {accessToken}");

            yield return request.SendWebRequest();

            Debug.Log(
                "[MOSQUE ID DEBUG] " +
                "HTTP = " + request.responseCode +
                " | Response = " + request.downloadHandler.text
            );

            // تجاهل نتيجة الفحص الدوري إذا غادر الإمام الـWorkspace
            // أو تغيّر الحساب أثناء انتظار رد Supabase.
            if (fromWorkspace &&
                (!CanPollWorkspaceMosque() ||
                 PlayerPrefs.GetString("user_id", "") != userId))
            {
                yield break;
            }


            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning("[Imam] Mosque status check failed: " + request.error);

                // أثناء الفحص التلقائي لا نظهر Popup متكررًا
                if (!fromWorkspace)
                {
                    TriggerDynamicPopup(
                        "تعذر التحقق من حالة المسجد. يرجى المحاولة مجدداً.",
                        RefreshRequestStatusAfterSubmission
                    );
                }

                yield break;
            }

            MosqueStatusRecord[] mosques = null;

            try
            {
                mosques = JsonHelper.FromJson<MosqueStatusRecord>(
                    request.downloadHandler.text
                );
            }
            catch (Exception e)
            {
                Debug.LogError("[Imam] Invalid mosque response: " + e.Message);
            }

            if (mosques == null)
            {
                Debug.LogWarning("[Imam] Invalid mosque status response.");

                if (!fromWorkspace)
                {
                    TriggerDynamicPopup(
                        "تعذر التحقق من حالة المسجد. يرجى المحاولة مجدداً.",
                        RefreshRequestStatusAfterSubmission
                    );
                }

                yield break;
            }


            int activeCount = System.Array.FindAll(mosques,
                record => record != null && record.status == "Active" && record.mosque_id > 0).Length;
            if (activeCount > 1)
            {
                if (!fromWorkspace)
                    TriggerDynamicPopup("يوجد أكثر من مسجد نشط مرتبط بهذا الحساب", RefreshRequestStatusAfterSubmission);
                yield break;
            }
            if (activeCount == 1)
            {
                if (PlayerPrefs.GetString("user_id", "") == userId && !fromWorkspace)
                    HandleApprovedStatus();
                yield break;
            }

            foreach (var mosque in mosques)
            {
                if (mosque != null && mosque.status == "Removed")
                {
                    trackingStatusPanel?.SetActive(false);
                    mainImamWorkspacePanel?.SetActive(false);
                    SetFooterVisible(false);

                    // فتح نموذج تقديم طلب جديد
                    editFormPanel?.SetActive(false);
                    OpenCreateMode();

                    // رسالة تظهر مرة واحدة بدون إعادة الفحص عند الضغط على حسنًا
                    TriggerDynamicPopup(
                        "تم إيقاف دعم مسجدك في تطبيق لحظة نور، ولم تعد صلاحيات إدارة المسجد متاحة. يمكنك تقديم طلب جديد.",
                        null
                    );

                    yield break;
                }
            }

            TriggerDynamicPopup(
                "لم نتمكن من التحقق من ارتباط المسجد بحسابك. يرجى المحاولة مجدداً.",
                RefreshRequestStatusAfterSubmission
            );
        }
    }
    private void HandleApprovedStatus()
    {
        string firstTimeKey = "Imam_First_Time_" + userId;
        int hasStartedJourney = PlayerPrefs.GetInt(firstTimeKey, 0);

        if (hasStartedJourney == 0)
        {
            trackingStatusPanel?.SetActive(true);
            approvedNoteObject?.SetActive(true);
            if (startJourneyButton != null)
            {
                startJourneyButton.onClick.RemoveListener(OnStartJourneyClick);
                startJourneyButton.onClick.AddListener(OnStartJourneyClick);
            }
        }
        else
        {
            EnterWorkspace();
        }
    }

    private void OnStartJourneyClick()
    {
        string firstTimeKey = "Imam_First_Time_" + userId;
        PlayerPrefs.SetInt(firstTimeKey, 1);
        PlayerPrefs.Save();
        EnterWorkspace();
    }
    private void EnterWorkspace()
    {
        trackingStatusPanel?.SetActive(false);
        mainImamWorkspacePanel?.SetActive(true);
        SetFooterVisible(true);
    }


    private string ExtractValue(string json, string key)
    {
        try
        {
            string pattern = $"\"{key}\":";
            int keyIndex = json.IndexOf(pattern);
            if (keyIndex == -1) return "غير متوفر";

            int valueStart = keyIndex + pattern.Length;
            if (json[valueStart] == 'n') return "لا يوجد";

            if (json[valueStart] == '"')
            {
                int contentStart = valueStart + 1;
                int contentEnd = json.IndexOf("\"", contentStart);
                return (contentEnd != -1) ? json.Substring(contentStart, contentEnd - contentStart) : "غير متوفر";
            }
            return "خطأ في التنسيق";
        }
        catch { return "خطأ تقني"; }
    }

    public void TriggerDynamicPopup(string message, System.Action onCloseCallback)
    {
        Debug.Log($"[Popup Check] Trying to set text to: {message}"); // هذا السطر
        popupMessageText.text = message;
        onPopupCloseCallback = onCloseCallback;
        popupContainer?.SetActive(true);
    }

    public void OnPopupActionButtonClicked()
    {
        PollDebug("popup OK clicked");
        popupContainer?.SetActive(false);
        onPopupCloseCallback?.Invoke();
        TracePollDebugState("popup OK callback returned", true);
    }
    public EditMosqueRequestManager editManager; // اسحبي السكربت هنا في الـ Inspector

    public void OpenEditMode()
    {
        PollDebug("edit opened");
        trackingStatusPanel.SetActive(false);
        editFormPanel.SetActive(true);

        MosqueRequestForm form = editFormPanel.GetComponentInChildren<MosqueRequestForm>();
        if (form != null)
        {
            form.SetEditMode(true);

            form.PopulateFields(lastFetchedName, lastFetchedAddress, lastFetchedAssociation);
        }
    }

    // وتذكري إضافة دالة مماثلة لزر "تقديم طلب جديد" لضبط الوضع على false:
    public void OpenCreateMode()
    {
        requestFormPanel.SetActive(true);
        MosqueRequestForm form = requestFormPanel.GetComponentInChildren<MosqueRequestForm>();
        if (form != null) form.SetEditMode(false);
    }
    public void ActivateRequestFormWithGuide()
    {
        // 1. إظهار البانيل
        requestFormPanel?.SetActive(true);

        // 2. "الحارس": إجبار الفورم على وضع الإنشاء فوراً قبل إظهار الرسالة
        MosqueRequestForm form = requestFormPanel.GetComponentInChildren<MosqueRequestForm>();
        if (form != null)
        {
            form.SetEditMode(false); // هنا نضمن أن الحالة دائماً Create
            Debug.Log("[Logic Check] تم فرض وضع الإنشاء (Create) من خلال بوابة الترحيب.");
        }

        // 3. إظهار الرسالة الترحيبية
        TriggerDynamicPopup("أهلاً بك! يرجى تعبئة بيانات المسجد للبدء في طلب التسجيل.", null);
    }
}
