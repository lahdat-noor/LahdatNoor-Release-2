using System.Collections.Generic;
using UnityEngine;
using System.Text.RegularExpressions;
public class PrayerStateManager : MonoBehaviour
{
    /// <summary>
    /// Defines the discrete prayer states used to manage AR visual feedback
    /// and valid prayer transitions.
    /// </summary>
    public enum PrayerState
    {
        OFFLINE,
        ALIGNING_ROWS,
        PRAYER_START,
        STANDING_RECITATION,
        BOWING,
        STANDING_UP,
        PROSTRATING,
        SITTING
    }

    /// <summary>
    /// Controls which source is allowed to display Quran recitation.
    /// Only one Quran source must be active at a time to avoid conflicting
    /// SHOW_QURAN messages on the glasses.
    /// </summary>
    public enum QuranSourceMode
    {
        LegacyAzureAyahSync,
        VerifiedQuranEngine
    }

    [Header("Ayah Synchronization")]
    public AyahSyncManager ayahSyncManager;

    [Header("Quran Tracking Mode")]
    public bool usePythonQuranTracker = true;

   

    [Header("API Integration")]

    public QuranApiManager quranApi;

    [Header("Quran Recitation Source")]
    [Tooltip("Use LegacyAzureAyahSync during the current prototype. Switch to VerifiedQuranEngine only after the Python Quran Engine is connected.")]
    public QuranSourceMode quranSourceMode =
        QuranSourceMode.LegacyAzureAyahSync;

    [Header("Current Status")]
    public PrayerState currentState = PrayerState.OFFLINE;

   

    public PrayerState CurrentState => currentState;

    // Tracks the number of prostrations to determine the next prayer state.
    private int sujudCount = 0;

    public bool WaitingForNextRakahOrSalam =>
    waitingForNextRakahOrSalam;

    // Current prototype supports a two-rakah prayer flow.
    // Prayer profiles for 3/4-rakah prayers will be added later.
    private int rakahCount = 1;

    // بعد السجدة الثانية لا نعرف مباشرة:
    // هل الإمام سيقوم لركعة جديدة أو سيُنهي الصلاة بالسلام؟
    private bool waitingForNextRakahOrSalam = false;

    [Header("Silence Detection")]
    [Tooltip("Seconds of silence before clearing the glasses display outside recitation.")]
    public float silenceThreshold = 3.5f;

    private float currentSilenceTimer = 0f;
    private bool isScreenShowingText = false;

    // Prevents repeated preview messages from Azure partial recognition.
    private string lastPreviewSent = "";

    // Prevents the verified Quran Engine from displaying the same ayah twice.
    private string lastVerifiedVerseKey = "";

    // عدد التسليمات التي تم عرضها
    private int salamCount = 0;


    private Queue<string> pendingBroadcasts =
        new Queue<string>();

    private readonly object queueLock =
        new object();

    private void Update()
    {
        if (
            isScreenShowingText &&
            currentState != PrayerState.STANDING_RECITATION
        )
        {
            currentSilenceTimer += Time.deltaTime;

            if (currentSilenceTimer >= silenceThreshold)
            {
                ClearGlassesScreen();
            }
        }

        lock (queueLock)
        {
            while (pendingBroadcasts.Count > 0)
            {
                string jsonToSend =
                    pendingBroadcasts.Dequeue();

                ImamSTT broadcaster =
                    FindObjectOfType<ImamSTT>();

                if (broadcaster != null)
                {
                    broadcaster.SendToRealtimeBroadcast(
                        jsonToSend
                    );
                }
            }
        }
    }

    /// <summary>
    /// Processes raw Azure STT text.
    /// Azure is used for prayer transitions and, temporarily, legacy Quran sync.
    /// </summary>
    public void ProcessImamSpeech(string cleanText, bool isFinal)
    {
        Debug.Log(
            $"<color=cyan>[STT IN]</color> Text: '{cleanText}' | " +
            $"isFinal: {isFinal} | State: {currentState}"
        );

        if (string.IsNullOrEmpty(cleanText))
            return;

        currentSilenceTimer = 0f;
        isScreenShowingText = true;

        // 1) Early partial-speech handling for low-latency prayer transitions.

        // A. Prayer ending.
        if (!isFinal && cleanText.Contains("السلام عليكم"))
        {
            if (lastPreviewSent != "SALAM")
            {
                lastPreviewSent = "SALAM";
                currentState = PrayerState.OFFLINE;
                sujudCount = 0;
                rakahCount = 1;

                ResetVerifiedVerseCache();

                if (ayahSyncManager != null)
                    ayahSyncManager.ResetSync();

                SendJsonToConsole(
                    "SHOW_INFO",
                    "السَّلَامُ عَلَيْكُمْ وَرَحْمَةُ اللَّهِ"
                );
            }

            return;
        }

        // B. Pre-prayer row alignment instructions.
        if (
            !isFinal &&
            (
                cleanText.Contains("استووا") ||
                cleanText.Contains("استقيموا") ||
                cleanText.Contains("اعتدلوا")
            )
        )
        {
            if (lastPreviewSent != "ALIGN")
            {
                lastPreviewSent = "ALIGN";
                currentState = PrayerState.ALIGNING_ROWS;

                SendInfoUsingApiOrFallback(cleanText, cleanText);
            }

            return;
        }

        // C. Instant Takbeer detection.
        if (
            !isFinal &&
            (
                cleanText.Contains("الله أكبر") ||
                cleanText.Contains("الله اكبر") ||
                (cleanText.StartsWith("ال") && cleanText.Contains("أكبر"))
            )
        )
        {
            if (lastPreviewSent != "ALLAHU_AKBAR")
            {
                lastPreviewSent = "ALLAHU_AKBAR";

                // Determine the meaning of Takbeer from the current prayer state.
                if (
                    currentState == PrayerState.OFFLINE ||
                    currentState == PrayerState.ALIGNING_ROWS
                )
                {
                    // Initial Takbeer: start a new prayer session.
                    currentState = PrayerState.PRAYER_START;
                    sujudCount = 0;
                    rakahCount = 1;

                    ResetVerifiedVerseCache();

                    if (ayahSyncManager != null)
                        ayahSyncManager.ResetSync();
                }
                else if (
                    currentState == PrayerState.STANDING_RECITATION ||
                    currentState == PrayerState.PRAYER_START
                )
                {
                    currentState = PrayerState.BOWING;
                }
                else if (currentState == PrayerState.BOWING)
                {
                    // Ignore duplicate Takbeer recognition while already bowing.
                    return;
                }
                else if (currentState == PrayerState.STANDING_UP)
                {
                    currentState = PrayerState.PROSTRATING;
                    sujudCount = 1;
                }
                else if (currentState == PrayerState.PROSTRATING)
                {
                    if (sujudCount == 1)
                    {
                        currentState = PrayerState.SITTING;
                    }
                    else
                    {
                        if (rakahCount == 1)
                        {
                            // Rising to the second rakah.
                            currentState = PrayerState.PRAYER_START;
                            rakahCount = 2;
                            sujudCount = 0;

                            // Allow the same ayah to be displayed again
                            // if the Imam repeats it in the new rakah.
                            ResetVerifiedVerseCache();

                            if (ayahSyncManager != null)
                                ayahSyncManager.ResetSync();
                        }
                        else
                        {
                            // Current prototype ends after two rakahs.
                            currentState = PrayerState.SITTING;
                            sujudCount = 3;

                            Debug.Log(
                                "<color=magenta>Final Tashahhud: " +
                                "Waiting for Salam to conclude the prayer</color>"
                            );
                        }
                    }
                }
                else if (currentState == PrayerState.SITTING)
                {
                    if (sujudCount >= 3)
                        return;

                    currentState = PrayerState.PROSTRATING;
                    sujudCount = 2;
                }

                SendInfoUsingApiOrFallback(
                    "الله أكبر",
                    "اللَّهُ أَكْبَرُ"
                );
            }

            return;
        }

        // D. Rising from Ruku'.
        if (!isFinal && cleanText.Contains("سمع الله"))
        {
            if (lastPreviewSent != "SAMI_ALLAH")
            {
                lastPreviewSent = "SAMI_ALLAH";
                currentState = PrayerState.STANDING_UP;

                SendJsonToConsole(
                    "SHOW_INFO",
                    "سَمِعَ اللَّهُ لِمَنْ حَمِدَهُ"
                );
            }

            return;
        }

        // E. Legacy Azure Quran synchronization.
        // This path is disabled automatically when VerifiedQuranEngine is selected.
        if (
            quranSourceMode == QuranSourceMode.LegacyAzureAyahSync &&
            !isFinal &&
            IsRecitationState() &&
            ayahSyncManager != null
        )
        {
            string displayText =
                ayahSyncManager.TryGetDisplayText(cleanText, isFinal);

            if (
                !string.IsNullOrEmpty(displayText) &&
                displayText != lastPreviewSent
            )
            {
                lastPreviewSent = displayText;

                if (currentState == PrayerState.PRAYER_START)
                    currentState = PrayerState.STANDING_RECITATION;

                SendJsonToConsole("SHOW_QURAN", displayText);
                return;
            }
        }

        // F. Live non-prayer speech outside a prayer session.
        if (!isFinal && currentState == PrayerState.OFFLINE)
        {
            if (
                !cleanText.Contains("أكبر") &&
                !cleanText.Contains("استووا") &&
                !cleanText.Contains("السلام")
            )
            {
                if (cleanText != lastPreviewSent)
                {
                    lastPreviewSent = cleanText;
                    SendJsonToConsole("SHOW_INFO", cleanText);
                }

                return;
            }
        }

        // 2) Final recognition handling after Azure detects a pause.
        if (isFinal)
        {
            // Release the preview lock after prayer transition phrases.
            if (
                cleanText.Contains("أكبر") ||
                cleanText.Contains("السلام") ||
                cleanText.Contains("استووا") ||
                cleanText.Contains("آمين") ||
                cleanText.ToLower().Contains("i mean") ||
                cleanText.Contains("امين") ||
                cleanText.Contains("سمع الله")
            )
            {
                lastPreviewSent = "";
            }

            // Final legacy Azure Quran synchronization.
            if (
                quranSourceMode == QuranSourceMode.LegacyAzureAyahSync &&
                currentState == PrayerState.STANDING_RECITATION &&
                ayahSyncManager != null
            )
            {
                string displayText =
                    ayahSyncManager.TryGetDisplayText(cleanText, isFinal);

                if (
                    !string.IsNullOrEmpty(displayText) &&
                    displayText != lastPreviewSent
                )
                {
                    SendJsonToConsole("SHOW_QURAN", displayText);
                    lastPreviewSent = displayText;
                }
            }

            // Final non-prayer speech outside an active prayer.
            if (currentState == PrayerState.OFFLINE)
            {
                if (
                    !cleanText.Contains("أكبر") &&
                    !cleanText.Contains("استووا") &&
                    !cleanText.Contains("السلام")
                )
                {
                    if (cleanText != lastPreviewSent)
                    {
                        SendJsonToConsole("SHOW_INFO", cleanText);
                        lastPreviewSent = cleanText;
                    }
                }
            }
        }
    }

    private string NormalizePrayerCommand(
    string text
)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return "";
        }

        string normalized =
            text.Trim()
                .Replace("أ", "ا")
                .Replace("إ", "ا")
                .Replace("آ", "ا")
                .Replace("ٱ", "ا")
                .Replace("ة", "ه"); 
        

        // حذف التشكيل
        normalized = Regex.Replace(
            normalized,
            @"[\u064B-\u065F\u0670]",
            ""
        );

        // حذف علامات الترقيم
        normalized = Regex.Replace(
            normalized,
            @"[^\u0600-\u06FF\s]",
            " "
        );

        // ترتيب المسافات
        normalized = Regex.Replace(
            normalized,
            @"\s+",
            " "
        ).Trim();

        return normalized;
    }


    private bool IsStandaloneTakbir(
        string text
    )
    {
        return NormalizePrayerCommand(text) ==
            "الله اكبر";
    }

    // يمنع تكرار الـPartial لنفس التسليمة
    private bool salamHandledForCurrentUtterance = false;

    /// <summary>
    /// Receives a verified verse from the Quran Engine.
    /// The canonical text must come from the verified Quran database,
    /// never from raw ASR output.
    /// </summary>
    public void ProcessVerifiedVerse(
        int surah,
        int ayah,
        string canonicalText,
        float verseMatchScore
    )
    {
        if (
            quranSourceMode != QuranSourceMode.VerifiedQuranEngine
        )
        {
            Debug.Log(
                "Verified verse ignored: Quran source mode is not " +
                "VerifiedQuranEngine."
            );
            return;
        }

        if (string.IsNullOrWhiteSpace(canonicalText))
            return;

        // Quran must only be displayed while the Imam is standing and reciting.
        if (!IsRecitationState())
        {
            Debug.Log(
                $"Verified verse ignored: state is {currentState}"
            );
            return;
        }

        string verseKey = $"{surah}:{ayah}";

        // Prevent duplicate delivery of the same verified verse.
        if (lastVerifiedVerseKey == verseKey)
            return;

        lastVerifiedVerseKey = verseKey;
        lastPreviewSent = canonicalText;

        currentSilenceTimer = 0f;
        isScreenShowingText = true;

        // The first verified verse after the initial Takbeer starts recitation.
        if (currentState == PrayerState.PRAYER_START)
            currentState = PrayerState.STANDING_RECITATION;

        SendJsonToConsole("SHOW_QURAN", canonicalText);

        Debug.Log(
            $"<color=green>[VERIFIED VERSE]</color> " +
            $"Surah {surah}, Ayah {ayah}, " +
            $"Verse Match Score: {verseMatchScore}"
        );
    }

    /// <summary>
    /// Returns true only while Quran recitation is valid for display.
    /// </summary>
    private bool IsRecitationState()
    {
        return currentState == PrayerState.PRAYER_START ||
               currentState == PrayerState.STANDING_RECITATION;
    }

    private void StartNextRakah()
    {
        // ما فيه ركعة خامسة
        if (rakahCount >= 4)
        {
            currentState =
                PrayerState.SITTING;

            waitingForNextRakahOrSalam =
                true;

            Debug.Log(
                "<color=yellow>" +
                "Rakah 4 completed. Waiting for Salam." +
                "</color>"
            );

            return;
        }

        rakahCount++;

        sujudCount = 0;

        waitingForNextRakahOrSalam = false;

        currentState =
            PrayerState.PRAYER_START;

        if (ayahSyncManager != null)
        {
            ayahSyncManager.ResetSync();
        }

        Debug.Log(
            "<color=green>" +
            "Starting Rakah " +
            rakahCount +
            "</color>"
        );
    }

    /// <summary>
    /// Clears only the verified-verse duplicate key.
    /// This is required when a new rakah or prayer starts.
    /// </summary>
    private void ResetVerifiedVerseCache()
    {
        lastVerifiedVerseKey = "";
    }

    /// <summary>
    /// Uses QuranApiManager when available, while keeping a safe fallback
    /// if the component is not assigned in the Unity Inspector.
    /// </summary>
    private void SendInfoUsingApiOrFallback(
        string inputText,
        string fallbackText
    )
    {
        if (quranApi != null)
        {
            quranApi.ProcessVerse(
                inputText,
                true,
                formattedText =>
                {
                    string displayText =
                        string.IsNullOrWhiteSpace(formattedText)
                        ? fallbackText
                        : formattedText;

                    SendJsonToConsole("SHOW_INFO", displayText);
                }
            );
        }
        else
        {
            SendJsonToConsole("SHOW_INFO", fallbackText);
        }
    }

    public void ConfirmQuranRecitationStarted()
    {
        // بعد الركعة الرابعة لا نبدأ ركعة خامسة
        if (rakahCount >= 4)
        {
            return;
        }

        if (
            currentState ==
                PrayerState.SITTING &&
            waitingForNextRakahOrSalam
        )
        {
            StartNextRakah();

            currentState =
                PrayerState.STANDING_RECITATION;

            Debug.Log(
                "<color=green>" +
                "Quran confirmed. " +
                "Started Rakah " +
                rakahCount +
                "." +
                "</color>"
            );
        }
    }

    private void ClearGlassesScreen()
    {
        isScreenShowingText = false;
        lastPreviewSent = "";

        SendJsonToConsole("CLEAR_SCREEN", "");

        Debug.Log(
            "<color=yellow>🔇 Silence Detected: Clearing Screen</color>"
        );
    }

    public void ResetForNewBroadcast()
    {
        // Reset the prayer session so the next broadcast starts cleanly.
        currentState = PrayerState.OFFLINE;
        sujudCount = 0;
        rakahCount = 1;

        currentSilenceTimer = 0f;
        isScreenShowingText = false;

        lastPreviewSent = "";
        ResetVerifiedVerseCache();

        lock (queueLock)
        {
            pendingBroadcasts.Clear();
        }

        if (ayahSyncManager != null)
        {
            ayahSyncManager.ResetSync();
        }

        Debug.Log("PrayerStateManager reset for new broadcast.");
    }


    // =====================================================
    // إرسال الرسائل إلى النظارة
    // =====================================================

    private void SendJsonToConsole(
        string actionCommand,
        string textToDisplay
    )
    {
        BroadcastPacket packet =
            new BroadcastPacket
            {
                action =
                    actionCommand,

                text =
                    textToDisplay,

                currentState =
                    currentState.ToString()
            };

        string jsonOutput =
            JsonUtility.ToJson(packet);

        Debug.Log(
            $"<color=green>" +
            $"🚀 [Broadcasting JSON]:" +
            $"</color> {jsonOutput}"
        );

        lock (queueLock)
        {
            pendingBroadcasts.Enqueue(
                jsonOutput
            );
        }
    }
    public void DisplayPythonQuranText(
     string quranText
 )
    {
        if (string.IsNullOrEmpty(quranText))
        {
            return;
        }

        // إذا كنا ننتظر بعد السجدة الثانية
        // ووصل قرآن مؤكد من Python،
        // فهذا يعني أن الإمام بدأ ركعة جديدة.
        ConfirmQuranRecitationStarted();

        if (
            currentState !=
            PrayerState.STANDING_RECITATION
        )
        {
            return;
        }

        SendJsonToConsole(
            "SHOW_QURAN",
            quranText
        );
    }
}