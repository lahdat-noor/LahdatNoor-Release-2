  /*using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// FastConformer is used only as the Quran audio-to-text ear.
///
/// It reads the microphone already owned by ImamSTT, sends an overlapping
/// rolling audio window to the server, and displays only messages produced
/// by the server's original process_chunk_text + SequentialTracker logic.
///
/// It does not open a second microphone, select an ayah, or keep another
/// Quran tracker inside Unity.
/// </summary>
[DisallowMultipleComponent]
public class QuranFastConformerOldLogicBridge : MonoBehaviour
{
    [Header("FastConformer -> Original Quran Logic")]
    public string liveUrl =
        "https://lahdat-noor-team-lahdat-noor-quran-server.hf.space/quran-fastconformer-window";

    public string statusUrl =
        "https://lahdat-noor-team-lahdat-noor-quran-server.hf.space/quran-asr-status";
    public string resetUrl =
    "https://lahdat-noor-team-lahdat-noor-quran-server.hf.space/reset-session";

    [Header("Existing Components")]
    public PrayerStateManager stateManager;
    public ImamSTT imamSTT;

    [Header("Rolling Audio Context")]
    public bool enableFastConformerQuran = true;
    [Tooltip("Latest overlapping Quran audio context sent to FastConformer.")]
    [Range(2f, 4f)]
    public float windowSeconds = 2.5f;

    [Tooltip("Minimum recitation audio before the first request.")]
    [Range(0.75f, 2f)]
    public float minimumAudioSeconds = 1.25f;

    [Tooltip("Used once only when the server/reset became ready after recitation had already started.")]
    [Range(4f, 10f)]
    public float bootstrapWindowSeconds = 8f;

    [Tooltip("Delay after each completed request. Actual cadence also includes network/inference time.")]
    [Range(0.2f, 0.8f)]
    public float sendEverySeconds = 0.3f;

    [Tooltip("Audio before recitation detection, to avoid cutting the first word.")]
    [Range(0f, 2f)]
    public float recitationPreRollSeconds = 1f;

    [Header("Ordered Quran Display")]
    [SerializeField] private int maxWordsPerPage = 12;
    [SerializeField] private float secondsPerWord = 0.35f;
    [SerializeField] private float minimumPageSeconds = 1.5f;
    [SerializeField] private float maximumPageSeconds = 4f;

    [Tooltip("Suppresses identical pages caused by overlapping windows only. A real repeated ayah normally arrives after this short interval.")]
    [Range(0.5f, 1.5f)]
    public float overlapDuplicateSuppressionSeconds = 0.9f;

    [Header("Network")]
    [Range(15, 90)]
    public int requestTimeoutSeconds = 60;

    [Header("Debug")]
    public bool logResponses = true;

    private bool requestInFlight;
    private float nextSendTime;
    private long recitationStartCapturedFrame;
    private int recitationGeneration;
    private PrayerStateManager.PrayerState previousState;
    private bool serverReady;
    private bool sessionReady;
    private bool sessionResetInFlight;
    private bool bootstrapWindowPending = true;
    private float nextResetRetryTime;
    private int sessionResetGeneration;

    private readonly Queue<string> displayQueue =
        new Queue<string>();

    private bool displayRoutineRunning;

    // يتغير فقط عند بدء/إنهاء جلسة تلاوة، وليس عند كل رد جديد.
    private int displayRevision;
    private string lastQueuedPage = "";
    private float lastQueuedPageTime = -1000f;

    [Serializable]
    private class QuranMessage
    {
        public string mode;
        public int surah;
        public string surah_name;
        public int ayah;
        public string text;
        public string decision;
        public string safety;
        public float score;
        public string transcription;
    }

    [Serializable]
    private class TrackerInfo
    {
        public string phase;
        public int locked_surah;
        public int surah;
        public int ayah;
    }

    [Serializable]
    private class FastConformerResponse
    {
        public bool success;
        public string filename;
        public int size_bytes;
        public string transcription;
        public string new_text;
        public string bridge_reason;
        public string pending_text;
        public float audio_rms;
        public float audio_seconds;
        public float inference_seconds;
        public float total_seconds;
        public QuranMessage result;
        public QuranMessage[] messages;
        public TrackerInfo tracker;
        public string error;
    }

    private void Start()
    {
        if (stateManager == null)
        {
            stateManager =
                FindObjectOfType<PrayerStateManager>();
        }

        if (imamSTT == null)
        {
            imamSTT =
                FindObjectOfType<ImamSTT>();
        }

        previousState =
            stateManager != null
                ? stateManager.CurrentState
                : PrayerStateManager.PrayerState.OFFLINE;

        // Existing Unity scenes keep serialized Inspector values from V7.
        // Cap them to the V8 low-latency limits so replacing the script is
        // enough and an old 3s/15s setting cannot silently remain active.
        windowSeconds = Mathf.Min(windowSeconds, 2.5f);
        minimumAudioSeconds = Mathf.Min(minimumAudioSeconds, 1.25f);
        bootstrapWindowSeconds = Mathf.Min(bootstrapWindowSeconds, 8f);
        sendEverySeconds = Mathf.Min(sendEverySeconds, 0.3f);

        StartCoroutine(CheckServer());
    }

    private IEnumerator CheckServer()
    {
        while (!serverReady && isActiveAndEnabled)
        {
            using (
                UnityWebRequest request =
                    UnityWebRequest.Get(statusUrl)
            )
            {
                request.timeout = requestTimeoutSeconds;
                yield return request.SendWebRequest();

                if (
                    request.result ==
                    UnityWebRequest.Result.Success
                )
                {
                    serverReady = true;
                    Debug.Log(
                        "FC DIRECT V8 BRIDGE READY."
                    );

                    if (
                        stateManager != null &&
                        (
                            stateManager.CurrentState ==
                                PrayerStateManager.PrayerState.PRAYER_START ||
                            stateManager.CurrentState ==
                                PrayerStateManager.PrayerState.STANDING_RECITATION
                        ) &&
                        !sessionReady
                    )
                    {
                        BeginServerSessionReset();
                    }

                    yield break;
                }

                Debug.LogWarning(
                    "FC status not ready yet: " +
                    request.error
                );
            }

            yield return new WaitForSecondsRealtime(2f);
        }
    }

    private void Update()
    {
        if (
            !enableFastConformerQuran ||
            stateManager == null ||
            imamSTT == null
        )
        {
            return;
        }

        PrayerStateManager.PrayerState currentState =
            stateManager.CurrentState;

        if (currentState != previousState)
        {
            HandleStateChanged(
                previousState,
                currentState
            );

            previousState = currentState;
        }

        // إذا دخلت ركعة جديدة ولم يكتمل Reset بعد، نعيد المحاولة
        // بدون فتح أكثر من طلب Reset في الوقت نفسه.
        if (
            currentState ==
                PrayerStateManager.PrayerState.STANDING_RECITATION &&
            serverReady &&
            !sessionReady &&
            !sessionResetInFlight &&
            Time.unscaledTime >= nextResetRetryTime
        )
        {
            BeginServerSessionReset();
        }

        if (
            currentState !=
                PrayerStateManager.PrayerState.STANDING_RECITATION ||
            !serverReady ||
            !sessionReady ||
            !imamSTT.SharedMicrophoneReady ||
            requestInFlight ||
            Time.unscaledTime < nextSendTime
        )
        {
            return;
        }

        int sampleRate =
            Mathf.Max(
                1,
                imamSTT.SharedMicrophoneFrequency
            );

        long capturedSinceStart =
            imamSTT.SharedTotalCapturedFrames -
            recitationStartCapturedFrame;

        int minimumFrames =
            Mathf.RoundToInt(
                minimumAudioSeconds * sampleRate
            );

        if (capturedSinceStart < minimumFrames)
        {
            return;
        }

        float requestedWindowSeconds =
            bootstrapWindowPending
                ? Mathf.Max(
                    windowSeconds,
                    bootstrapWindowSeconds
                )
                : windowSeconds;

        int requestedFrames =
            Mathf.Min(
                Mathf.RoundToInt(
                    requestedWindowSeconds * sampleRate
                ),
                (int)Math.Min(
                    capturedSinceStart,
                    int.MaxValue
                )
            );

        float[] samples =
            imamSTT.ReadLatestSharedMicrophoneMono(
                requestedFrames
            );

        if (
            samples == null ||
            samples.Length < minimumFrames
        )
        {
            return;
        }

        byte[] wavBytes =
            EncodePcm16Wav(
                samples,
                sampleRate
            );

        int requestGeneration =
            recitationGeneration;

        bool usedBootstrapWindow =
            bootstrapWindowPending;

        // Recovery is one request only. Repeating a long window until a safe
        // match was the main source of the visible V7 delay.
        bootstrapWindowPending = false;

        StartCoroutine(
            SendLatestWindow(
                wavBytes,
                requestGeneration,
                usedBootstrapWindow
            )
        );
    }

    private void HandleStateChanged(
        PrayerStateManager.PrayerState oldState,
        PrayerStateManager.PrayerState newState
    )
    {
        // بداية الصلاة: نجهز جلسة الفاتحة قبل بدء التلاوة.
        if (
            newState ==
            PrayerStateManager.PrayerState.PRAYER_START
        )
        {
            recitationGeneration++;
            displayRevision++;
            displayQueue.Clear();
            lastQueuedPage = "";
            lastQueuedPageTime = -1000f;

            nextSendTime = Time.unscaledTime;
            sessionReady = false;
            bootstrapWindowPending = false;

            BeginServerSessionReset();

            Debug.Log(
                "FC DIRECT V8 BRIDGE ARMED."
            );

            return;
        }

        // كل دخول جديد لحالة التلاوة يمثل بداية قراءة ركعة.
        if (
            newState ==
            PrayerStateManager.PrayerState.STANDING_RECITATION
        )
        {
            recitationGeneration++;
            displayRevision++;
            displayQueue.Clear();
            lastQueuedPage = "";
            lastQueuedPageTime = -1000f;

            int sampleRate =
                Mathf.Max(
                    1,
                    imamSTT.SharedMicrophoneFrequency
                );

            long preRollFrames =
                Mathf.RoundToInt(
                    recitationPreRollSeconds *
                    sampleRate
                );

            recitationStartCapturedFrame =
                Math.Max(
                    0,
                    imamSTT.SharedTotalCapturedFrames -
                    preRollFrames
                );

            nextSendTime = Time.unscaledTime;

            // Normal warm second-rakah entry uses the fast 2.5s window.
            // A larger recovery window is enabled only if Reset was still
            // pending after recitation had already started.
            bootstrapWindowPending = !sessionReady;

            // الركعة الأولى غالبًا تم Reset لها في PRAYER_START.
            // الركعات التالية تُصفّر هنا قبل إرسال أي نافذة.
            if (!sessionReady)
            {
                BeginServerSessionReset();
            }

            Debug.Log(
                "FC DIRECT V8 BRIDGE ACTIVE."
            );

            return;
        }

        // الخروج من التلاوة: نلغي عرض ونتائج الركعة الحالية،
        // ونفرض Reset قبل التلاوة التالية.
        if (
            oldState ==
                PrayerStateManager.PrayerState.STANDING_RECITATION &&
            newState !=
                PrayerStateManager.PrayerState.STANDING_RECITATION
        )
        {
            recitationGeneration++;
            displayRevision++;
            displayQueue.Clear();
            lastQueuedPage = "";
            lastQueuedPageTime = -1000f;

            sessionReady = false;

            Debug.Log(
                "FC DIRECT V8 BRIDGE PAUSED."
            );
        }
    }
    private void BeginServerSessionReset()
    {
        if (
            sessionResetInFlight ||
            !serverReady
        )
        {
            return;
        }

        sessionReady = false;
        sessionResetInFlight = true;
        sessionResetGeneration++;

        StartCoroutine(
            ResetServerSessionForRakah(
                sessionResetGeneration
            )
        );
    }

    private IEnumerator ResetServerSessionForRakah(
        int resetGeneration
    )
    {
        while (!serverReady)
        {
            yield return null;
        }

        using (
            UnityWebRequest request =
                new UnityWebRequest(
                    resetUrl,
                    UnityWebRequest.kHttpVerbPOST
                )
        )
        {
            request.downloadHandler =
                new DownloadHandlerBuffer();

            request.timeout =
                requestTimeoutSeconds;

            yield return request.SendWebRequest();

            // نتيجة Reset قديمة لا تغيّر جلسة أحدث.
            if (
                resetGeneration !=
                    sessionResetGeneration
            )
            {
                yield break;
            }

            sessionResetInFlight = false;

            if (
                request.result ==
                    UnityWebRequest.Result.Success
            )
            {
                sessionReady = true;
                nextResetRetryTime = 0f;

                if (
                    stateManager != null &&
                    stateManager.CurrentState ==
                        PrayerStateManager.PrayerState.STANDING_RECITATION &&
                    imamSTT != null &&
                    imamSTT.SharedMicrophoneReady
                )
                {
                    int sampleRate = Mathf.Max(
                        1,
                        imamSTT.SharedMicrophoneFrequency
                    );

                    long capturedSinceStart =
                        imamSTT.SharedTotalCapturedFrames -
                        recitationStartCapturedFrame;

                    bootstrapWindowPending =
                        capturedSinceStart >
                        Mathf.RoundToInt(
                            minimumAudioSeconds * sampleRate
                        );
                }

                Debug.Log(
                    "FC SESSION RESET FOR NEW RAKAH."
                );
            }
            else
            {
                sessionReady = false;
                nextResetRetryTime =
                    Time.unscaledTime + 2f;

                Debug.LogError(
                    "FC reset error: " +
                    request.error +
                    "\n" +
                    request.downloadHandler.text
                );
            }
        }
    }
    private IEnumerator SendLatestWindow(
        byte[] wavBytes,
        int requestGeneration,
        bool usedBootstrapWindow
    )
    {
        requestInFlight = true;

        WWWForm form = new WWWForm();

        form.AddBinaryData(
            "audio",
            wavBytes,
            "quran_rolling_window.wav",
            "audio/wav"
        );

        using (
            UnityWebRequest request =
                UnityWebRequest.Post(
                    liveUrl,
                    form
                )
        )
        {
            request.timeout = requestTimeoutSeconds;

            yield return request.SendWebRequest();

            bool responseStillCurrent =
                requestGeneration ==
                    recitationGeneration &&
                stateManager != null &&
                stateManager.CurrentState ==
                    PrayerStateManager.PrayerState.STANDING_RECITATION;

            if (
                request.result ==
                UnityWebRequest.Result.Success
            )
            {
                string json =
                    request.downloadHandler.text;

                if (logResponses)
                {
                    Debug.Log(
                        "FC DIRECT V8 RESPONSE: " +
                        json
                    );
                }

                FastConformerResponse response =
                    JsonUtility.FromJson<FastConformerResponse>(
                        json
                    );

                if (
                    response != null &&
                    response.success
                )
                {
                    Debug.Log(
                        "FC FULL TEXT: " +
                        response.transcription
                    );

                    Debug.Log(
                        "FC NEW TEXT -> OLD MATCHER: " +
                        response.new_text
                    );

                    if (responseStillCurrent)
                    {
                        if (usedBootstrapWindow)
                        {
                            Debug.Log(
                                "FC one-shot recovery window completed."
                            );
                        }

                        QueueSafeMessages(
                            response.messages
                        );
                    }
                    else
                    {
                        Debug.Log(
                            "FC response ignored because recitation state changed."
                        );
                    }
                }
                else
                {
                    Debug.LogWarning(
                        "FC OLD-LOGIC invalid response: " +
                        (
                            response != null
                                ? response.error
                                : "Invalid JSON"
                        )
                    );
                }
            }
            else
            {
                Debug.LogError(
                    "FC OLD-LOGIC request error: " +
                    request.error
                );

                Debug.LogError(
                    request.downloadHandler.text
                );
            }
        }

        requestInFlight = false;
        nextSendTime =
            Time.unscaledTime +
            Mathf.Max(
                0.2f,
                sendEverySeconds
            );
    }

    private void QueueSafeMessages(
        QuranMessage[] messages
    )
    {
        List<string> pages =
            BuildOrderedPages(messages);

        if (pages.Count == 0)
        {
            return;
        }

        // مهم: لا نمسح الصفحات المنتظرة هنا.
        // التعويض القديم يعتمد على بقاء كل الصفحات وعرضها بالترتيب.
        foreach (string page in pages)
        {
            if (string.IsNullOrWhiteSpace(page))
            {
                continue;
            }

            string cleanPage = page.Trim();

            if (
                cleanPage == lastQueuedPage &&
                Time.unscaledTime - lastQueuedPageTime <
                    overlapDuplicateSuppressionSeconds
            )
            {
                Debug.Log(
                    "FC overlap duplicate suppressed: " +
                    cleanPage
                );
                continue;
            }

            displayQueue.Enqueue(
                cleanPage
            );

            lastQueuedPage = cleanPage;
            lastQueuedPageTime = Time.unscaledTime;
        }

        if (
            displayQueue.Count > 0 &&
            !displayRoutineRunning
        )
        {
            StartCoroutine(
                ProcessDisplayQueue()
            );
        }
    }
    private List<string> BuildOrderedPages(
    QuranMessage[] messages
)
    {
        List<string> pages =
            new List<string>();

        if (messages == null)
        {
            return pages;
        }

        int wordsPerPage =
            Mathf.Max(
                1,
                maxWordsPerPage
            );

        string currentPage = "";
        int currentWordCount = 0;

        foreach (
            QuranMessage message in messages
        )
        {
            if (
                message == null ||
                message.safety !=
                    "SAFE_TO_DISPLAY" ||
                string.IsNullOrWhiteSpace(
                    message.text
                )
            )
            {
                continue;
            }

            string[] words =
                message.text.Split(
                    new char[] { ' ' },
                    StringSplitOptions.RemoveEmptyEntries
                );

            int wordIndex = 0;

            while (wordIndex < words.Length)
            {
                int available =
                    wordsPerPage -
                    currentWordCount;

                if (available <= 0)
                {
                    pages.Add(currentPage);

                    currentPage = "";
                    currentWordCount = 0;
                    available = wordsPerPage;
                }

                int take =
                    Mathf.Min(
                        available,
                        words.Length -
                        wordIndex
                    );

                string part =
                    string.Join(
                        " ",
                        words,
                        wordIndex,
                        take
                    );

                currentPage =
                    string.IsNullOrWhiteSpace(
                        currentPage
                    )
                        ? part
                        : currentPage +
                            " " + part;

                currentWordCount += take;
                wordIndex += take;

                if (
                    currentWordCount >=
                        wordsPerPage
                )
                {
                    pages.Add(currentPage);

                    currentPage = "";
                    currentWordCount = 0;
                }
            }
        }

        if (
            !string.IsNullOrWhiteSpace(
                currentPage
            )
        )
        {
            pages.Add(currentPage);
        }

        return pages;
    }
    private IEnumerator ProcessDisplayQueue()
    {
        displayRoutineRunning = true;
        int routineRevision = displayRevision;

        while (displayQueue.Count > 0)
        {
            if (
                routineRevision != displayRevision ||
                stateManager == null ||
                stateManager.CurrentState !=
                    PrayerStateManager.PrayerState.STANDING_RECITATION
            )
            {
                displayQueue.Clear();
                break;
            }

            string page =
                displayQueue.Dequeue();

            if (string.IsNullOrWhiteSpace(page))
            {
                continue;
            }

            // لا نمنع الصفحة لأنها تساوي السابقة:
            // ACCEPT_REPEAT يجب أن يسمح بعرض الآية مرة ثانية.
            stateManager.DisplayPythonQuranText(
                page
            );

            float displaySeconds =
                GetPageDisplaySeconds(page);

            Debug.Log(
                "FC DIRECT PAGE (" +
                displaySeconds +
                "s): " +
                page
            );

            float elapsed = 0f;

            while (elapsed < displaySeconds)
            {
                // نقطع الانتظار فقط عند Reset/تغيير الركعة،
                // وليس عند وصول رد FastConformer أحدث.
                if (
                    routineRevision != displayRevision ||
                    stateManager == null ||
                    stateManager.CurrentState !=
                        PrayerStateManager.PrayerState.STANDING_RECITATION
                )
                {
                    displayQueue.Clear();
                    break;
                }

                elapsed +=
                    Time.unscaledDeltaTime;

                yield return null;
            }

            if (routineRevision != displayRevision)
            {
                break;
            }
        }

        displayRoutineRunning = false;

        // قد تصل صفحات الركعة الجديدة أثناء إغلاق Coroutine قديمة.
        if (
            displayQueue.Count > 0 &&
            stateManager != null &&
            stateManager.CurrentState ==
                PrayerStateManager.PrayerState.STANDING_RECITATION
        )
        {
            StartCoroutine(
                ProcessDisplayQueue()
            );
        }
    }

    private float GetPageDisplaySeconds(
            string page
        )
    {
        if (string.IsNullOrWhiteSpace(page))
        {
            return minimumPageSeconds;
        }

        string[] words =
            page.Split(
                new char[] { ' ', '\n' },
                StringSplitOptions.RemoveEmptyEntries
            );

        return Mathf.Clamp(
            words.Length * secondsPerWord,
            minimumPageSeconds,
            maximumPageSeconds
        );
    }

    private static byte[] EncodePcm16Wav(
        float[] monoSamples,
        int sampleRate
    )
    {
        const short channels = 1;
        const short bitsPerSample = 16;

        int dataLength =
            monoSamples.Length * 2;

        using (
            MemoryStream stream =
                new MemoryStream(
                    44 + dataLength
                )
        )
        using (
            BinaryWriter writer =
                new BinaryWriter(stream)
        )
        {
            writer.Write(
                System.Text.Encoding.ASCII
                    .GetBytes("RIFF")
            );
            writer.Write(36 + dataLength);
            writer.Write(
                System.Text.Encoding.ASCII
                    .GetBytes("WAVE")
            );
            writer.Write(
                System.Text.Encoding.ASCII
                    .GetBytes("fmt ")
            );
            writer.Write(16);
            writer.Write((short)1);
            writer.Write(channels);
            writer.Write(sampleRate);

            int byteRate =
                sampleRate *
                channels *
                bitsPerSample / 8;

            writer.Write(byteRate);

            short blockAlign =
                (short)(
                    channels *
                    bitsPerSample / 8
                );

            writer.Write(blockAlign);
            writer.Write(bitsPerSample);
            writer.Write(
                System.Text.Encoding.ASCII
                    .GetBytes("data")
            );
            writer.Write(dataLength);

            foreach (
                float sample in monoSamples
            )
            {
                float clamped =
                    Mathf.Clamp(
                        sample,
                        -1f,
                        1f
                    );

                short pcm =
                    (short)Mathf.RoundToInt(
                        clamped * 32767f
                    );

                writer.Write(pcm);
            }

            writer.Flush();
            return stream.ToArray();
        }
    }

    private void OnDisable()
    {
        recitationGeneration++;
        displayRevision++;
        sessionResetGeneration++;

        requestInFlight = false;
        sessionReady = false;
        sessionResetInFlight = false;

        displayQueue.Clear();
        lastQueuedPage = "";
        lastQueuedPageTime = -1000f;
    }
}*/
