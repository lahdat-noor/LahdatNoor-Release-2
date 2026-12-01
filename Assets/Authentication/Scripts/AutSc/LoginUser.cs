using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;

// Represents the user object returned from Supabase login response
[System.Serializable]
public class LoginUserData
{
    public string id;
    public string email;
}

// Represents the full login response returned from Supabase Auth
[System.Serializable]
public class LoginResponse
{
    public string access_token;
    public string token_type;
    public int expires_in;
    public string refresh_token;
    public LoginUserData user;
}

// Represents one record from the profiles table
[System.Serializable]
public class ProfileRecord
{
    public string user_id;
    public string full_name;
    public string email;
    public string gender;
    public long year_of_birth;
    public string role;
}

// [NEW] يمثل سجلًا واحدًا من جدول admin.
// نحتاجه لأن الأدمن لا يملك سجلًا في جدول profiles.
[System.Serializable]
public class AdminRecord
{
    public string user_id;
    public string name;
    public string email;
    public string role;
}

// هيكل بيانات حسابات الباك دور للتحكم بها من الـInspector
[System.Serializable]
public class BackdoorAccount
{
    public string email;
    public string fullName;
    public string role;
}

// Handles user login, profile fetching, session saving, and role-based navigation
public class LoginUser : MonoBehaviour
{
    [Header("Supabase")]
    public SupabaseConfig config;

    [Header("Login Inputs")]
    public TMP_InputField emailInput;
    public TMP_InputField passwordInput;
    public TMP_Text loginErrorText;

    [Header("Panels")]
    public GameObject loginPanel;
    public GameObject registerPanel;

    [Header("--- Backdoor Configuration ---")]
    public bool useBackdoor = false;
    public int selectedAccountIndex = 0;
    public List<BackdoorAccount> backdoorAccounts =
        new List<BackdoorAccount>();

    // Displays Arabic messages correctly in the login screen
    private void ShowArabicMessage(string message)
    {
        loginErrorText.text =
            ArabicSupport.Fix(message, true, true);
    }

    private void Awake()
    {
        if (loginPanel != null)
        {
            loginPanel.SetActive(false);
        }

        if (registerPanel != null)
        {
            registerPanel.SetActive(false);
        }

        PrayerSettingsSync.UseConfig(config);
        SupabaseAutoRefresh.Initialize(config);

        CheckSavedSession();
    }

    // Checks if the user already has a saved session
    private void CheckSavedSession()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
    const string buildKey = "last_login_build_guid";

    string currentBuild = Application.buildGUID;
    string previousBuild = PlayerPrefs.GetString(buildKey, "");

    if (!string.IsNullOrEmpty(currentBuild) &&
        currentBuild != previousBuild)
    {
        PlayerPrefs.SetString(buildKey, currentBuild);
        PrayerSettingsSync.EndSession();
        PlayerPrefs.DeleteKey("mosque_id");
        PlayerPrefs.SetInt("is_logged_in", 0);
        PlayerPrefs.Save();
    }
#endif
        int justLoggedOut =
            PlayerPrefs.GetInt("just_logged_out", 0);

        int isLoggedIn =
            PlayerPrefs.GetInt("is_logged_in", 0);

        string accessToken =
            PlayerPrefs.GetString("access_token", "");

        string role =
            PlayerPrefs.GetString("role", "").Trim();

        if (justLoggedOut == 1)
        {
            PlayerPrefs.SetInt("just_logged_out", 0);
            PlayerPrefs.Save();

            if (loginPanel != null)
            {
                loginPanel.SetActive(true);
            }

            return;
        }

        if (isLoggedIn == 1 &&
            !string.IsNullOrEmpty(accessToken) &&
            !string.IsNullOrEmpty(role))
        {
            GlobalUIManager.Instance?.ShowLoading(
                "جاري تحميل الصفحة..."
            );

            if (role == "Worshipper")
            {
                SceneManager.LoadScene(
                    "WorshipperHomeScene"
                );
            }
            else if (role == "Imam")
            {
                SceneManager.LoadScene("ImamScene");
            }
            else if (role == "Admin")
            {
                SceneManager.LoadScene("AdminScene");
            }

            return;
        }

        if (loginPanel != null)
        {
            loginPanel.SetActive(true);
        }
    }

    // Called when the user presses the Login button
    public void Login()
    {
        // فحص نظام الباك دور قبل الاتصال بالسيرفر.
        if (useBackdoor)
        {
            ExecuteBackdoorLogin();
            return;
        }

        StartCoroutine(LoginCoroutine());
    }

    // دالة تنفيذ الدخول الخلفي وحقن البيانات المحددة من الـInspector.
    private void ExecuteBackdoorLogin()
    {
        if (backdoorAccounts == null ||
            backdoorAccounts.Count == 0)
        {
            Debug.LogError(
                "قائمة حسابات الباك دور فارغة في الـInspector!"
            );

            ShowArabicMessage(
                "خطأ في تهيئة الحسابات التجريبية."
            );

            return;
        }

        if (selectedAccountIndex < 0 ||
            selectedAccountIndex >= backdoorAccounts.Count)
        {
            Debug.LogError(
                "مؤشر الحساب المختار خارج نطاق القائمة!"
            );

            ShowArabicMessage(
                "يرجى تحديد حساب تجريبي صحيح."
            );

            return;
        }

        BackdoorAccount account =
            backdoorAccounts[selectedAccountIndex];

        PrayerSettingsSync.EndSession();
        PlayerPrefs.SetInt("is_logged_in", 1);

        PlayerPrefs.SetString(
            "user_id",
            "mock_uuid_" + account.email
        );

        PlayerPrefs.SetString(
            "full_name",
            account.fullName ?? ""
        );

        PlayerPrefs.SetString(
            "role",
            account.role ?? ""
        );

        PlayerPrefs.SetString(
            "email",
            account.email ?? ""
        );

        PlayerPrefs.SetString(
            "mosque_id",
            "1"
        );
        PlayerPrefs.SetString("gender", "Male");
        PlayerPrefs.SetString("year_of_birth", "1985");

        PlayerPrefs.SetString(
            "access_token",
            "mock_backdoor_token_2026"
        );

        PlayerPrefs.Save();

        Debug.Log(
            $"[Backdoor Login] تم الدخول بنجاح كـ " +
            $"{account.role}: {account.fullName}"
        );

        if (account.role == "Worshipper")
        {
            SceneManager.LoadScene(
                "WorshipperHomeScene"
            );
        }
        else if (account.role == "Imam")
        {
            SceneManager.LoadScene("ImamScene");
        }
        else if (account.role == "Admin")
        {
            SceneManager.LoadScene("AdminScene");
        }
        else
        {
            ShowArabicMessage(
                "دور غير معروف في الباك دور: " +
                account.role
            );
        }
    }

    // Main login process
    private IEnumerator LoginCoroutine()
    {
        string email = emailInput.text.Trim();
        string password = passwordInput.text;

        loginErrorText.text = "";

        if (string.IsNullOrEmpty(email))
        {
            ShowArabicMessage(
                "البريد الإلكتروني مطلوب."
            );

            yield break;
        }

        if (string.IsNullOrEmpty(password))
        {
            ShowArabicMessage(
                "كلمة المرور مطلوبة."
            );

            yield break;
        }

        GlobalUIManager.Instance?.ShowLoading(
            "جاري تسجيل الدخول..."
        );

        string loginUrl =
            "https://" +
            config.supabaseUrl +
            ".supabase.co/auth/v1/token" +
            "?grant_type=password";

        string loginBody =
            "{\"email\":\"" +
            email +
            "\",\"password\":\"" +
            password +
            "\"}";

        UnityWebRequest loginRequest =
            new UnityWebRequest(loginUrl, "POST");

        byte[] loginRaw =
            System.Text.Encoding.UTF8.GetBytes(
                loginBody
            );

        loginRequest.uploadHandler =
            new UploadHandlerRaw(loginRaw);

        loginRequest.downloadHandler =
            new DownloadHandlerBuffer();

        loginRequest.SetRequestHeader(
            "Content-Type",
            "application/json"
        );

        loginRequest.SetRequestHeader(
            "apikey",
            config.publishableKey
        );

        yield return loginRequest.SendWebRequest();

        if (loginRequest.result !=
            UnityWebRequest.Result.Success)
        {
            GlobalUIManager.Instance?.HideLoading();

            string loginResponseText =
                loginRequest.downloadHandler.text
                    .ToLower();

            if (loginResponseText.Contains(
                    "email not confirmed"
                ) ||
                loginResponseText.Contains(
                    "email_not_confirmed"
                ) ||
                loginResponseText.Contains(
                    "not confirmed"
                ))
            {
                ShowArabicMessage(
                    "يرجى تأكيد بريدك الإلكتروني " +
                    "قبل تسجيل الدخول."
                );
            }
            else if (loginResponseText.Contains(
                         "invalid login credentials"
                     ))
            {
                ShowArabicMessage(
                    "البريد الإلكتروني أو كلمة المرور " +
                    "غير صحيحة."
                );
            }
            else
            {
                Debug.LogError(
        "Supabase login failed.\n" +
        "Result: " + loginRequest.result + "\n" +
        "HTTP: " + loginRequest.responseCode + "\n" +
        "Error: " + loginRequest.error + "\n" +
        "Response: " + loginRequest.downloadHandler.text + "\n" +
        "URL: " + loginUrl
    );

                ShowArabicMessage(
                    "تعذر تسجيل الدخول. " +
                    "يرجى المحاولة مرة أخرى."
                );

            }

            yield break;
        }

        LoginResponse loginResponse =
            JsonUtility.FromJson<LoginResponse>(
                loginRequest.downloadHandler.text
            );

        if (loginResponse == null ||
            loginResponse.user == null ||
            string.IsNullOrEmpty(
                loginResponse.user.id
            ))
        {
            GlobalUIManager.Instance?.HideLoading();

            ShowArabicMessage(
                "تعذر الحصول على معرف المستخدم المسجل."
            );

            yield break;
        }

        string userId = loginResponse.user.id;
        string accessToken =
            loginResponse.access_token ?? "";

        // [NEW] أولًا نحاول جلب الملف الشخصي من profiles.
        // هذا يحافظ على دخول الإمام والمصلي كما كان سابقًا.
        string profileUrl =
            "https://" +
            config.supabaseUrl +
            ".supabase.co/rest/v1/profiles" +
            "?user_id=eq." +
            userId +
            "&select=*";

        UnityWebRequest profileRequest =
            UnityWebRequest.Get(profileUrl);

        profileRequest.downloadHandler =
            new DownloadHandlerBuffer();

        profileRequest.SetRequestHeader(
            "Content-Type",
            "application/json"
        );

        profileRequest.SetRequestHeader(
            "apikey",
            config.publishableKey
        );

        if (!string.IsNullOrEmpty(accessToken))
        {
            profileRequest.SetRequestHeader(
                "Authorization",
                "Bearer " + accessToken
            );
        }

        yield return profileRequest.SendWebRequest();

        // [NEW] إذا وجدنا سجلًا في profiles،
        // نكمل نفس دخول الإمام أو المصلي الموجود سابقًا.
        if (profileRequest.result ==
            UnityWebRequest.Result.Success)
        {
            string profileJson =
                profileRequest.downloadHandler.text;

            if (!string.IsNullOrWhiteSpace(
                    profileJson
                ) &&
                profileJson != "[]")
            {
                ProfileRecord[] profiles =
                    JsonHelper.FromJson<ProfileRecord>(
                        profileJson
                    );

                if (profiles == null ||
                    profiles.Length == 0)
                {
                    GlobalUIManager.Instance
                        ?.HideLoading();

                    ShowArabicMessage(
                        "فشل في قراءة بيانات " +
                        "الملف الشخصي."
                    );

                    yield break;
                }

                ProfileRecord currentProfile =
                    profiles[0];

                string profileRole =
                    currentProfile.role;

                PrayerSettingsSync.EndSession();
                PlayerPrefs.SetInt(
                    "is_logged_in",
                    1
                );

                PlayerPrefs.SetString(
                    "user_id",
                    currentProfile.user_id
                );

                PlayerPrefs.SetString(
                    "full_name",
                    currentProfile.full_name ?? ""
                );

                PlayerPrefs.SetString(
                    "gender",
                    currentProfile.gender ?? ""
                );

                PlayerPrefs.SetString(
                    "role",
                    currentProfile.role ?? ""
                );

                PlayerPrefs.SetString(
                    "year_of_birth",
                    currentProfile.year_of_birth
                        .ToString()
                );

                PlayerPrefs.SetString(
                    "email",
                    currentProfile.email ?? ""
                );
                PlayerPrefs.DeleteKey("mosque_id");


                PlayerPrefs.SetString(
                    "access_token",
                    accessToken
                );

                PlayerPrefs.SetString(
                    "refresh_token",
                    loginResponse.refresh_token ?? ""

                );

                PlayerPrefs.Save();
                FCMManager fcm = FindObjectOfType<FCMManager>();
                if (fcm == null)
                {
                    GameObject fcmObj = new GameObject("FCMManager");
                    fcm = fcmObj.AddComponent<FCMManager>();
                }
                fcm.GetAndSendToken();
                if (profileRole == "Worshipper")
                {
                    SceneManager.LoadScene(
                        "WorshipperHomeScene"
                    );
                }
                else if (profileRole == "Imam")
                {
                    SceneManager.LoadScene(
                        "ImamScene"
                    );
                }
                else if (profileRole == "Admin")
                {
                    SceneManager.LoadScene(
                        "AdminScene"
                    );
                }
                else
                {
                    GlobalUIManager.Instance
                        ?.HideLoading();

                    ShowArabicMessage(
                        "دور غير معروف: " +
                        profileRole
                    );
                }

                yield break;
            }
        }
        else
        {
            // [NEW] لا نوقف تسجيل الدخول مباشرة إذا تعذر
            // جلب profiles، لأن المستخدم قد يكون أدمن.
            Debug.LogWarning(
                "Profile fetch did not return a record. " +
                "Trying the admin table next.\n" +
                profileRequest.downloadHandler.text
            );
        }

        // [NEW] إذا لم نجد المستخدم داخل profiles،
        // نبحث عن نفس user_id داخل جدول admin.
        string adminUrl =
            "https://" +
            config.supabaseUrl +
            ".supabase.co/rest/v1/admin" +
            "?user_id=eq." +
            userId +
            "&select=user_id,name,email,role";

        UnityWebRequest adminRequest =
            UnityWebRequest.Get(adminUrl);

        adminRequest.downloadHandler =
            new DownloadHandlerBuffer();

        adminRequest.SetRequestHeader(
            "Content-Type",
            "application/json"
        );

        adminRequest.SetRequestHeader(
            "apikey",
            config.publishableKey
        );

        if (!string.IsNullOrEmpty(accessToken))
        {
            adminRequest.SetRequestHeader(
                "Authorization",
                "Bearer " + accessToken
            );
        }

        yield return adminRequest.SendWebRequest();

        if (adminRequest.result !=
            UnityWebRequest.Result.Success)
        {
            GlobalUIManager.Instance?.HideLoading();

            Debug.LogError(
                "Admin fetch failed: " +
                adminRequest.error +
                "\nResponse: " +
                adminRequest.downloadHandler.text
            );

            ShowArabicMessage(
                "تم تسجيل الدخول، ولكن تعذر تحميل " +
                "بيانات حساب الأدمن."
            );

            yield break;
        }

        string adminJson =
            adminRequest.downloadHandler.text;

        if (string.IsNullOrWhiteSpace(adminJson) ||
            adminJson == "[]")
        {
            GlobalUIManager.Instance?.HideLoading();

            ShowArabicMessage(
                "لم يتم العثور على بيانات حساب " +
                "مرتبطة بهذا المستخدم."
            );

            yield break;
        }

        AdminRecord[] admins =
            JsonHelper.FromJson<AdminRecord>(
                adminJson
            );

        if (admins == null || admins.Length == 0)
        {
            GlobalUIManager.Instance?.HideLoading();

            ShowArabicMessage(
                "فشل في قراءة بيانات حساب الأدمن."
            );

            yield break;
        }

        AdminRecord currentAdmin = admins[0];

        // [NEW] نحفظ جلسة الأدمن باستخدام الـUID
        // والتوكن الحقيقيين القادمين من Supabase Auth.
        PrayerSettingsSync.EndSession();
        PlayerPrefs.SetInt("is_logged_in", 1);

        PlayerPrefs.SetString(
            "user_id",
            currentAdmin.user_id
        );

        PlayerPrefs.SetString(
            "full_name",
            currentAdmin.name ?? ""
        );

        PlayerPrefs.SetString(
            "email",
            currentAdmin.email ?? ""
        );

        PlayerPrefs.SetString(
            "role",
            string.IsNullOrWhiteSpace(
                currentAdmin.role
            )
                ? "Admin"
                : currentAdmin.role
        );

        // [NEW] الأدمن لا يملك بيانات جنس أو سنة ميلاد
        // في جدول admin، لذلك نخزن قيمًا فارغة.
        PlayerPrefs.SetString("gender", "");
        PlayerPrefs.SetString("year_of_birth", "");

        // نحفظ Access Token الخاص بجلسة الأدمن.
        PlayerPrefs.SetString(
            "access_token",
            accessToken
        );

        // نحفظ Refresh Token للأدمن فقط.
        // سنستخدمه لتجديد الجلسة بدون تسجيل الدخول مرة ثانية.
        PlayerPrefs.SetString(
            "admin_refresh_token",
            loginResponse.refresh_token ?? ""
        );

        PlayerPrefs.Save();
        Debug.Log(
    "Admin refresh token saved: " +
    !string.IsNullOrWhiteSpace(
        PlayerPrefs.GetString(
            "admin_refresh_token",
            ""
        )
    )
);

        Debug.Log(
            "[Admin Login] تم تسجيل دخول الأدمن " +
            "بجلسة Supabase حقيقية: " +
            currentAdmin.email
        );

        SceneManager.LoadScene("AdminScene");
    }
}