using Firebase.Messaging;
using UnityEngine;
using UnityEngine.Android;
using UnityEngine.Networking;
using System.Collections;
using System.Text;
using System.Threading.Tasks;

public class FCMManager : MonoBehaviour
{
    private static FCMManager instance;

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(this);
        }
    }

    async void Start()
    {
        FirebaseMessaging.TokenReceived += OnTokenReceived;

        // 1. طلب إذن الإشعارات الحقيقي من نظام أندرويد (يفتح نافذة النظام فعلياً)
        RequestAndroidNotificationPermission();

        // 2. طلب Firebase أيضاً (مفيد لـ iOS، ولا يضر بأندرويد)
        await RequestFirebasePermission();

        // 3. جلب التوكن وإرساله لـ Supabase
        GetAndSendToken();
    }

    private void RequestAndroidNotificationPermission()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!Permission.HasUserAuthorizedPermission("android.permission.POST_NOTIFICATIONS"))
        {
            Debug.Log("🔔 طلب صلاحية POST_NOTIFICATIONS من نظام أندرويد مباشرة...");
            Permission.RequestUserPermission("android.permission.POST_NOTIFICATIONS");
        }
        else
        {
            Debug.Log("✅ صلاحية الإشعارات ممنوحة مسبقاً.");
        }
#endif
    }

    private async Task RequestFirebasePermission()
    {
        try
        {
            await FirebaseMessaging.RequestPermissionAsync();
            Debug.Log("🔔 Firebase permission request completed.");
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("⚠️ Could not request Firebase notification permission: " + ex.Message);
        }
    }

    public async void GetAndSendToken()
    {
        try
        {
            Debug.Log("🔄 Requesting FCM Token from Firebase...");
            string token = await FirebaseMessaging.GetTokenAsync();
            if (!string.IsNullOrEmpty(token))
            {
                Debug.Log("✅ Fetched FCM Token: " + token);
                StartCoroutine(SaveTokenToSupabase(token));
            }
            else
            {
                Debug.LogWarning("⚠️ FCM Token is null or empty from Firebase.");
            }
        }
        catch (System.Exception ex)
        {
            Debug.LogError("❌ Error fetching FCM Token: " + ex.Message);
        }
    }

    void OnTokenReceived(object sender, TokenReceivedEventArgs token)
    {
        Debug.Log("✅ FCM Token Received Event: " + token.Token);
        StartCoroutine(SaveTokenToSupabase(token.Token));
    }

    IEnumerator SaveTokenToSupabase(string fcmToken)
    {
        string userId = PlayerPrefs.GetString("user_id", "");

        if (string.IsNullOrEmpty(userId))
        {
            Debug.LogWarning("⚠️ FCMManager: user_id is empty in PlayerPrefs. Waiting for user login...");
            yield break;
        }

        SupabaseConfig config = FindObjectOfType<SupabaseConfig>();
        if (config == null)
        {
            Debug.LogError("❌ SupabaseConfig not found in scene!");
            yield break;
        }
        // تأكد من صلاحية جلسة المستخدم وتجديد التوكن إذا انتهى
        bool sessionValid = false;

        yield return SupabaseSessionManager.EnsureValidAccessToken(
            config,
            success => sessionValid = success
        );

        if (!sessionValid)
        {
            Debug.LogWarning("⚠️ Cannot update FCM Token: Supabase session expired or refresh failed.");
            yield break;
        }
        string rawUrl = config.supabaseUrl ?? "";
        string cleanUrl = rawUrl.Replace("https://", "").Replace("http://", "").TrimEnd('/');

        string url;
        if (cleanUrl.Contains("supabase.co"))
        {
            url = $"https://{cleanUrl}/rest/v1/worshipper?user_id=eq.{userId}";
        }
        else
        {
            url = $"https://{cleanUrl}.supabase.co/rest/v1/worshipper?user_id=eq.{userId}";
        }

        string jsonBody = "{\"fcm_token\":\"" + fcmToken + "\"}";

        UnityWebRequest request = new UnityWebRequest(url, "PATCH");
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);
        request.uploadHandler = new UploadHandlerRaw(bodyRaw);
        request.downloadHandler = new DownloadHandlerBuffer();

        request.SetRequestHeader("Content-Type", "application/json");
        request.SetRequestHeader("apikey", config.publishableKey);

        string authToken = PlayerPrefs.GetString("access_token", "");
        if (!string.IsNullOrEmpty(authToken))
        {
            request.SetRequestHeader("Authorization", "Bearer " + authToken);
        }

        yield return request.SendWebRequest();

        if (request.result == UnityWebRequest.Result.Success)
        {
            Debug.Log("🎉 SUCCESS: FCM Token updated in Supabase for user_id: " + userId);
        }
        else
        {
            Debug.LogError("❌ Failed to update FCM Token in Supabase: " + request.error + " | " + request.downloadHandler.text);
        }
    }
}