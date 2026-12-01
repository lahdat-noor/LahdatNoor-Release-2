using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Threading.Tasks;
using Microsoft.CognitiveServices.Speech;
using UnityEngine;
using UnityEngine.Android;

/// <summary>
/// Independent Azure Speech-to-Text for Listening Mode.
///
/// يحول الكلام العادي إلى نص ويعرضه على نظارة XREAL.
/// يمسح النص بعد فترة من عدم وصول تحديثات الكلام.
/// مستقل عن بث الإمام وSupabase ومنطق الصلاة.
/// </summary>
public class ListeningAzureSTT : MonoBehaviour
{
    // =====================================================
    // 1. Azure Configuration
    // =====================================================

    [Header("Azure Configuration")]
    [SerializeField] private string subscriptionKey;
    [SerializeField] private string region;

    // =====================================================
    // 2. Glasses Display
    // =====================================================

    [Header("Glasses Display")]

    // نستخدم نفس نظام عرض النظارة الموجود في المشروع.
    // لكن بدون تشغيل منطق الصلاة.
    [SerializeField] private ArabicDisplay listeningDisplay;

    // =====================================================
    // 3. Caption Settings
    // =====================================================

    [Header("Caption Settings")]

    // بعد آخر تحديث للكلام، ننتظر 3.5 ثوانٍ
    // ثم نمسح النص الظاهر والنصوص السابقة.
    [SerializeField]
    private float clearAfterSilence = 3.5f;

    private float lastSpeechTime;
    private bool hasVisibleText = false;

    // =====================================================
    // 4. Speech Updates
    // =====================================================

    // كل تحديث يحتوي على النص ونوعه:
    // مؤقت أثناء الكلام أو نهائي بعد اعتماد Azure.
    private struct SpeechUpdate
    {
        public string text;
        public bool isFinal;
    }

    // أحداث Azure قد تعمل خارج Unity Main Thread.
    // لذلك ننقل النتائج إلى Update عبر Queue آمنة.
    private readonly ConcurrentQueue<SpeechUpdate> pendingText =
        new ConcurrentQueue<SpeechUpdate>();

    // =====================================================
    // 5. Azure Lifecycle
    // =====================================================

    private SpeechRecognizer recognizer;

    private Task startTask;
    private Task cleanupTask;

    private bool isListening;
    private bool isStarting;

    // يمكن لأحداث Azure قراءة هذه القيم من Thread آخر.
    private volatile bool isDisposed;
    private volatile bool stopRequested;

    // =====================================================
    // 6. Start Listening Mode
    // =====================================================

    private IEnumerator Start()
    {
        // إذا دخل المستخدم من زر "انضمام"،
        // لا نشغّل Azure الخاص بالاستماع.
        if (!WorshipperEntryMode.IsListeningMode)
            yield break;

        // التأكد من وجود إعدادات Azure.
        if (string.IsNullOrWhiteSpace(subscriptionKey) ||
            string.IsNullOrWhiteSpace(region))
        {
            Debug.LogError(
                "[Listening] Azure Key or Region is missing.");

            yield break;
        }

        // التحقق من اتصال الإنترنت.
        if (Application.internetReachability ==
            NetworkReachability.NotReachable)
        {
            Debug.LogWarning(
                "[Listening] No internet connection.");

            yield break;
        }

        // طلب إذن الميكروفون على Android.
        // لا يشترط وجود مايك خارجي.
#if UNITY_ANDROID && !UNITY_EDITOR

        if (!Permission.HasUserAuthorizedPermission(
            Permission.Microphone))
        {
            Permission.RequestUserPermission(
                Permission.Microphone);

            float deadline =
                Time.realtimeSinceStartup + 20f;

            // انتظار رد المستخدم على إذن الميكروفون.
            while (!Permission.HasUserAuthorizedPermission(
                       Permission.Microphone) &&
                   Time.realtimeSinceStartup < deadline &&
                   !stopRequested)
            {
                yield return null;
            }

            if (!Permission.HasUserAuthorizedPermission(
                Permission.Microphone))
            {
                Debug.LogWarning(
                    "[Listening] Microphone permission not granted.");

                yield break;
            }
        }

#endif

        // إذا بدأ الخروج أثناء الانتظار،
        // لا نبدأ جلسة Azure جديدة.
        if (stopRequested || isDisposed)
            yield break;

        // بدء الاتصال بخدمة Azure.
        startTask = StartListeningAsync();
    }

    // =====================================================
    // 7. Azure Speech Recognition
    // =====================================================

    private async Task StartListeningAsync()
    {
        if (isStarting || isListening ||
            stopRequested || isDisposed)
            return;

        isStarting = true;

        try
        {
            // إعداد Azure Speech.
            SpeechConfig config =
                SpeechConfig.FromSubscription(
                    subscriptionKey, region);

            // نفس اللغة المستخدمة في Azure عند الإمام.
            config.SpeechRecognitionLanguage = "ar-SA";

            // استخدام الميكروفون الافتراضي للجهاز.
            // يمكن أن يكون المدمج أو الخارجي
            // بحسب إعدادات الصوت في الجهاز.
            recognizer = new SpeechRecognizer(config);

            // =============================================
            // Recognizing - Partial Text
            // =============================================

            // يستقبل الكلام أثناء التحدث،
            // قبل اعتماد الجملة النهائية.
            recognizer.Recognizing += (sender, args) =>
            {
                // تجاهل أي نتائج بعد طلب الخروج.
                if (stopRequested || isDisposed)
                    return;

                if (args.Result.Reason ==
                    ResultReason.RecognizingSpeech &&
                    !string.IsNullOrWhiteSpace(args.Result.Text))
                {
                    pendingText.Enqueue(new SpeechUpdate
                    {
                        text = args.Result.Text,
                        isFinal = false
                    });
                }
            };

            // =============================================
            // Recognized - Final Text
            // =============================================

            // يستقبل الجملة بعد اعتماد Azure لها.
            recognizer.Recognized += (sender, args) =>
            {
                if (stopRequested || isDisposed)
                    return;

                if (args.Result.Reason ==
                    ResultReason.RecognizedSpeech &&
                    !string.IsNullOrWhiteSpace(args.Result.Text))
                {
                    pendingText.Enqueue(new SpeechUpdate
                    {
                        text = args.Result.Text,
                        isFinal = true
                    });
                }
            };

            // =============================================
            // Azure Errors
            // =============================================

            recognizer.Canceled += (sender, args) =>
            {
                if (stopRequested || isDisposed)
                    return;

                Debug.LogWarning(
                    "[Listening] Azure canceled: " +
                    args.Reason + " - " +
                    args.ErrorDetails);
            };

            // بدء التعرف المستمر على الكلام.
            await recognizer.StartContinuousRecognitionAsync();

            // لو طلب المستخدم الخروج أثناء بدء Azure،
            // لا نعتبر الجلسة نشطة.
            // CleanupAsync سيتولى إيقافها.
            if (!stopRequested && !isDisposed)
            {
                isListening = true;

                Debug.Log(
                    "[Listening] Azure started successfully.");
            }
        }
        catch (Exception ex)
        {
            Debug.LogError(
                "[Listening] Azure start failed: " +
                ex.Message);
        }
        finally
        {
            isStarting = false;
        }
    }

    // =====================================================
    // 8. Display Speech on Glasses
    // =====================================================

    // نتحقق أن النص يحتوي على حروف عربية فقط
    // مع السماح بالمسافات والأرقام وعلامات الترقيم.
    private bool IsArabicText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return false;

        bool hasArabic = false;

        foreach (char c in text)
        {
            // إذا وجدنا حرفًا إنجليزيًا، نرفض النص كاملًا.
            if ((c >= 'A' && c <= 'Z') ||
                (c >= 'a' && c <= 'z'))
            {
                return false;
            }

            // التحقق من وجود حرف عربي.
            if ((c >= '\u0600' && c <= '\u06FF') ||
                (c >= '\u0750' && c <= '\u077F') ||
                (c >= '\u08A0' && c <= '\u08FF'))
            {
                hasArabic = true;
            }
        }

        return hasArabic;
    }

    private void Update()
    {
        // منع عرض الكلام أثناء الصلاة أو بعد طلب الإيقاف.
        if (stopRequested || isDisposed ||
            !WorshipperEntryMode.IsListeningMode)
            return;

        // معالجة النصوص على Unity Main Thread.
        while (pendingText.TryDequeue(out SpeechUpdate update))
        {
            if (listeningDisplay == null)
                continue;


            // تجاهل أي نص يحتوي على حروف إنجليزية.
            // لا نرسله إلى شاشة النظارة.
            if (!IsArabicText(update.text))
                continue;

            // أي تحديث جديد يؤجل وقت مسح النص.
            lastSpeechTime = Time.unscaledTime;
            hasVisibleText = true;

            if (update.isFinal)
            {
                // النص النهائي:
                // ArabicDisplay يحتفظ بالكلام السابق مؤقتًا
                // ويعرض آخر صفحة حسب maxWords.
                listeningDisplay.OnFinalText(update.text);
            }
            else
            {
                // النص الجزئي:
                // يظهر ويتحدث أثناء الكلام.
                listeningDisplay.UpdatePartialText(update.text);
            }
        }

        // =============================================
        // Clear Text After Silence
        // =============================================

        // إذا لم يصل تحديث جديد خلال المدة المحددة،
        // نمسح الشاشة والكلام المحفوظ.
        if (hasVisibleText &&
            Time.unscaledTime - lastSpeechTime >=
            Mathf.Max(0.1f, clearAfterSilence))
        {
            if (listeningDisplay != null)
            {
                listeningDisplay.ClearTextData();
            }

            // عند وصول كلام جديد يبدأ عرض جديد.
            hasVisibleText = false;

            Debug.Log(
                "[Listening] Captions cleared after silence.");
        }
    }

    // =====================================================
    // 9. Stop Listening
    // =====================================================

    // يمكن استدعاؤها عندما نريد طلب الإيقاف
    // بدون انتظار من سكربت آخر.
    public async void StopListening()
    {
        try
        {
            await StopListeningAsync();
        }
        catch (Exception ex)
        {
            Debug.LogError(
                "[Listening] Stop error: " + ex.Message);
        }
    }

    // يستخدمها WorshipperManager عند الضغط على خروج.
    // تسمح له بانتظار محاولة إيقاف Azure وتنظيفه.
    public Task StopListeningAndWaitAsync()
    {
        return StopListeningAsync();
    }

    private Task StopListeningAsync()
    {
        // منع استقبال نتائج جديدة فور طلب الإيقاف.
        stopRequested = true;

        // نشغّل التنظيف مرة واحدة فقط.
        // أي طلب لاحق ينتظر نفس العملية.
        if (cleanupTask == null)
        {
            cleanupTask = CleanupAsync();
        }

        return cleanupTask;
    }

    // =====================================================
    // 10. Cleanup Azure Resources
    // =====================================================

    private async Task CleanupAsync()
    {
        try
        {
            // لو Azure ما زال يبدأ الاتصال،
            // ننتظر انتهاء عملية البدء أولًا.
            if (startTask != null)
            {
                await startTask;
            }

            SpeechRecognizer currentRecognizer = recognizer;

            if (currentRecognizer != null)
            {
                try
                {
                    // نطلب من Azure إيقاف التعرف المستمر.
                    await currentRecognizer
                        .StopContinuousRecognitionAsync();

                    Debug.Log(
                        "[Listening] Azure recognition stopped.");
                }
                catch (Exception ex)
                {
                    // مهم:
                    // لا نخفي فشل الإيقاف عن WorshipperManager.
                    // حتى لا يعتبر الخروج آمنًا بالخطأ.
                    Debug.LogError(
                        "[Listening] Azure stop failed: " +
                        ex.Message);

                    throw;
                }
                finally
                {
                    // نحاول تحرير موارد Azure حتى لو فشل الإيقاف.
                    // Dispose محاولة تحرير وليست إثباتًا
                    // أن جهاز الصوت أصبح متاحًا من جديد.
                    try
                    {
                        currentRecognizer.Dispose();
                    }
                    finally
                    {
                        if (ReferenceEquals(
                            recognizer, currentRecognizer))
                        {
                            recognizer = null;
                        }
                    }
                }
            }
        }
        finally
        {
            isListening = false;

            // حذف أي نتائج قديمة وصلت أثناء الإيقاف.
            while (pendingText.TryDequeue(out _))
            {
            }

            Debug.Log(
                "[Listening] Cleanup attempt completed.");
        }
    }

    // =====================================================
    // 11. Stop When Scene Closes
    // =====================================================

    private void OnDisable()
    {
        // إيقاف الاستماع إذا تم تعطيل المكوّن.
        stopRequested = true;
        StopListening();
    }

    private void OnDestroy()
    {
        // حماية إضافية إذا غادر المستخدم المشهد
        // بدون استخدام زر الخروج المعتاد.
        isDisposed = true;
        stopRequested = true;

        StopListening();
    }
}