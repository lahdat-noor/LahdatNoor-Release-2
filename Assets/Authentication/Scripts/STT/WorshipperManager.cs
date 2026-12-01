using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using RTLTMPro;
using System.Threading.Tasks;

/// <summary>
/// Preserves scene-entry display setup and explicit user exit. Application-level glasses
/// connection status is informational and must not navigate away or discard pending settings.
/// </summary>
/// 
[DefaultExecutionOrder(-31000)]

public class WorshipperManager : MonoBehaviour
{
    [Header("Display Component")]
    public ArabicDisplay arabicDisplay;

    [Header("UI Settings")]
    public GameObject glassesCanvas;
    public GameObject phoneCanvas;

    [Header("Listening Mode")]
    // مرجع Azure الخاص بالاستماع المستقل.
    // نستخدمه لإيقاف الاستماع عند الخروج فقط.
    [SerializeField] private ListeningAzureSTT listeningAzureSTT;

    // مرجع سكربت استقبال بث الإمام.
    // نستخدمه فقط للتحكم بتشغيله أو إيقافه حسب وضع الدخول.
    [Header("Prayer Receiver")]
    [SerializeField] private WorshipperRealtimeReceiver realtimeReceiver;


    private bool isExiting = false;
    private string exitMessage = "جاري العودة للقائمة الرئيسية...";


    private void Awake()
    {
        // إذا المستخدم دخل من زر "استماع"، نوقف مستقبل بث الصلاة.
        // الاستماع الجديد سيستخدم Azure بشكل مستقل.
        if (WorshipperEntryMode.IsListeningMode)
        {
            // إذا المرجع غير مربوط في Inspector، نحاول إيجاده في المشهد.
            if (realtimeReceiver == null)
            {
                realtimeReceiver =
                    FindFirstObjectByType<WorshipperRealtimeReceiver>(
                        FindObjectsInactive.Include);
            }

            if (realtimeReceiver != null)
            {
                // إيقاف استقبال بث الإمام في وضع الاستماع فقط.
                realtimeReceiver.enabled = false;

                Debug.Log("[Listening] Prayer receiver disabled.");
            }
            else
            {
                // تنبيه إذا لم نجد السكربت المطلوب.
                Debug.LogWarning("[Listening] Prayer receiver not found.");
            }
        }
    }

    void Start()
    {

        // نحدد حالة البث حسب الزر الذي دخل منه المستخدم.
        // انضمام = true، استماع = false.
        // حتى لا يعتبر النظام جلسة الاستماع جزءًا من بث الإمام.
        WorshipperRealtimeReceiver.isWorshipperInsideBroadcast =
            !WorshipperEntryMode.IsListeningMode;


        StartCoroutine(ActivateSecondDisplay());

        if (glassesCanvas != null) glassesCanvas.SetActive(true);
        if (phoneCanvas != null) phoneCanvas.SetActive(true);

        Debug.Log("System ready. Waiting for broadcast...");
    }

    /// <summary>
    /// Keeps the existing one-shot activation delay and requires an enumerated second display.
    /// Connection loss is reported by the phone card; it does not schedule an exit here.
    /// </summary>
    IEnumerator ActivateSecondDisplay()
    {
        yield return null;
        yield return null;
        yield return new WaitForSeconds(1.5f);

        // USB detection (including the Editor bypass) does not guarantee a second Unity display.
        if (HardwareChecker.IsGlassesConnected() && Display.displays.Length > 1)
        {
            Display.displays[1].Activate();
            Debug.Log("Display 2 Activated Safely.");
        }
    }

    /// <summary>
    /// Runs the existing explicit AR exit, including the 1.5-second loading transition.
    /// Device connection changes never invoke this path.
    /// </summary>

    public void StopAndReturn()
    {
        // وضع الاستماع: نمنع تكرار الخروج أثناء إيقاف Azure.
        if (WorshipperEntryMode.IsListeningMode)
        {
            if (isExiting) return;

            isExiting = true;

            // الاستماع له مسار خروج مستقل.
            // ننتظر إيقاف Azure قبل الرجوع للرئيسية.
            StopListeningThenReturn();
            return;
        }

        // وضع الصلاة: شرط الخروج الأصلي بدون تغيير.
        if (isExiting && IsInvoking("ExecuteExit")) return;
        isExiting = true;

        // الكود الأصلي لشاشة التحميل.
        if (GlobalUIManager.Instance != null)
            GlobalUIManager.Instance.ShowLoading(
                "جاري العودة للقائمة الرئيسية...");

        // الكود الأصلي لتحديث نص النظارة.
        if (arabicDisplay != null)
            arabicDisplay.UpdatePartialText(
                "جاري العودة للقائمة الرئيسية...");

        exitMessage = "جاري العودة للقائمة الرئيسية...";

        // نفس مدة خروج الصلاة الأصلية.
        Invoke("ExecuteExit", 1.5f);
    }

    // خروج خاص بوضع الاستماع فقط.
    // لا يستدعي أي كود لإيقاف بث الإمام.
    private async void StopListeningThenReturn()
    {
        // نظهر شاشة التحميل أثناء إيقاف Azure.
        if (GlobalUIManager.Instance != null)
        {
            GlobalUIManager.Instance.ShowLoading(
                "جاري العودة للقائمة الرئيسية...");
        }

        // نوقف استقبال الصوت وننتظر اكتمال التنظيف.
        if (listeningAzureSTT != null)
        {

            try
            {
                await listeningAzureSTT.StopListeningAndWaitAsync();
            }
            catch (System.Exception ex)
            {
                // إذا فشل إيقاف Azure، لا ننتقل للمشهد التالي.
                Debug.LogError(
                    "[Listening] Failed to stop Azure: " + ex.Message);

                isExiting = false;
                return;
            }
        }
        else
        {
            // لا ننتقل بدون التأكد من وجود مدير Azure.
            Debug.LogError("[Listening] ListeningAzureSTT is not assigned.");

            isExiting = false;
            return;
        }

        // مسح نص الجلسة القديمة من النظارة.
        if (arabicDisplay != null)
        {
            arabicDisplay.ClearTextData();
        }

        // الرجوع للرئيسية بعد اكتمال محاولة الإيقاف.
        ExecuteExit();
    }


    /// <summary>
    /// Returns Home after the existing exit delay; scene entry transfers ownership without
    /// destroying the persistent XR services needed by the next Setup or broadcast visit.
    /// </summary>
    private void ExecuteExit()
    {
        // Home entry transfers UI/audio ownership. Preserve the canonical rig's EventSystem
        // and interaction manager so subsequent Setup/AR visits can reuse their registrations.
        WorshipperRealtimeReceiver.isWorshipperInsideBroadcast = false;



        // نرجع الوضع الافتراضي إلى الصلاة عند الخروج.
        // حتى لا يؤثر اختيار "استماع" على الدخول القادم.
        WorshipperEntryMode.Reset();


        // الانتقال المباشر (شاشة التحميل تعمل أصلاً)
        SceneManager.LoadScene("WorshipperHomeScene");
    }

    public void ClearGlassesImmediate()
    {
        if (arabicDisplay != null)
            arabicDisplay.ClearTextData();
    }
}
