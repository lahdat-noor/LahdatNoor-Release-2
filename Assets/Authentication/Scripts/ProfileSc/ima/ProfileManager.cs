using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ProfileManager : MonoBehaviour
{


    public AnimatedWelcomeText animatedWelcomeText;
    [Header("Panels")]
    public GameObject contentPanel;
    public GameObject profilePanel;
    public GameObject bottomNavPanel;
    private bool footerWasVisibleBeforeProfile;
    public GameObject connectionCircle;
   

    [Header("Supabase")]
    public SupabaseConfig config;

    [Header("Reset Password")]
    public string redirectTo = "https://69d5be15bd875e342bb7d618--luminous-longma-2abadc.netlify.app";

    [Header("Profile Inputs")]
    public TMP_InputField fullNameInput;
    public TMP_InputField emailInput;
    public TMP_InputField genderInput;
    public TMP_InputField yearOfBirthInput;
    public TMP_InputField mosqueNameInput;
    public TMP_InputField mosqueLocationInput;

    [Header("Buttons")]
    public GameObject editButton;
    public GameObject saveButton;
    public GameObject cancelButton;
    public GameObject backButton;

    [Header("Edit Icons")]
    public GameObject fullNameEditIcon;
    public GameObject yearOfBirthEditIcon;

    [Header("Message")]
    public TMP_Text profileMessageText;

    [Header("Microphone Status")]
    public TMP_Text micStatusText;
    public Image micStatusIcon;

    public Sprite micConnectedSprite;
    public Sprite micDisconnectedSprite;

    [Header("Home Microphone Status")]
    public TMP_Text homeMicStatusText;
    public Image homeMicStatusIcon;

    private bool lastMicConnected;
    private float micCheckTimer = 0f;
    private float micCheckInterval = 0.5f;

    [Header("Change Password Popup")]
    public GameObject changePasswordPopup;
    public TMP_Text changePasswordPopupText;
    public RTLTMPro.RTLTextMeshPro arabicPreviewText;
    public ArabicLiveInput arabicLiveInput;

    private string originalRawFullName;
    private string originalYearOfBirth;
    private bool isSendingPasswordReset = false;


    private void Awake()
    {
        if (yearOfBirthInput != null)
        {
            yearOfBirthInput.onValueChanged.AddListener(OnBirthYearChanged);
        }
    }

    private void OnDestroy()
    {
        if (yearOfBirthInput != null)
        {
            yearOfBirthInput.onValueChanged.RemoveListener(OnBirthYearChanged);
        }
    }
    private void OnEnable()
    {
        LoadProfileData();
        SetEditMode(false);
        HideChangePasswordPopup();
        SetupStaticTextSettings();

        if (arabicPreviewText != null)
        {
            arabicPreviewText.gameObject.SetActive(true);
            Debug.Log("ArabicPreview active = " + arabicPreviewText.gameObject.activeSelf);
        }

        if (backButton != null)
            backButton.SetActive(false);

        UpdateMicStatus();
    }
    private void Update()
    {
        micCheckTimer += Time.deltaTime;

        if (micCheckTimer >= micCheckInterval)
        {
            micCheckTimer = 0f;

            bool isExternalMicConnectedNow = IsExternalAudioConnected();

            if (isExternalMicConnectedNow != lastMicConnected)
            {
                UpdateMicStatus();
            }
        }
    }

    void SetupStaticTextSettings()
    {
        if (profileMessageText != null)
        {
            profileMessageText.isRightToLeftText = true;
            profileMessageText.alignment = TextAlignmentOptions.MidlineRight;
            profileMessageText.gameObject.SetActive(true);
        }

        if (changePasswordPopupText != null)
        {
            changePasswordPopupText.alignment = TextAlignmentOptions.MidlineRight;
        }
    }

    // =======================
    // فتح وإغلاق البروفايل
    // =======================
    public void PrepareProfileView()
    {
        Debug.Log("Preparing profile view");

        LoadProfileData();
        SetEditMode(false);
        HideChangePasswordPopup();
        SetupStaticTextSettings();

        if (arabicPreviewText != null)
        {
            arabicPreviewText.gameObject.SetActive(true);
        }

        if (arabicLiveInput != null)
        {
            arabicLiveInput.RefreshArabicPreview();
        }

        UpdateMicStatus();
    }

    public void OpenProfilePanel()
    {
        if (contentPanel != null)
            contentPanel.SetActive(false);

        if (profilePanel != null)
            profilePanel.SetActive(true);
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
        {
            footerWasVisibleBeforeProfile = bottomNavPanel.activeSelf;
            bottomNavPanel.SetActive(false);
        }


        if (connectionCircle != null)
            connectionCircle.SetActive(false);

        SetEditMode(false);
        HideChangePasswordPopup();
        SetupStaticTextSettings();

        if (backButton != null)
            backButton.SetActive(true);

        UpdateMicStatus();
        Debug.Log("[Profile] OpenProfilePanel CALLED");
    }


    public void CloseProfilePanel()
    {
        ResetEditState();
        HideChangePasswordPopup();

        if (profilePanel != null)
            profilePanel.SetActive(false);

        if (backButton != null)
            backButton.SetActive(false);


        if (bottomNavPanel != null)
            bottomNavPanel.SetActive(footerWasVisibleBeforeProfile);

        if (connectionCircle != null)
            connectionCircle.SetActive(true);

        if (contentPanel != null)
            contentPanel.SetActive(true);
    }




    // =======================
    // تحميل البيانات
    // =======================

    void LoadProfileData()
    {
        // [Our Fix] Diagnose repeated profile loading.
        Debug.Log("[Our Fix] LoadProfileData called at frame " + Time.frameCount);
        originalRawFullName = PlayerPrefs.GetString("full_name", "");
        string email = PlayerPrefs.GetString("email", "");
        string gender = PlayerPrefs.GetString("gender", "");
        string yearOfBirth = PlayerPrefs.GetString("year_of_birth", "");
        string role = PlayerPrefs.GetString("role", "");

        fullNameInput.text = originalRawFullName;

        if (animatedWelcomeText != null)
        {
            animatedWelcomeText.SetUserName(originalRawFullName);
        }

        if (arabicLiveInput != null)
        {
            arabicLiveInput.RefreshArabicPreview();
        }

        emailInput.text = email;

        if (gender == "Male")
            genderInput.text = ArabicSupport.Fix("ذكر", true, true);
        else if (gender == "Female")
            genderInput.text = ArabicSupport.Fix("أنثى", true, true);
        else
            genderInput.text = "";

        yearOfBirthInput.text = ToArabicDigits(yearOfBirth);

        if (role == "Imam")
        {
            if (mosqueNameInput != null)
                mosqueNameInput.text = ArabicSupport.Fix("لم يتم رفع طلب المسجد بعد", true, true);

            if (mosqueLocationInput != null)
                mosqueLocationInput.text = ArabicSupport.Fix("غير محدد حتى يتم رفع الطلب", true, true);

            // [Our Fix] Load the imam's approved mosque details from Supabase.
            StartCoroutine(LoadApprovedMosqueCoroutine());
        }
        else
        {
            if (mosqueNameInput != null)
                mosqueNameInput.text = "";

            if (mosqueLocationInput != null)
                mosqueLocationInput.text = "";
        }

        originalYearOfBirth = yearOfBirthInput.text;

        if (profileMessageText != null)
        {
            profileMessageText.gameObject.SetActive(true);
            profileMessageText.text = "";
            profileMessageText.color = Color.red;
        }
    }

    // =======================
    // وضع التعديل
    // =======================
    // [Our Fix] Load the current imam's Active mosque from Supabase.
    // This only updates profile display fields.
    // It does not change mosque requests or admin approval flow.
    private IEnumerator LoadApprovedMosqueCoroutine()
    {
        string userId = PlayerPrefs.GetString("user_id", "");

        if (string.IsNullOrEmpty(userId) || config == null)
        {
            Debug.LogWarning("[Our Fix] Missing session or Supabase config.");
            yield break;
        }

        string url =
            $"https://{config.supabaseUrl}.supabase.co/rest/v1/mosque" +
            $"?imam_id=eq.{userId}&status=eq.Active&select=name,location&limit=1";

        bool sessionReady = false;
        yield return SupabaseSessionManager.EnsureValidAccessToken(config, ok => sessionReady = ok);
        if (!sessionReady)
        {
            Debug.LogWarning("ProfileManager: Mosque load skipped because the session is unavailable.");
            yield break;
        }

        for (int attempt = 0; attempt < 2; attempt++)
        {
            if (PlayerPrefs.GetInt("is_logged_in", 0) != 1 ||
                PlayerPrefs.GetString("user_id", "") != userId)
                yield break;

            string accessToken = PlayerPrefs.GetString("access_token", "");
            using (UnityWebRequest request = UnityWebRequest.Get(url))
            {
                request.timeout = 30;
                request.SetRequestHeader("apikey", config.publishableKey);
                request.SetRequestHeader("Authorization", "Bearer " + accessToken);

                yield return request.SendWebRequest();

                if (PlayerPrefs.GetInt("is_logged_in", 0) != 1 ||
                    PlayerPrefs.GetString("user_id", "") != userId)
                    yield break;

                if (request.result != UnityWebRequest.Result.Success)
                {
                    string response = request.downloadHandler?.text ?? "";
                    if (attempt == 0 && request.responseCode == 401 && response.Contains("JWT expired"))
                    {
                        if (PlayerPrefs.GetString("access_token", "") != accessToken)
                            continue;

                        bool refreshed = false;
                        yield return SupabaseSessionManager.RefreshAccessToken(config, ok => refreshed = ok);
                        if (refreshed)
                            continue;
                    }

                    Debug.LogError(
                        "[Our Fix] Failed to load mosque: HTTP " +
                        request.responseCode + " - " + response
                    );
                    yield break;
                }

                // [Our Fix] Read the mosque data returned by Supabase.
                string json = request.downloadHandler.text;

                MosqueProfileRecord[] mosques;

                try
                {
                    mosques = JsonHelper.FromJson<MosqueProfileRecord>(json);
                }
                catch (System.Exception e)
                {
                    Debug.LogError("[Our Fix] Mosque JSON error: " + e.Message);
                    yield break;
                }

                if (mosques == null || mosques.Length == 0)
                {
                    Debug.Log("[Our Fix] No Active mosque found for this imam.");
                    yield break;
                }

                if (mosqueNameInput != null)
                    mosqueNameInput.text = ArabicSupport.Fix(
                        mosques[0].name ?? "", true, true
                    );

                if (mosqueLocationInput != null)
                    mosqueLocationInput.text = mosques[0].location ?? "";
                // [Our Fix] Diagnose the mosque values displayed in the profile.
                Debug.Log("[Our Fix] Profile fields: Name = " +
                    mosqueNameInput?.text + " | Location = " + mosqueLocationInput?.text);
                Debug.Log("[Our Fix] Active mosque loaded successfully.");
                yield break;
            }
        }
    }

    // [Our Fix] Data structure for mosque profile information.
    [System.Serializable]
    private class MosqueProfileRecord
    {
        public string name;
        public string location;
    }

    // [Our Fix] Parse a Supabase JSON array using Unity JsonUtility.
    private static class JsonHelper
    {
        [System.Serializable]
        private class Wrapper<T>
        {
            public T[] items;
        }

        public static T[] FromJson<T>(string json)
        {
            string wrappedJson = "{\"items\":" + json + "}";
            Wrapper<T> wrapper = JsonUtility.FromJson<Wrapper<T>>(wrappedJson);
            return wrapper?.items;
        }
    }

    void SetEditMode(bool isEditing)
    {
        fullNameInput.interactable = isEditing;
        yearOfBirthInput.interactable = isEditing;

        emailInput.interactable = false;
        genderInput.interactable = false;
      if (mosqueNameInput != null)
    mosqueNameInput.interactable = false;

if (mosqueLocationInput != null)
    mosqueLocationInput.interactable = false;
    
        if (editButton != null) editButton.SetActive(!isEditing);
        if (saveButton != null) saveButton.SetActive(isEditing);
        if (cancelButton != null) cancelButton.SetActive(isEditing);

        if (fullNameEditIcon != null) fullNameEditIcon.SetActive(isEditing);
        if (yearOfBirthEditIcon != null) yearOfBirthEditIcon.SetActive(isEditing);
    }

    void ResetEditState()
    {
        fullNameInput.text = originalRawFullName;
        if (arabicLiveInput != null)
            arabicLiveInput.RefreshArabicPreview();
      

        yearOfBirthInput.text = originalYearOfBirth;

        if (profileMessageText != null)
            profileMessageText.text = "";

        SetEditMode(false);
    }

    public void OnEditClicked()
    {
        if (profileMessageText != null)
            profileMessageText.text = "";

        fullNameInput.text = originalRawFullName;

        if (arabicLiveInput != null)
            arabicLiveInput.RefreshArabicPreview();


        SetEditMode(true);
    }

    public void OnCancelClicked()
    {
        ResetEditState();
    }

    // =======================
    // Popup تغيير كلمة المرور
    // =======================

    public void OnChangePasswordClicked()
    {
        ResetEditState();

        string email = PlayerPrefs.GetString("email", "");

        if (string.IsNullOrEmpty(email))
        {
            ShowMessage("تعذر العثور على البريد الإلكتروني للمستخدم.");
            return;
        }

        if (changePasswordPopup != null)
            changePasswordPopup.SetActive(true);

        if (changePasswordPopupText != null)
        {
    changePasswordPopupText.text = ArabicSupport.Fix(
    "سيتم إرسال رابط إلى بريدك الإلكتروني لإكمال تغيير كلمة المرور.",
    true, true
);
        }
    }

    public void OnConfirmChangePasswordClicked()
    {
        if (isSendingPasswordReset)
            return;

        if (profileMessageText != null)
            profileMessageText.text = "";

        StartCoroutine(SendPasswordResetEmailCoroutine());
    }

    public void OnCancelChangePasswordClicked()
    {
        HideChangePasswordPopup();
    }

    void HideChangePasswordPopup()
    {
        if (changePasswordPopup != null)
            changePasswordPopup.SetActive(false);
    }

    IEnumerator SendPasswordResetEmailCoroutine()
    {
        string email = PlayerPrefs.GetString("email", "");

        if (string.IsNullOrEmpty(email))
        {
            HideChangePasswordPopup();
            ShowMessage("تعذر العثور على البريد الإلكتروني للمستخدم.");
            isSendingPasswordReset = false;
            yield break;
        }

        if (config == null)
        {
            HideChangePasswordPopup();
            ShowMessage("إعدادات Supabase غير مربوطة.");
            isSendingPasswordReset = false;
            yield break;
        }

        GlobalUIManager.Instance?.ShowLoading("جاري إرسال الرابط...");

        string url = "https://" + config.supabaseUrl + ".supabase.co/auth/v1/recover";

        string body =
            "{"
            + "\"email\":\"" + EscapeJson(email) + "\","
            + "\"redirect_to\":\"" + EscapeJson(redirectTo) + "\""
            + "}";

        UnityWebRequest request = new UnityWebRequest(url, "POST");
        byte[] raw = Encoding.UTF8.GetBytes(body);

        request.uploadHandler = new UploadHandlerRaw(raw);
        request.downloadHandler = new DownloadHandlerBuffer();

        request.SetRequestHeader("Content-Type", "application/json");
        request.SetRequestHeader("apikey", config.publishableKey);

        yield return request.SendWebRequest();

        GlobalUIManager.Instance?.HideLoading();
        HideChangePasswordPopup();

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError("Reset password failed: " + request.error);
            Debug.LogError(request.downloadHandler.text);
            ShowMessage("فشل إرسال رابط تغيير كلمة المرور.");
            isSendingPasswordReset = false;
            yield break;
        }

        isSendingPasswordReset = false;
        ShowMessage("تم إرسال رابط تغيير كلمة المرور إلى بريدك الإلكتروني.");
    }
    


    // =======================
    // تسجيل الخروج
    // =======================

    private bool logoutInProgress;

    public void OnLogoutClicked()
    {
        if (logoutInProgress) return;
        logoutInProgress = true;
        StartCoroutine(LogoutAfterBroadcastStop());
    }

    /// <summary>Clears authentication only after remote broadcast cleanup is confirmed; failures remain retryable.</summary>
    private IEnumerator LogoutAfterBroadcastStop()
    {
        Debug.Log("LOGOUT BUTTON PRESSED");
        ResetEditState();
        HideChangePasswordPopup();
        GlobalUIManager.Instance?.ShowLoading("جاري تسجيل الخروج...");

        ImamBroadcastSessionManager broadcast = FindFirstObjectByType<ImamBroadcastSessionManager>();
        if (broadcast != null) yield return broadcast.StopBroadcastAndWait();
        // Keep the original owner credentials available for an unresolved cleanup retry.
        if (broadcast != null && !broadcast.IsBroadcastShutdownComplete)
        {
            logoutInProgress = false;
            yield break;
        }

        PrayerSettingsSync.EndSession();
        PlayerPrefs.DeleteKey("mosque_id");
        PlayerPrefs.SetInt("just_logged_out", 1);
        PlayerPrefs.SetInt("is_logged_in", 0);
        PlayerPrefs.DeleteKey("access_token");
        PlayerPrefs.DeleteKey("refresh_token");
        PlayerPrefs.DeleteKey("role");
        PlayerPrefs.DeleteKey("user_id");
        PlayerPrefs.DeleteKey("full_name");
        PlayerPrefs.DeleteKey("gender");
        PlayerPrefs.DeleteKey("year_of_birth");
        PlayerPrefs.DeleteKey("email");
        PlayerPrefs.Save();

        Debug.Log("Logout clicked");
        Debug.Log("after logout just_logged_out = " + PlayerPrefs.GetInt("just_logged_out", 0));
        Debug.Log("after logout is_logged_in = " + PlayerPrefs.GetInt("is_logged_in", 0));
        Debug.Log("after logout access_token = " + PlayerPrefs.GetString("access_token", ""));
        Debug.Log("after logout role = " + PlayerPrefs.GetString("role", ""));

        SceneManager.LoadScene("AuthScene");
    }

    // =======================
    // حفظ البيانات
    // =======================

    public void OnSaveClicked()
    {
        StartCoroutine(UpdateProfileCoroutine());
    }

    IEnumerator UpdateProfileCoroutine()
    {
        string fullName = fullNameInput.text.Trim();
        string yearText = ToEnglishDigits(yearOfBirthInput.text.Trim());
        if (string.IsNullOrWhiteSpace(fullName))
        {
            ShowMessage("الاسم لا يمكن أن يكون فارغًا.");
            yield break;
        }

        // منع الاسم الإنجليزي
        if (System.Text.RegularExpressions.Regex.IsMatch(fullName, @"[A-Za-z]"))
        {
            ShowMessage("الاسم يجب أن يكون بالعربية فقط.");
            yield break;
        }

        if (string.IsNullOrWhiteSpace(yearText))
        {
            ShowMessage("سنة الميلاد مطلوبة.");
            yield break;
        }

        if (!int.TryParse(yearText, out int yearOfBirth))
        {
            ShowMessage("يجب أن تكون سنة الميلاد رقمًا.");
            yield break;
        }

        if (yearText.Length != 4)
        {
            ShowMessage("يرجى إدخال سنة صحيحة من 4 أرقام.");
            yield break;
        }

        if (yearOfBirth > System.DateTime.Now.Year)
        {
            ShowMessage("لا يمكن أن تكون سنة الميلاد في المستقبل.");
            yield break;
        }

        // شرط العمر من 10 إلى 100
        int currentYear = System.DateTime.Now.Year;
        int age = currentYear - yearOfBirth;

        if (age < 10 || age > 100)
        {
            ShowMessage("العمر يجب أن يكون بين 10 و 100 سنة.");
            yield break;
        }

        string userId = PlayerPrefs.GetString("user_id", "");
        string accessToken = PlayerPrefs.GetString("access_token", "");


        if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(accessToken))
        {
            ShowMessage("تعذر التحقق من بيانات المستخدم.");
            yield break;
        }

        if (config == null)
        {
            ShowMessage("إعدادات Supabase غير مربوطة.");
            yield break;
        }

        string updateUrl = "https://" + config.supabaseUrl + ".supabase.co/rest/v1/profiles?user_id=eq." + userId;

        string body =
            "{"
            + "\"full_name\":\"" + EscapeJson(fullName) + "\","
            + "\"year_of_birth\":" + yearOfBirth
            + "}";

        bool updateSucceeded = false;
        bool hasRefreshedToken = false;

        while (!updateSucceeded)
        {
            // نقرأ أحدث Access Token قبل كل محاولة.
            accessToken =
                PlayerPrefs.GetString(
                    "access_token",
                    ""
                );

            using (UnityWebRequest request =
                   new UnityWebRequest(updateUrl, "PATCH"))
            {
                byte[] raw =
                    Encoding.UTF8.GetBytes(body);

                request.uploadHandler =
                    new UploadHandlerRaw(raw);

                request.downloadHandler =
                    new DownloadHandlerBuffer();

                request.SetRequestHeader(
                    "Content-Type",
                    "application/json"
                );

                request.SetRequestHeader(
                    "apikey",
                    config.publishableKey
                );

                request.SetRequestHeader(
                    "Authorization",
                    "Bearer " + accessToken
                );

                request.SetRequestHeader(
                    "Prefer",
                    "return=representation"
                );

                yield return request.SendWebRequest();

                bool isSessionExpired =
                    request.responseCode == 401 ||
                    (
                        request.downloadHandler != null &&
                        request.downloadHandler.text.Contains(
                            "JWT expired"
                        )
                    );

                // إذا انتهت الجلسة، نجددها مرة واحدة.
                if (isSessionExpired &&
                    !hasRefreshedToken)
                {
                    Debug.Log(
                        "ProfileManager: " +
                        "Access token expired. Refreshing session..."
                    );

                    bool refreshSucceeded = false;

                    yield return StartCoroutine(
                        SupabaseSessionManager.RefreshAccessToken(
                            config,
                            success =>
                            {
                                refreshSucceeded = success;
                            }
                        )
                    );

                    if (refreshSucceeded)
                    {
                        hasRefreshedToken = true;

                        Debug.Log(
                            "ProfileManager: " +
                            "Session refreshed. Retrying profile update."
                        );

                        continue;
                    }

                    // فشل تجديد الجلسة نفسها.
                    ShowMessage(
                        "انتهت الجلسة. يرجى تسجيل الدخول مرة أخرى."
                    );

                    PlayerPrefs.SetInt(
                        "is_logged_in",
                        0
                    );

                    PlayerPrefs.DeleteKey(
                        "access_token"
                    );

                    PlayerPrefs.DeleteKey(
                        "refresh_token"
                    );

                    PlayerPrefs.Save();

                    yield return new WaitForSeconds(2f);

                    SceneManager.LoadScene(
                        "AuthScene"
                    );

                    yield break;
                }

                // فشل الحفظ لسبب آخر أو فشل بعد التجديد.
                if (request.result !=
                    UnityWebRequest.Result.Success)
                {
                    Debug.LogError(
                        "Profile update failed.\n" +
                        "HTTP: " +
                        request.responseCode + "\n" +
                        "Error: " +
                        request.error + "\n" +
                        "Response: " +
                        request.downloadHandler.text
                    );

                    ShowMessage(
                        "فشل حفظ التعديلات."
                    );

                    yield break;
                }

                updateSucceeded = true;
            }
        }


        // وصلنا هنا = تم الحفظ بنجاح.

        PlayerPrefs.SetString(
            "full_name",
            fullName
        );

        PlayerPrefs.SetString(
            "year_of_birth",
            yearText
        );

        PlayerPrefs.Save();

        originalRawFullName = fullName;
        originalYearOfBirth = ToArabicDigits(yearText);

        fullNameInput.text =
            originalRawFullName;

        if (animatedWelcomeText != null)
        {
            animatedWelcomeText.SetUserName(
                originalRawFullName
            );
        }

        if (arabicLiveInput != null)
        {
            arabicLiveInput.RefreshArabicPreview();
        }

        ShowMessage(
            "تم حفظ التعديلات بنجاح."
        );

        SetEditMode(false);
    }
   
   void ShowMessage(string msg)
{
    Debug.Log("PROFILE MESSAGE: " + msg);

    if (profileMessageText != null)
    {
        profileMessageText.transform.SetAsLastSibling();
        profileMessageText.gameObject.SetActive(true);
        profileMessageText.color = Color.red;
        profileMessageText.alpha = 1f;
        profileMessageText.isRightToLeftText = false;
        profileMessageText.alignment = TextAlignmentOptions.Center;
            bool isSessionMessage = msg.Contains("لا يمكن حفظ التعديلات الآن");

            if (isSessionMessage)
            {
                profileMessageText.fontSize = 22;
                profileMessageText.enableWordWrapping = true;
                profileMessageText.overflowMode = TextOverflowModes.Truncate;
                profileMessageText.alignment = TextAlignmentOptions.Center;

                profileMessageText.rectTransform.sizeDelta =
                    new Vector2(profileMessageText.rectTransform.sizeDelta.x, 90);

                profileMessageText.text = ArabicSupport.Fix(
                    "لا يمكن حفظ التعديلات الآن.\nيرجى تسجيل الدخول مرة أخرى\nثم إعادة المحاولة.",
                    true, true
                );
            }
            else
            {
                profileMessageText.fontSize = 36; // حطي نفس حجم الخط الأصلي عندك
                profileMessageText.enableWordWrapping = true;
                profileMessageText.overflowMode = TextOverflowModes.Overflow;
                profileMessageText.alignment = TextAlignmentOptions.Center;

                profileMessageText.text = ArabicSupport.Fix(msg, true, true);
            }

            profileMessageText.ForceMeshUpdate();
        }
    else
    {
        Debug.LogError("profileMessageText is NOT assigned in Inspector.");
    }
}
    string EscapeJson(string text)
    {
        if (string.IsNullOrEmpty(text))
            return "";

        return text.Replace("\\", "\\\\").Replace("\"", "\\\"");
    }
    void UpdateMicStatus()
    {
        bool isExternalMicConnected = IsExternalAudioConnected();
        lastMicConnected = isExternalMicConnected;

        string status = isExternalMicConnected ? "متصل" : "غير متصل";
        Sprite statusSprite = isExternalMicConnected
            ? micConnectedSprite
            : micDisconnectedSprite;

        UpdateMicStatusTarget(micStatusText, micStatusIcon, status, statusSprite);
        UpdateMicStatusTarget(homeMicStatusText, homeMicStatusIcon, status, statusSprite);
    }

    private void UpdateMicStatusTarget(
        TMP_Text targetText,
        Image targetIcon,
        string status,
        Sprite statusSprite)
    {
        if (targetText != null)
        {
            targetText.text = ArabicSupport.Fix(status, true, true);
            targetText.isRightToLeftText = false;
            targetText.alignment = TextAlignmentOptions.Center;
        }

        if (targetIcon != null)
        {
            targetIcon.sprite = statusSprite;
            targetIcon.preserveAspect = true;
            targetIcon.enabled = statusSprite != null;
        }
    }
    bool IsExternalAudioConnected()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
    try
    {
        using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        using (AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
        using (AndroidJavaObject audioService = activity.Call<AndroidJavaObject>("getSystemService", "audio"))
        {
            const int getDevicesInputs = 1;
            AndroidJavaObject[] devices = audioService.Call<AndroidJavaObject[]>("getDevices", getDevicesInputs);

            if (devices == null || devices.Length == 0)
                return false;

            foreach (AndroidJavaObject device in devices)
            {
                int type = device.Call<int>("getType");

                // TYPE_WIRED_HEADSET = 3
                // TYPE_BLUETOOTH_SCO = 7
                // TYPE_USB_DEVICE = 11
                // TYPE_USB_HEADSET = 22
                // TYPE_BLE_HEADSET = 26

                if (type == 3 || type == 7 || type == 11 || type == 22 || type == 26)
                {
                    return true;
                }
            }
        }

        return false;
    }
    catch (System.Exception e)
    {
        Debug.LogError("Audio detection failed: " + e.Message);
        return false;
    }
#else
        if (Microphone.devices != null && Microphone.devices.Length > 0)
        {
            foreach (string deviceName in Microphone.devices)
            {
                if (deviceName.Contains("USB") || deviceName.Contains("USB2.0 Device"))
                {
                    return true;
                }
            }
        }

        return false;
#endif
    }
    private string ToArabicDigits(string text)
    {
        return text
            .Replace('0', '٠')
            .Replace('1', '١')
            .Replace('2', '٢')
            .Replace('3', '٣')
            .Replace('4', '٤')
            .Replace('5', '٥')
            .Replace('6', '٦')
            .Replace('7', '٧')
            .Replace('8', '٨')
            .Replace('9', '٩');
    }

    private string ToEnglishDigits(string text)
    {
        return text
            .Replace('٠', '0')
            .Replace('١', '1')
            .Replace('٢', '2')
            .Replace('٣', '3')
            .Replace('٤', '4')
            .Replace('٥', '5')
            .Replace('٦', '6')
            .Replace('٧', '7')
            .Replace('٨', '8')
            .Replace('٩', '9');
    }

    private void OnBirthYearChanged(string value)
    {
        string arabicValue = ToArabicDigits(value);

        if (arabicValue != value)
        {
            int cursor = yearOfBirthInput.caretPosition;
            yearOfBirthInput.SetTextWithoutNotify(arabicValue);
            yearOfBirthInput.caretPosition = cursor;
        }
    }
}
