using UnityEngine;
using UnityEngine.Networking;
using NativeWebSocket;
using System.Text;
using System.Threading.Tasks;

/// <summary>
/// Owns the existing Imam Phoenix channel for control packets and permitted Unity fallback
/// publication. Server-owned canonical publication is a separate authenticated backend path; a
/// connected channel is not permission to duplicate server sends.
/// </summary>
public class ImamRealtimeBroadcaster : MonoBehaviour
{
    // اتصال WebSocket
    private WebSocket websocket;
    private bool realtimeDisposed;

    // رابط Supabase Realtime WebSocket
    private string supabaseUrl =
        "wss://oiffeqmclxydfohpsgmj.supabase.co/realtime/v1/websocket";

    // نفس anon public API Key من Supabase
    private string apiKey =
        "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJpc3MiOiJzdXBhYmFzZSIsInJlZiI6Im9pZmZlcW1jbHh5ZGZvaHBzZ21qIiwicm9sZSI6ImFub24iLCJpYXQiOjE3NzMyOTQ4NzIsImV4cCI6MjA4ODg3MDg3Mn0.1fz6UL7CQmse1F2HcIAhXdKoimxMBvwBOuxH6uxjWrg";

    // معرف المسجد الحقيقي للإمام المسجل دخوله
    private string mosqueId = "";
    // Metadata only: expose the original selection without changing connection behavior.
    public string SelectedMosqueId => mosqueId;

    // قناة Realtime الخاصة بمسجد الإمام
    // مثال: mosque-12
    private string channelName = "";

    // رابط جدول المساجد في Supabase
    private string mosqueTableUrl =
        "https://oiffeqmclxydfohpsgmj.supabase.co/rest/v1/mosque";


    // شكل البيانات التي نحتاجها من جدول mosque
    [System.Serializable]
    private class ImamMosqueRecord
    {
        public string mosque_id;
    }


    /// <summary>
    /// Resolves the logged-in Imam association before selecting and joining the mosque channel.
    /// Discovery and socket lifecycle remain separate from exact server publication registration and
    /// source ownership.
    /// </summary>
    async void Start()
    {
        // =========================================================
        // 1. جلب معرف الإمام المسجل دخوله حاليًا
        // =========================================================

        string imamId = PlayerPrefs.GetString("user_id", "");

        // إذا لم يكن هناك إمام مسجل دخول، نوقف العملية
        // حتى لا ندخل إلى قناة مسجد خاطئة.
        if (string.IsNullOrEmpty(imamId))
        {
            Debug.LogError(
                "[ImamRealtime] Imam user_id not found."
            );

            return;
        }

        Debug.Log(
            "[ImamRealtime] Current Imam ID: " + imamId
        );


        // =========================================================
        // 2. البحث عن المسجد المرتبط بهذا الإمام في Supabase
        // =========================================================

        // نبحث في جدول mosque عن الصف الذي imam_id فيه
        // يساوي user_id الخاص بالإمام الحالي.
        string requestUrl =
            mosqueTableUrl
            + "?imam_id=eq."
            + imamId
            + "&select=mosque_id&limit=1";


        // إنشاء GET Request
        UnityWebRequest request =
            UnityWebRequest.Get(requestUrl);


        // إضافة مفتاح Supabase
        request.SetRequestHeader(
            "apikey",
            apiKey
        );


        // إضافة Authorization
        request.SetRequestHeader(
            "Authorization",
            "Bearer " + apiKey
        );


        // إرسال الطلب والانتظار حتى يصل الرد
        UnityWebRequestAsyncOperation operation =
            request.SendWebRequest();

        while (!operation.isDone)
        {
            if (realtimeDisposed)
            {
                request.Abort();
                request.Dispose();
                return;
            }
            await Task.Yield();
        }
        if (realtimeDisposed)
        {
            request.Dispose();
            return;
        }


        // =========================================================
        // 3. التأكد أن طلب المسجد نجح
        // =========================================================

        if (request.result != UnityWebRequest.Result.Success)
        {
            Debug.LogError(
                "[ImamRealtime] Failed to load Imam mosque: "
                + request.error
            );

            request.Dispose();
            return;
        }


        // أخذ JSON الراجع من Supabase
        string response =
            request.downloadHandler.text;


        // تحويل JSON Array إلى C# Array
        // باستخدام JsonHelper الموجود عندكم في المشروع.
        ImamMosqueRecord[] mosques =
            JsonHelper.FromJson<ImamMosqueRecord>(
                response
            );


        // لم نعد نحتاج الـRequest
        request.Dispose();


        // إذا لم نجد مسجدًا مرتبطًا بالإمام
        // نوقف الاتصال ولا نستخدم أي مسجد افتراضي.
        if (mosques == null || mosques.Length == 0)
        {
            Debug.LogError(
                "[ImamRealtime] No mosque found for current Imam."
            );

            return;
        }


        // =========================================================
        // 4. تحديد المسجد والقناة الصحيحة
        // =========================================================

        // مثال:
        // mosqueId = "12"
        mosqueId = mosques[0].mosque_id;


        // مثال:
        // channelName = "mosque-12"
        channelName =
            "mosque-" + mosqueId;


        // Logs للتأكد أثناء الاختبار
        Debug.Log(
            "[ImamRealtime] Mosque ID: " + mosqueId
        );

        Debug.Log(
            "[ImamRealtime] Channel: " + channelName
        );


        // =========================================================
        // 5. إنشاء اتصال Supabase Realtime
        // =========================================================

        // لا نصل إلى هنا إلا بعد معرفة مسجد الإمام.
        string fullUrl =
            supabaseUrl
            + "?apikey="
            + apiKey
            + "&vsn=1.0.0";


        // إنشاء WebSocket
        websocket =
            new WebSocket(fullUrl);


        // =========================================================
        // 6. عند نجاح فتح WebSocket
        // =========================================================

        websocket.OnOpen += async () =>
        {
            if (realtimeDisposed) return;
            Debug.Log(
                "Imam WebSocket Connected"
            );


            // رسالة الانضمام إلى قناة المسجد الصحيحة.
            // مثال:
            // realtime:mosque-12
            string joinMessage =
                "{"
                + "\"topic\":\"realtime:"
                + channelName
                + "\","
                + "\"event\":\"phx_join\","
                + "\"payload\":{"
                + "\"config\":{"
                + "\"broadcast\":{\"self\":true},"
                + "\"presence\":{\"key\":\"\"},"
                + "\"postgres_changes\":[]"
                + "}"
                + "},"
                + "\"ref\":\"1\""
                + "}";


            // الانضمام إلى القناة
            await websocket.SendText(
                joinMessage
            );
            if (realtimeDisposed) return;


            Debug.Log(
                "Imam joined channel: realtime:"
                + channelName
            );
        };


        // =========================================================
        // 7. استقبال الرسائل من Realtime
        // =========================================================

        websocket.OnMessage += (bytes) =>
        {
            if (realtimeDisposed) return;
            string message =
                Encoding.UTF8.GetString(bytes);

            Debug.Log(
                "Imam Received: " + message
            );
        };


        // =========================================================
        // 8. في حالة حدوث خطأ في WebSocket
        // =========================================================

        websocket.OnError += (e) =>
        {
            if (realtimeDisposed) return;
            Debug.LogError(
                "Imam WebSocket Error: " + e
            );
        };


        // =========================================================
        // 9. عند إغلاق WebSocket
        // =========================================================

        websocket.OnClose += (e) =>
        {
            if (realtimeDisposed) return;
            Debug.Log(
                "Imam WebSocket Closed"
            );
        };


        // =========================================================
        // 10. تشغيل اتصال WebSocket
        // =========================================================

        await websocket.Connect();
    }


    // =============================================================
    // زر تجريبي للإرسال
    // =============================================================

    public async void SendTestMessage()
    {
        // التأكد أن WebSocket متصل
        if (
            websocket == null ||
            websocket.State != WebSocketState.Open
        )
        {
            Debug.LogError(
                "WebSocket is not connected"
            );

            return;
        }


        string testMessage =
            "اختبار من الإمام";


        string broadcastMessage =
            "{"
            + "\"topic\":\"realtime:"
            + channelName
            + "\","
            + "\"event\":\"broadcast\","
            + "\"payload\":{"
            + "\"event\":\"prayer_text\","
            + "\"payload\":{"
            + "\"text\":\""
            + testMessage
            + "\","

            // نرسل المسجد الحقيقي بدل mosque1
            + "\"mosque_id\":\""
            + mosqueId
            + "\""

            + "}"
            + "},"
            + "\"ref\":\"2\""
            + "}";


        await websocket.SendText(
            broadcastMessage
        );


        Debug.Log(
            "Realtime test message sent: "
            + testMessage
        );
    }


    // =============================================================
    // إرسال نص الإمام الحقيقي من ImamSTT عبر WebSocket
    // =============================================================

    public async void SendPrayerText(string text)
    {
        // التأكد أن WebSocket متصل
        if (
            websocket == null ||
            websocket.State != WebSocketState.Open
        )
        {
            Debug.LogError(
                "WebSocket is not connected"
            );

            return;
        }


        // عدم إرسال نص فارغ
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }


        string broadcastMessage =
            "{"
            + "\"topic\":\"realtime:"
            + channelName
            + "\","
            + "\"event\":\"broadcast\","
            + "\"payload\":{"
            + "\"event\":\"prayer_text\","
            + "\"payload\":{"
            + "\"text\":\""
            + EscapeJson(text)
            + "\","

            // نرسل المسجد الحقيقي بدل mosque1
            + "\"mosque_id\":\""
            + mosqueId
            + "\""

            + "}"
            + "},"
            + "\"ref\":\"3\""
            + "}";


        await websocket.SendText(
            broadcastMessage
        );


        Debug.Log(
            "Realtime prayer text sent by WebSocket: "
            + text
        );
    }


    // =============================================================
    // إرسال Prayer Packet كامل
    // =============================================================

    /// <summary>
    /// Wraps a preconstructed packet in the existing Phoenix broadcast envelope after checking socket
    /// availability. The async-void interface exposes no delivery or Worshipper-render acknowledgement;
    /// caller-side try/catch cannot observe later asynchronous send failures.
    /// </summary>
    public async void BroadcastPrayerPacket(
        string packetJson
    )
    {
        // التأكد أن WebSocket متصل
        if (
            websocket == null ||
            websocket.State != WebSocketState.Open
        )
        {
            Debug.LogError(
                "WebSocket is not connected"
            );

            return;
        }


        // عدم إرسال Packet فارغ
        if (string.IsNullOrWhiteSpace(packetJson))
        {
            return;
        }


        string broadcastMessage =
            "{"
            + "\"topic\":\"realtime:"
            + channelName
            + "\","
            + "\"event\":\"broadcast\","
            + "\"payload\":{"
            + "\"event\":\"prayer_packet\","
            + "\"payload\":"
            + packetJson
            + "},"
            + "\"ref\":\"3\""
            + "}";


        await websocket.SendText(
            broadcastMessage
        );


        Debug.Log(
            "Prayer packet sent: "
            + packetJson
        );
    }


    // =============================================================
    // حماية النص عند وضعه داخل JSON
    // =============================================================

    private string EscapeJson(string text)
    {
        return text
            .Replace("\\", "\\\\")
            .Replace("\"", "\\\"");
    }


    // =============================================================
    // إغلاق WebSocket عند إغلاق التطبيق
    // =============================================================

    // Both Unity shutdown callbacks use one main-thread cleanup owner.
    private void OnDestroy()
    {
        ShutdownRealtime();
    }

    private void OnApplicationQuit()
    {
        ShutdownRealtime();
    }

    /// <summary>
    /// Terminates the current channel lifecycle and prevents later callbacks from reviving disposed
    /// transport. Shutdown does not by itself prove database deactivation or final audio recognition.
    /// </summary>
    private void ShutdownRealtime()
    {
        if (realtimeDisposed) return;
        realtimeDisposed = true;
        WebSocket socket = websocket;
        websocket = null;

        // Connect() owns disposal. Cancel once rather than racing its receive
        // loop/finally with a separate asynchronous Close() during Unity exit.
        try
        {
            socket?.CancelConnection();
        }
        catch (System.ObjectDisposedException) when (realtimeDisposed)
        {
            // Expected only during teardown if the connection already disposed.
        }
        catch (System.OperationCanceledException) when (realtimeDisposed)
        {
            // Expected only during teardown if cancellation already completed.
        }
        Debug.Log("[RealtimeLifecycle] Scene-owned subscription canceled: " + GetInstanceID());
    }
}
