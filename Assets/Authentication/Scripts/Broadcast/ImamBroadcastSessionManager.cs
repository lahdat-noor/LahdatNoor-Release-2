using UnityEngine;
using UnityEngine.Networking;
using System.Collections;
using RTLTMPro;
using UnityEngine.UI;
using System;
using TMPro;

/// <summary>
/// Coordinates one Imam broadcast lifecycle across UI, database activation, server ownership and
/// capture. Startup and stop generations prevent late asynchronous work from reviving a cancelled
/// broadcast. Database activation alone is not recognition or publication readiness.
/// </summary>
public partial class ImamBroadcastSessionManager : MonoBehaviour
{



    public GameObject startButton;
    public GameObject stopButton;
    public AndroidExternalAudioDetector audioDetector;
    public ImamSTT imamSTT;

    [Header("Speech Recognition Testing")]
    [SerializeField] private bool useAzureSTT = false;

    private Color originalStartButtonColor;
    [Header("Whisper / FastConformer Audio Capture")]
    public ImamAudioCaptureManager imamAudioCapture;

    [Header("FastConformer Start Gate")]
    [SerializeField] private float fastConformerStartupTimeoutSeconds = 20f;
    private bool broadcastDatabaseStartSucceeded = false;
    private string activatedBroadcastSessionId = "";

    // Remote cleanup gates Start independently of the bounded attempt's loading state.
    private bool isBroadcastStopping = false;
    private bool broadcastStartRequestInProgress = false;
    private bool quitAfterPublishingStop;
    private bool quitStopStarted;
    private const float SceneExitDrainTimeoutSeconds = 15f;
    private bool sceneExitInProgress;
    private bool sceneExitStopPending;

    [Header("Prayer Performed Confirmation")]
    [SerializeField] private GameObject prayerPerformedPopup;
    [SerializeField] private GameObject prayerPerformedYesCheckmark;
    [SerializeField] private GameObject prayerPerformedNoCheckmark;
    [SerializeField] private Button confirmPrayerPerformedButton;

    private bool? prayerPerformedAnswer;
    private string manualBeforeIqamaPrayerKey = "";
    private string manualBeforeIqamaPrayerName = "";
    private bool awaitingPrayerPerformedAnswer;
    public void StopBroadcastByImam()
    {
        // The first Stop clears the active flag. The same visible control must still retry cleanup,
        // even while the optional prayer-performed answer is pending.
        if (shutdownCleanupRequired)
        {
            StopBroadcast();
            return;
        }
        if (awaitingPrayerPerformedAnswer ||
            isBroadcastStopping || !isBroadcastStartingOrActive)
            return;

        bool shouldAsk =
         !string.IsNullOrEmpty(manualBeforeIqamaPrayerKey) &&
         prayerPerformedPopup != null &&
         ImamAutoBroadcastToggleUI.GetSavedAutoBroadcastSetting() &&
         prayerTimesManager != null &&
         TryGetPopupIqamaTiming(
             out string prayerName,
             out DateTime adhanTime,
             out DateTime iqamaTime) &&
         prayerName == manualBeforeIqamaPrayerName &&
         RamadanEvaluationClock.Now >= adhanTime &&
         RamadanEvaluationClock.Now < iqamaTime;

        if (!shouldAsk)
        {
            StopBroadcast();
            return;
        }

        // Freeze this prayer's decision before stopping.
        awaitingPrayerPerformedAnswer = true;
        StopBroadcast();
        StartCoroutine(ShowPrayerPerformedAfterStop());
    }

    private IEnumerator ShowPrayerPerformedAfterStop()
    {
        while (isBroadcastStopping)
            yield return null;

        if (sceneExitInProgress)
        {
            awaitingPrayerPerformedAnswer = false;
            yield break;
        }

        OpenPrayerPerformedPopup();
    }

    public void ConfirmPrayerPerformed()
    {
        if (!awaitingPrayerPerformedAnswer ||
            !prayerPerformedAnswer.HasValue)
            return;

        string prayerKey = manualBeforeIqamaPrayerKey;

        if (prayerPerformedAnswer.Value)
        {
            // Block this prayer only.
            cancelledAutomaticPrayerKey = prayerKey;
        }
        else
        {
            // Allow the normal automatic loop to handle this prayer.
            if (cancelledAutomaticPrayerKey == prayerKey)
                cancelledAutomaticPrayerKey = "";

            if (lastDetectedAutomaticPrayerKey == prayerKey)
                lastDetectedAutomaticPrayerKey = "";
        }

        awaitingPrayerPerformedAnswer = false;
        manualBeforeIqamaPrayerKey = "";
        manualBeforeIqamaPrayerName = "";
        prayerPerformedAnswer = null;

        if (prayerPerformedPopup != null)
            prayerPerformedPopup.SetActive(false);

        UpdateBroadcastScheduleCard();
    }
    public void SelectPrayerPerformedYes()
    {
        SetPrayerPerformedAnswer(true);
    }

    public void SelectPrayerPerformedNo()
    {
        SetPrayerPerformedAnswer(false);
    }

    private void SetPrayerPerformedAnswer(bool answer)
    {
        prayerPerformedAnswer = answer;

        if (prayerPerformedYesCheckmark != null)
            prayerPerformedYesCheckmark.SetActive(answer);

        if (prayerPerformedNoCheckmark != null)
            prayerPerformedNoCheckmark.SetActive(!answer);

        if (confirmPrayerPerformedButton != null)
            confirmPrayerPerformedButton.interactable = true;
    }

    private void OpenPrayerPerformedPopup()
    {
        prayerPerformedAnswer = null;

        if (prayerPerformedYesCheckmark != null)
            prayerPerformedYesCheckmark.SetActive(false);

        if (prayerPerformedNoCheckmark != null)
            prayerPerformedNoCheckmark.SetActive(false);

        if (confirmPrayerPerformedButton != null)
            confirmPrayerPerformedButton.interactable = false;

        if (prayerPerformedPopup != null)
            prayerPerformedPopup.SetActive(true);
    }
    private void OnEnable() { Application.wantsToQuit += WaitBeforeApplicationQuit; }
    private void OnDisable()
    {
        Application.wantsToQuit -= WaitBeforeApplicationQuit;
        if (awaitingMicrophonePermission)
        {
            awaitingMicrophonePermission = false;
            RestoreStartUIAfterFailedStart();
        }
        SuspendShutdownAttempt();
    }

    private bool WaitBeforeApplicationQuit()
    {
        // Delay application exit while this broadcast still owns startup, publication or cleanup work.
        if (quitAfterPublishingStop || (!shutdownCleanupRequired && !activationMayExist && !isBroadcastStartingOrActive && !isBroadcastStopping &&
            (imamAudioCapture == null || !imamAudioCapture.IsServerQuranPublishingStopPending)))
            return true;
        // Start one shutdown coroutine; repeated quit requests must not duplicate terminal operations.
        if (!quitStopStarted)
        {
            quitStopStarted = true;
            StartCoroutine(StopThenQuit());
        }
        return false;
    }

    private IEnumerator StopThenQuit()
    {
        yield return StopBroadcastAndWait();
        if (!IsBroadcastShutdownComplete) { quitStopStarted = false; yield break; }
        quitAfterPublishingStop = true;
        Application.Quit();
    }


    [Header("Prayer State Reset")]
    public PrayerStateManager prayerStateManager;

    [Header("Start Button Visual")]
    public Button startBroadcastButton;
    public RTLTextMeshPro startBroadcastButtonText;

    public Color activeStartButtonColor;
    public Color inactiveStartButtonColor;

    [SerializeField] private float prayerTimeCheckInterval = 1f;



    [Header("Broadcast Readiness Status")]
    [SerializeField] private Button broadcastReadyButton;
    [SerializeField] private RTLTextMeshPro broadcastReadyText;
    [SerializeField] private Image broadcastReadyDot;

    [SerializeField]
    private Color readyBroadcastColor =
        new Color32(0x6F, 0xA8, 0x6B, 0xFF); // #6FA86B

    [SerializeField]
    private Color notReadyBroadcastColor =
        new Color32(0xD9, 0x4A, 0x4A, 0xFF); // #D94A4A

    [Header("Broadcast Schedule Card")]
    [Tooltip("Displays the prayer name, for example: صلاة العصر.")]
    [SerializeField] private RTLTextMeshPro broadcastPrayerNameText;

    [Tooltip("Displays the current schedule state, for example: سيبدأ البث بعد.")]
    [SerializeField] private RTLTextMeshPro broadcastScheduleDetailsText;

    [Tooltip("Displays the live countdown using English digits, for example: 0:09.")]
    [SerializeField] private TMP_Text broadcastCountdownText;

    // Stores the label of the broadcast that is currently active.
    // This remains available after the manual popup closes.
    private string activeBroadcastDisplayName = "";

    [Header("Automatic Broadcast")]
    [SerializeField] private float automaticBroadcastCheckInterval = 1f;

    // Prevents handling the same automatic prayer more than once.
    private string lastDetectedAutomaticPrayerKey = "";

    // Prevents automatic start after the Imam explicitly cancels
    // microphone waiting for the current prayer.
    private string cancelledAutomaticPrayerKey = "";

    // Prevents starting another broadcast while one is already
    // starting or active.
    private bool isBroadcastStartingOrActive = false;

    [Header("Automatic Microphone Waiting")]
    [Tooltip("How long the automatic microphone popup stays locked before the X button appears.")]
    [SerializeField] private float automaticMicCloseDelaySeconds = 30f;

    // True while the automatic broadcast is waiting for the Imam
    // to connect an external microphone.
    private bool isWaitingForAutomaticMicrophone = false;

    // Stores the prayer that is currently waiting for a microphone.
    private string waitingAutomaticPrayerKey = "";
    private string waitingAutomaticPrayerName = "";

    private Coroutine automaticCloseButtonDelayCoroutine;

    [Header("Prayer Time Check")]
    public PrayerTimesManager prayerTimesManager;

    [Header("Prayer Time Warning Popup")]
    public GameObject prayerTimeWarningPopup;
    public RTLTextMeshPro prayerTimeWarningText;

    [Header("Manual Broadcast Start Popup")]
    [SerializeField] private GameObject manualBroadcastStartPopup;
    [SerializeField] private RTLTextMeshPro manualPopupTitleText;
    [SerializeField] private RTLTextMeshPro manualPopupMessageText;

    [SerializeField] private RTLTextMeshPro manualMicErrorText;
    [Tooltip("How often the manual popup checks the microphone connection.")]
    [SerializeField] private float manualMicCheckInterval = 0.3f;

    [SerializeField] private Button confirmManualStartButton;
    [SerializeField] private Button testBroadcastButton;
    [SerializeField] private Button cancelManualStartButton;
    [SerializeField] private GameObject qiyamOption;
    [SerializeField] private GameObject taraweehOption;
    private DateTime? manualNightScheduleDate;
    [SerializeField] private GameObject taraweehCheckmark;
    [SerializeField] private GameObject qiyamCheckmark;
    private DateTime? detectedPrayerScheduleDate;

    [Header("Manual Broadcast Selection")]
    [SerializeField] private GameObject testBroadcastCheckmark;

    // Stores the scheduled prayer detected by the system.
    private string detectedManualPrayerName = "";

    /// <summary>
    /// Represents the manual broadcast type selected by the Imam.
    /// </summary>
    private enum ManualBroadcastType
    {
        None = 0,
        // Value 1 belonged to the removed option; preserve surviving numeric values.
        Test = 2,
        Taraweeh = 3,
        Qiyam = 4
    }

    private ManualBroadcastType selectedManualBroadcastType =
        ManualBroadcastType.None;

    // Stores the type of the broadcast that is currently active.
    private ManualBroadcastType activeManualBroadcastType =
        ManualBroadcastType.None;

    private string url =
        "https://oiffeqmclxydfohpsgmj.supabase.co/rest/v1/broadcast_sessions";

    private string apiKey =
        "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJpc3MiOiJzdXBhYmFzZSIsInJlZiI6Im9pZmZlcW1jbHh5ZGZvaHBzZ21qIiwicm9sZSI6ImFub24iLCJpYXQiOjE3NzMyOTQ4NzIsImV4cCI6MjA4ODg3MDg3Mn0.1fz6UL7CQmse1F2HcIAhXdKoimxMBvwBOuxH6uxjWrg";

    private string mosqueId = "";
    private string imamId = "imam1";

    private void Start()
    {

        imamId = PlayerPrefs.GetString("user_id", "");

        if (string.IsNullOrEmpty(imamId))
        {
            Debug.LogError("[Broadcast] Imam user_id not found.");
        }
        else
        {
            Debug.Log("[Broadcast] Current Imam ID: " + imamId);
            StartCoroutine(LoadImamMosqueId());
        }

        if (startBroadcastButton != null)
        {
            Image buttonImage =
                startBroadcastButton.GetComponent<Image>();

            if (buttonImage != null)
            {
                originalStartButtonColor = buttonImage.color;
            }
        }

        // The manual start popup should be hidden when the scene starts.
        if (manualBroadcastStartPopup != null)
        {
            manualBroadcastStartPopup.SetActive(false);
        }

        // No manual type is selected when the scene starts.
        ResetManualBroadcastSelection();
        // Hide the manual microphone warning when the scene starts.
        if (manualMicErrorText != null)
        {
            manualMicErrorText.gameObject.SetActive(false);
        }

        // Connect the popup buttons through code.

        if (confirmManualStartButton != null)
        {
            confirmManualStartButton.onClick.AddListener(
                ConfirmDetectedPrayerBroadcast
            );
        }

        if (testBroadcastButton != null)
        {
            testBroadcastButton.onClick.AddListener(
                SelectTestBroadcast
            );
        }

        if (cancelManualStartButton != null)
        {
            cancelManualStartButton.onClick.AddListener(
                CloseManualBroadcastPopup
            );
        }

        // The automatic X button is used only to cancel waiting
        // for the microphone for the current automatic prayer.
        if (audioDetector != null &&
            audioDetector.automaticCloseButton != null)
        {
            audioDetector.automaticCloseButton.onClick.AddListener(
                CancelAutomaticMicrophoneWaiting
            );
        }

        UpdateStartButtonVisual();
        UpdateBroadcastReadinessStatus();
        UpdateBroadcastScheduleCard();

        if (broadcastReadyButton != null)
        {
            // Remove any old Inspector OnClick events
            // so only the readiness details popup is opened.
            broadcastReadyButton.onClick =
                new Button.ButtonClickedEvent();

            broadcastReadyButton.onClick.AddListener(
                ShowBroadcastReadinessDetails
            );
        }
        StartCoroutine(
            PrayerTimeButtonVisualLoop()
        );

        StartCoroutine(
            AutomaticBroadcastCheckLoop()
        );

        StartCoroutine(
    ManualMicrophoneValidationLoop()
);
    }

    /// <summary>
    /// Resolves the current Imam association before permitting broadcast selection. The response
    /// belongs to the captured user identity; a late result must not bind a different signed-in user.
    /// </summary>
    private IEnumerator LoadImamMosqueId()
    {
        string owner = imamId;
        while (!string.IsNullOrEmpty(owner) &&
            PlayerPrefs.GetInt("is_logged_in", 0) == 1 &&
            PlayerPrefs.GetString("user_id", "") == owner)
        {
            if (PrayerSettingsSync.CurrentUser == owner && PrayerSettingsSync.MosqueId > 0)
            {
                mosqueId = PrayerSettingsSync.MosqueId.ToString(System.Globalization.CultureInfo.InvariantCulture);
                yield break;
            }
            yield return null;
        }
    }


    private void OnDestroy()
    {
        GlobalUIManager.Instance?.ReleaseLoading(this);
        // Remove listeners when this object is destroyed
        // to avoid duplicated button calls.
        if (confirmManualStartButton != null)
        {
            confirmManualStartButton.onClick.RemoveListener(
                ConfirmDetectedPrayerBroadcast
            );
        }

        if (testBroadcastButton != null)
        {
            testBroadcastButton.onClick.RemoveListener(
                SelectTestBroadcast
            );
        }

        if (cancelManualStartButton != null)
        {
            cancelManualStartButton.onClick.RemoveListener(
                CloseManualBroadcastPopup
            );
        }

        if (audioDetector != null &&
            audioDetector.automaticCloseButton != null)
        {
            audioDetector.automaticCloseButton.onClick.RemoveListener(
                CancelAutomaticMicrophoneWaiting
            );
        }

        if (broadcastReadyButton != null)
        {
            broadcastReadyButton.onClick.RemoveListener(
                ShowBroadcastReadinessDetails
            );
        }
    }

    /// <summary>
    /// Updates the Start button and broadcast readiness
    /// status continuously.
    /// </summary>
    private IEnumerator PrayerTimeButtonVisualLoop()
    {
        while (true)
        {
            UpdateStartButtonVisual();
            UpdateBroadcastReadinessStatus();
            UpdateBroadcastScheduleCard();

            yield return new WaitForSeconds(
                prayerTimeCheckInterval
            );
        }
    }
    /// <summary>
    /// Continuously checks the microphone while the manual
    /// broadcast confirmation popup is open.
    /// </summary>
    private IEnumerator ManualMicrophoneValidationLoop()
    {
        while (true)
        {
            UpdateManualPopupMicrophoneState();

            yield return new WaitForSecondsRealtime(
                manualMicCheckInterval
            );
        }
    }

    /// <summary>
    /// Returns true only when the external microphone
    /// is currently connected.
    /// </summary>
    private bool IsManualMicrophoneConnected()
    {
        return
            audioDetector != null &&
            audioDetector.IsExternalAudioConnected();
    }

    /// <summary>
    /// Returns true when the Imam has either a detected
    /// scheduled prayer or has selected a manual broadcast type.
    /// </summary>
    private bool HasValidManualBroadcastChoice()
    {
        bool hasDetectedPrayer =
            !string.IsNullOrWhiteSpace(
                detectedManualPrayerName
            );

        bool hasManualSelection =
            selectedManualBroadcastType !=
            ManualBroadcastType.None;

        return
            hasDetectedPrayer ||
            hasManualSelection;
    }

    /// <summary>
    /// Updates the confirmation button and microphone warning
    /// inside the same manual broadcast popup.
    /// </summary>
    private void UpdateManualPopupMicrophoneState()
    {
        bool popupIsOpen =
            manualBroadcastStartPopup != null &&
            manualBroadcastStartPopup.activeInHierarchy;

        if (!popupIsOpen)
        {
            if (manualMicErrorText != null)
            {
                manualMicErrorText.gameObject.SetActive(false);
            }

            return;
        }

        bool microphoneConnected =
            IsManualMicrophoneConnected();

        bool hasValidChoice =
            HasValidManualBroadcastChoice();

        if (confirmManualStartButton != null)
        {
            confirmManualStartButton.interactable =
                microphoneConnected &&
                hasValidChoice;
        }

        if (manualMicErrorText != null)
        {
            manualMicErrorText.text =
                "يرجى توصيل الميكروفون أولًا";

            manualMicErrorText.gameObject.SetActive(
                !microphoneConnected
            );
        }
    }
    /// <summary>
    /// Monitors calculated Iqama times while automatic broadcasting
    /// is enabled. If the microphone is missing at the automatic start
    /// time, the system waits and starts immediately after connection.
    /// </summary>

    private IEnumerator AutomaticBroadcastCheckLoop()
    {
        while (true)
        {
            if (awaitingPrayerPerformedAnswer)
            {
                yield return new WaitForSeconds(
                    automaticBroadcastCheckInterval);
                continue;
            }

            bool automaticBroadcastEnabled =
                ImamAutoBroadcastToggleUI.GetSavedAutoBroadcastSetting();

            if (!automaticBroadcastEnabled)
            {
                if (isWaitingForAutomaticMicrophone)
                {
                    EndAutomaticMicrophoneWaiting();
                }

                yield return new WaitForSeconds(
                    automaticBroadcastCheckInterval);
                continue;
            }

            if (prayerTimesManager == null)
            {
                prayerTimesManager = PrayerTimesManager.Instance;
            }

            // لا نبدأ محاولة أخرى أثناء بدء البث أو تشغيله أو إيقافه.
            if (isBroadcastStartingOrActive ||
                isBroadcastStopping ||
                shutdownCleanupRequired ||
                sceneExitInProgress)
            {
                yield return new WaitForSeconds(
                    automaticBroadcastCheckInterval);
                continue;
            }

            if (isWaitingForAutomaticMicrophone)
            {
                if (!IsCurrentAutomaticPrayer(waitingAutomaticPrayerKey, waitingAutomaticPrayerName))
                    EndAutomaticMicrophoneWaiting();
                else
                    HandleAutomaticMicrophoneWaiting();

                yield return new WaitForSeconds(
                    automaticBroadcastCheckInterval);
                continue;
            }

            if (prayerTimesManager != null &&
                prayerTimesManager.TryGetPrayerForAutomaticStart(
                    out string prayerName,
                    out DateTime automaticStartTime))
            {
                string prayerKey =
                    prayerName + "_" +
                    automaticStartTime.ToString("yyyy-MM-dd_HH-mm");

                bool alreadyHandled =
                    prayerKey == lastDetectedAutomaticPrayerKey;

                bool cancelledByImam =
                    prayerKey == cancelledAutomaticPrayerKey;

                if (!alreadyHandled && !cancelledByImam)
                {
                    Debug.Log(
                        "Automatic broadcast prayer detected: " +
                        prayerName + " at " +
                        automaticStartTime.ToString("HH:mm"));

                    bool microphoneConnected =
                        audioDetector != null &&
                        audioDetector.IsExternalAudioConnected();

                    if (microphoneConnected)
                    {
                        StartAutomaticBroadcastForPrayer(
                            prayerKey,
                            prayerName);
                    }
                    else
                    {
                        BeginAutomaticMicrophoneWaiting(
                            prayerKey,
                            prayerName);
                    }
                }
            }

            yield return new WaitForSeconds(
                automaticBroadcastCheckInterval);
        }
    }


    /// <summary>
    /// Opens the microphone popup in automatic-wait mode and hides
    /// both close controls. The X button appears after the delay.
    /// </summary>
    private void BeginAutomaticMicrophoneWaiting(
        string prayerKey,
        string prayerName)
    {
        if (isWaitingForAutomaticMicrophone)
        {
            return;
        }

        if (audioDetector == null)
        {
            Debug.LogError(
                "Cannot wait for automatic microphone because AndroidExternalAudioDetector is not assigned."
            );

            return;
        }

        isWaitingForAutomaticMicrophone = true;
        waitingAutomaticPrayerKey = prayerKey;
        waitingAutomaticPrayerName = prayerName;

        audioDetector.ShowAutomaticMicWaitPopup(
            "تعذر بدء البث التلقائي\nيرجى توصيل الميكروفون لبدء البث"
        );

        UpdateBroadcastScheduleCard();

        if (automaticCloseButtonDelayCoroutine != null)
        {
            StopCoroutine(
                automaticCloseButtonDelayCoroutine
            );
        }

        automaticCloseButtonDelayCoroutine =
            StartCoroutine(
                ShowAutomaticCloseButtonAfterDelay()
            );

        Debug.Log(
            "Automatic broadcast is waiting for the microphone: "
            + prayerName
        );
    }

    /// <summary>
    /// Keeps the automatic popup locked for the configured duration,
    /// then reveals the small X button.
    /// </summary>
    private IEnumerator ShowAutomaticCloseButtonAfterDelay()
    {
        if (audioDetector != null)
        {
            audioDetector.SetAutomaticCloseButtonVisible(false);
        }

        yield return new WaitForSecondsRealtime(
            automaticMicCloseDelaySeconds
        );

        if (isWaitingForAutomaticMicrophone &&
            audioDetector != null)
        {
            audioDetector.SetAutomaticCloseButtonVisible(true);
        }

        automaticCloseButtonDelayCoroutine = null;
    }

    /// <summary>
    /// Checks the microphone while an automatic prayer is waiting.
    /// Once connected, the popup closes and the broadcast starts
    /// immediately without another confirmation.
    /// </summary>
    private void HandleAutomaticMicrophoneWaiting()
    {
        if (!isWaitingForAutomaticMicrophone ||
            audioDetector == null)
        {
            return;
        }

        if (!audioDetector.IsExternalAudioConnected())
        {
            return;
        }

        string prayerKey = waitingAutomaticPrayerKey;
        string prayerName = waitingAutomaticPrayerName;
        if (!IsCurrentAutomaticPrayer(prayerKey, prayerName))
        {
            EndAutomaticMicrophoneWaiting();
            return;
        }

        EndAutomaticMicrophoneWaiting();

        StartAutomaticBroadcastForPrayer(
            prayerKey,
            prayerName
        );
    }

    /// <summary>
    /// Cancels the automatic waiting attempt for this prayer only.
    /// Connecting the microphone later will not auto-start this prayer,
    /// but manual start remains available.
    /// </summary>
    private void CancelAutomaticMicrophoneWaiting()
    {
        if (!isWaitingForAutomaticMicrophone)
        {
            return;
        }

        cancelledAutomaticPrayerKey =
            waitingAutomaticPrayerKey;

        string cancelledPrayerName =
            waitingAutomaticPrayerName;

        EndAutomaticMicrophoneWaiting();

        Debug.Log(
            "Automatic microphone waiting was cancelled for: "
            + cancelledPrayerName
        );
    }

    /// <summary>
    /// Closes and resets the automatic microphone waiting popup.
    /// </summary>
    private void EndAutomaticMicrophoneWaiting()
    {
        if (automaticCloseButtonDelayCoroutine != null)
        {
            StopCoroutine(
                automaticCloseButtonDelayCoroutine
            );

            automaticCloseButtonDelayCoroutine = null;
        }

        if (audioDetector != null)
        {
            audioDetector.SetAutomaticCloseButtonVisible(false);
            audioDetector.CloseMicHelpPopup();
        }

        isWaitingForAutomaticMicrophone = false;
        waitingAutomaticPrayerKey = "";
        waitingAutomaticPrayerName = "";

        UpdateBroadcastScheduleCard();
    }

    /// <summary>
    /// Starts an automatic prayer through the same central broadcast
    /// flow used by manual scheduled prayers.
    /// </summary>
    private bool IsCurrentAutomaticPrayer(string prayerKey, string prayerName)
    {
        return PrayerSettingsSync.IqamaReady &&
            mosqueId == PrayerSettingsSync.MosqueId.ToString(System.Globalization.CultureInfo.InvariantCulture) &&
            prayerTimesManager != null &&
            prayerTimesManager.TryGetAutomaticStartTime(prayerName, out DateTime start) &&
            prayerKey == prayerName + "_" + start.ToString("yyyy-MM-dd_HH-mm");
    }

    private void StartAutomaticBroadcastForPrayer(
        string prayerKey,
        string prayerName)
    {
        if (!IsCurrentAutomaticPrayer(prayerKey, prayerName) ||
            prayerKey == cancelledAutomaticPrayerKey ||
            isBroadcastStartingOrActive)
        {
            return;
        }

        StartBroadcastInternal(
      requireScheduledPrayerTime: true,
      isAutomaticAttempt: true,
      automaticPrayerKey: prayerKey,
      automaticPrayerName: prayerName
  );
        // The central start method sets this flag only after all
        // immediate validation checks pass.
        if (isBroadcastStartingOrActive)
        {
            lastDetectedAutomaticPrayerKey = prayerKey;
        }
    }

    private bool IsPrayerTimeAllowed()
    {
        if (prayerTimesManager == null)
        {
            prayerTimesManager =
                PrayerTimesManager.Instance;
        }

        if (prayerTimesManager == null)
        {
            Debug.LogWarning(
                "PrayerTimesManager is not assigned."
            );

            return false;
        }

        return prayerTimesManager.IsPrayerTimeNow();
    }

    private void ShowPrayerTimeWarningPopup()
    {
        if (prayerTimeWarningText != null)
        {
            prayerTimeWarningText.text =
                "لا يمكن بدء البث، لم يحن وقت الصلاة بعد";
        }

        if (prayerTimeWarningPopup != null)
        {
            prayerTimeWarningPopup.SetActive(true);
        }
    }

    /// <summary>
    /// Keeps the manual Start Broadcast button fully visible and usable.
    /// Prayer validation is handled inside the manual popup and shared
    /// central start flow.
    /// </summary>
    private void UpdateStartButtonVisual()
    {
        if (startBroadcastButton != null)
        {
            Image buttonImage =
                startBroadcastButton.GetComponent<Image>();

            if (buttonImage != null)
            {
                Color buttonColor = originalStartButtonColor;
                buttonColor.a = 1f;
                buttonImage.color = buttonColor;
            }
        }

        if (startBroadcastButtonText != null)
        {
            Color textColor =
                startBroadcastButtonText.color;

            textColor.a = 1f;
            startBroadcastButtonText.color = textColor;
        }
    }

    /// <summary>
    /// Returns whether the current time is inside
    /// an allowed scheduled prayer period.
    /// </summary>
    private bool IsPrayerReadyForBroadcastStatus()
    {
        prayerTimesManager =
            PrayerTimesManager.Instance;

        if (prayerTimesManager == null ||
            !prayerTimesManager.timesLoaded)
        {
            return false;
        }

        return prayerTimesManager.TryGetCurrentPrayer(
            out _,
            out _
        );
    }

    /// <summary>
    /// Returns whether an external microphone
    /// is currently connected.
    /// </summary>
    private bool IsMicrophoneReadyForBroadcastStatus()
    {
        return
            audioDetector != null &&
            audioDetector.IsExternalAudioConnected();
    }

    /// <summary>
    /// Updates the readiness text and status dot.
    ///
    /// Ready requires both:
    /// 1. The current time is inside a prayer period.
    /// 2. The external microphone is connected.
    /// </summary>
    private void UpdateBroadcastReadinessStatus()
    {
        bool prayerReady =
            IsPrayerReadyForBroadcastStatus();

        bool microphoneReady =
            IsMicrophoneReadyForBroadcastStatus();

        bool broadcastReady =
            prayerReady &&
            microphoneReady;

        string statusMessage =
            broadcastReady
                ? "جاهز للبث"
                : "البث غير جاهز";

        Color statusColor =
            broadcastReady
                ? readyBroadcastColor
                : notReadyBroadcastColor;

        if (broadcastReadyText != null)
        {
            broadcastReadyText.text =
                statusMessage;

            broadcastReadyText.color =
                statusColor;
        }

        if (broadcastReadyDot != null)
        {
            broadcastReadyDot.color =
                statusColor;
        }
    }

    /// <summary>
    /// Updates the main broadcast card according to the current state.
    ///
    /// Priority:
    /// 1. Active broadcast.
    /// 2. Waiting for the automatic-broadcast microphone.
    /// 3. Automatic broadcast countdown when automatic mode is enabled.
    /// 4. Normal prayer countdown when automatic mode is disabled.
    /// </summary>
    private void UpdateBroadcastScheduleCard()
    {
        if (prayerTimesManager == null)
        {
            prayerTimesManager =
                PrayerTimesManager.Instance;
        }

        // An active broadcast always has the highest display priority.
        if (isBroadcastStartingOrActive)
        {
            SetBroadcastScheduleCard(
                BuildBroadcastTitle(activeBroadcastDisplayName),
                "البث جارٍ",
                "",
                false
            );

            return;
        }

        // The automatic start time was reached, but the microphone
        // is still disconnected.
        if (isWaitingForAutomaticMicrophone)
        {
            SetBroadcastScheduleCard(
                BuildBroadcastTitle(waitingAutomaticPrayerName),
                "بانتظار توصيل الميكروفون",
                "",
                false
            );

            return;
        }

        if (prayerTimesManager != null && IsPrayerPreviewEnabled)
        {
            ShowSimulatedPrayerCountdown();
            return;
        }

        testPrayerPreview = null;
        if (prayerTimesManager == null ||
            !prayerTimesManager.timesLoaded)
        {
            SetBroadcastScheduleCard(
                "أوقات الصلاة",
                "جاري تحميل أوقات الصلاة...",
                "",
                false
            );

            return;
        }

        bool automaticBroadcastEnabled =
            ImamAutoBroadcastToggleUI
                .GetSavedAutoBroadcastSetting();

        if (automaticBroadcastEnabled)
        {
            ShowAutomaticBroadcastCountdown();
        }
        else
        {
            ShowNormalPrayerCountdown();
        }
    }

    /// <summary>
    /// Displays the countdown to the calculated automatic start time:
    /// prayer time + the saved Iqama delay.
    /// </summary>
    private void ShowAutomaticBroadcastCountdown()
    {
        bool scheduleFound =
            prayerTimesManager.TryGetRelevantAutomaticBroadcast(
                out string prayerName,
                out DateTime adhanTime,
                out DateTime automaticStartTime
            );

        if (!scheduleFound)
        {
            SetBroadcastScheduleCard(
                "أوقات الصلاة",
                "تعذر تحديد موعد البث",
                "",
                false
            );

            return;
        }

        string prayerKey =
            prayerName
            + "_"
            + automaticStartTime.ToString(
                "yyyy-MM-dd_HH-mm"
            );

        TimeSpan remaining =
            automaticStartTime - DateTime.Now;

        if (remaining.TotalSeconds > 0)
        {
            SetBroadcastScheduleCard(
                BuildBroadcastTitle(prayerName),
                "سيبدأ البث بعد",
                FormatCountdown(remaining),
                true
            );

            return;
        }

        // The Imam cancelled automatic microphone waiting
        // for this prayer only.
        if (prayerKey == cancelledAutomaticPrayerKey)
        {
            SetBroadcastScheduleCard(
                BuildBroadcastTitle(prayerName),
                "تم إلغاء البدء التلقائي",
                "",
                false
            );

            return;
        }

        // The calculated automatic start time has arrived.
        // The automatic-start loop will either start the broadcast
        // or switch the card to microphone waiting.
        SetBroadcastScheduleCard(
            BuildBroadcastTitle(prayerName),
            "حان وقت بدء البث",
            "",
            false
        );
    }

    /// <summary>
    /// Displays a normal countdown to the next prayer when
    /// automatic broadcasting is disabled.
    /// During an active prayer period, the card keeps displaying
    /// the current prayer instead of immediately switching to the next one.
    /// </summary>
    private void ShowNormalPrayerCountdown()
    {
        if (prayerTimesManager.TryGetCurrentPrayer(
            out string currentPrayerName,
            out DateTime currentPrayerTime))
        {
            SetBroadcastScheduleCard(
                BuildBroadcastTitle(currentPrayerName),
                "حان وقت الصلاة",
                "",
                false
            );

            return;
        }

        (string name, DateTime time) nextPrayer =
            prayerTimesManager.GetNextPrayer();

        TimeSpan remaining =
            nextPrayer.time - DateTime.Now;

        if (remaining.TotalSeconds <= 0)
        {
            SetBroadcastScheduleCard(
                BuildBroadcastTitle(nextPrayer.name),
                "حان وقت الصلاة",
                "",
                false
            );

            return;
        }

        SetBroadcastScheduleCard(
            BuildBroadcastTitle(nextPrayer.name),
            "موعد الصلاة بعد",
            FormatCountdown(remaining),
            true
        );
    }

    /// <summary>
    /// Applies all text values to the broadcast schedule card.
    /// </summary>
    private void SetBroadcastScheduleCard(
        string prayerTitle,
        string details,
        string countdown,
        bool showCountdown)
    {
        if (broadcastPrayerNameText != null)
        {
            broadcastPrayerNameText.text =
                prayerTitle;
        }

        if (broadcastScheduleDetailsText != null)
        {
            broadcastScheduleDetailsText.text =
                details;
        }

        if (broadcastCountdownText != null)
        {
            broadcastCountdownText.text =
                showCountdown
                    ? countdown
                    : "";

            broadcastCountdownText.gameObject.SetActive(
                showCountdown
            );
        }
    }

    /// <summary>
    /// Adds the word صلاة to normal prayer names while preserving
    /// special manual broadcast labels.
    /// </summary>
    private string BuildBroadcastTitle(
        string broadcastName)
    {
        if (string.IsNullOrWhiteSpace(broadcastName))
        {
            return "البث";
        }

        if (broadcastName == "صلاة أخرى" ||
            broadcastName == "بث تجريبي" ||
            broadcastName == "بث غير مجدول")
        {
            return broadcastName;
        }

        return "صلاة " + broadcastName;
    }

    /// <summary>
    /// Formats a remaining duration as H:MM using English digits.
    /// The minute value is rounded upward so the card never shows
    /// zero before the target time is actually reached.
    /// </summary>
    private string FormatCountdown(TimeSpan remaining)
    {
        int totalSeconds =
            (int)Math.Ceiling(
                Math.Max(0, remaining.TotalSeconds)
            );

        int hours = totalSeconds / 3600;
        int minutes = (totalSeconds % 3600) / 60;
        int seconds = totalSeconds % 60;

        string countdown;

        if (hours > 0)
        {
            countdown =
                $"{hours}:{minutes:00}:{seconds:00}";
        }
        else
        {
            countdown =
                $"{minutes}:{seconds:00}";
        }

        const string arabicDigits = "٠١٢٣٤٥٦٧٨٩";

        for (int i = 0; i < 10; i++)
        {
            countdown = countdown.Replace(
                (char)('0' + i),
                arabicDigits[i]
            );
        }

        return countdown;
    }

    /// <summary>
    /// Stores the correct display label before the broadcast starts.
    /// </summary>
    private void CaptureActiveBroadcastDisplayName(
        bool isAutomaticAttempt,
        string automaticPrayerName)
    {
        if (isAutomaticAttempt &&
            !string.IsNullOrWhiteSpace(
                automaticPrayerName))
        {
            activeBroadcastDisplayName =
                automaticPrayerName;

            return;
        }

        if (!string.IsNullOrWhiteSpace(
            detectedManualPrayerName))
        {
            activeBroadcastDisplayName =
                detectedManualPrayerName;

            return;
        }

        if (activeManualBroadcastType ==
            ManualBroadcastType.Test)
        {
            activeBroadcastDisplayName =
                "بث غير مجدول";

            return;
        }

        if (prayerTimesManager != null &&
            prayerTimesManager.TryGetCurrentPrayer(
                out string currentPrayerName,
                out DateTime currentPrayerTime))
        {
            activeBroadcastDisplayName =
                currentPrayerName;

            return;
        }

        activeBroadcastDisplayName =
            "البث";
    }

    /// <summary>
    /// Explains why the scheduled broadcast is ready
    /// or not ready when the Imam presses the status row.
    /// </summary>
    private void ShowBroadcastReadinessDetails()
    {
        bool prayerReady =
            IsPrayerReadyForBroadcastStatus();

        bool microphoneReady =
            IsMicrophoneReadyForBroadcastStatus();

        string message;

        if (prayerReady && microphoneReady)
        {
            message =
                "النظام جاهز لبدء البث";
        }
        else if (!prayerReady && !microphoneReady)
        {
            message =
                "البث غير جاهز\n"
                + "لم يحن وقت الصلاة والميكروفون غير متصل";
        }
        else if (!prayerReady)
        {
            message =
                "البث غير جاهز\n"
                + "لم يحن وقت الصلاة بعد";
        }
        else
        {
            message =
                "البث غير جاهز\n"
                + "يرجى توصيل الميكروفون";
        }

        if (prayerTimeWarningText != null)
        {
            prayerTimeWarningText.text =
                message;
        }

        if (prayerTimeWarningPopup != null)
        {
            prayerTimeWarningPopup.SetActive(true);
        }
    }

    /// <summary>
    /// Opens the manual start popup when the Imam presses
    /// the Start Broadcast button.
    /// </summary>
    /// 
    private IEnumerator ReadNightPrayerTimesForPopup(
    DateTime scheduleDate,
    System.Action<ImamScheduleDataManager.PrayerRecord,
                  ImamScheduleDataManager.PrayerRecord> onLoaded)
    {
        var manager = broadcastScheduleDataManager;
        if (manager == null)
            manager = FindFirstObjectByType<ImamScheduleDataManager>();

        var reader = manager != null ? manager.CreateBroadcastContextReader() : null;
        if (reader == null)
        {
            onLoaded?.Invoke(null, null);
            yield break;
        }

        try
        {
            bool calendarReady = false;
            yield return reader.ReadBroadcastCalendar(scheduleDate, ok => calendarReady = ok);
            if (!calendarReady)
            {
                onLoaded?.Invoke(null, null);
                yield break;
            }
            yield return reader.LoadNightPrayerTimesForDateCoroutine(
                scheduleDate, onLoaded);
        }
        finally
        {
            if (reader != null)
                Destroy(reader.gameObject);
        }
    }
    private static DateTime? GetNightScheduleDate(
    DateTime now,
    PrayerTimesManager.PrayerTimesForDate todayTimes)
    {
        if (now < todayTimes.fajr)
            return now.Date.AddDays(-1);

        if (now >= todayTimes.isha)
            return now.Date;

        return null;
    }
    private static DateTime? GetNightPrayerStart(
    DateTime scheduleDate,
    DateTime isha,
    DateTime nextFajr,
    string savedTime,
    TimeSpan defaultTime)
    {
        TimeSpan timeOfDay = defaultTime;

        if (!string.IsNullOrWhiteSpace(savedTime) &&
            (!TimeSpan.TryParse(
                savedTime,
                System.Globalization.CultureInfo.InvariantCulture,
                out timeOfDay) ||
             timeOfDay < TimeSpan.Zero ||
             timeOfDay >= TimeSpan.FromDays(1)))
        {
            return null;
        }

        DateTime start = scheduleDate.Date.Add(timeOfDay);
        if (start < isha)
            start = start.AddDays(1);

        return start >= isha && start < nextFajr ? start : (DateTime?)null;
    }
    private int nightPopupRequestId;
    private string detectedNightPrayerKey;

    private sealed class PrayerPreview
    {
        public DateTime Now;
        public bool RamadanEnabled;
        public bool AnnouncementConfirmed;
        public int TimeRevision;
        public PrayerTimesManager.PrayerTimesForDate DayTimes;
        public string DailyPrayer;
        public string NextPrayer;
        public DateTime NextTime;
        public DateTime? NightDate;
        public DateTime? Taraweeh;
        public DateTime? Qiyam;
        public ImamScheduleDataManager.PrayerRecord TaraweehPlan;
        public ImamScheduleDataManager.PrayerRecord QiyamPlan;
        public DateTime? FollowingFajr;
        public string NightPrayerKey;
        public bool Ready;

        public string CurrentPrayer => NightPrayerKey == "Qiyam" ? "القيام" :
            NightPrayerKey == "Taraweeh" ? "التراويح" : DailyPrayer;
    }

    private PrayerPreview testPrayerPreview;

    private static bool IsPrayerPreviewEnabled =>
        RamadanEvaluationClock.IsEnabled || RamadanEvaluationClock.HasTestTime;

    public bool TryGetSimulatedPrayerPreview(
        out DateTime now,
        out PrayerTimesManager.PrayerTimesForDate dayTimes,
        out string currentPrayer,
        out string nextPrayer,
        out DateTime nextTime)
    {
        now = RamadanEvaluationClock.Now;
        dayTimes = null;
        currentPrayer = nextPrayer = "";
        nextTime = default;

        if (!IsPrayerPreviewEnabled || prayerTimesManager == null)
            return false;

        PrayerPreview preview = GetOrLoadTestPrayerPreview();
        if (!preview.Ready || preview.DayTimes == null)
            return false;

        now = preview.Now;
        dayTimes = preview.DayTimes;
        currentPrayer = preview.CurrentPrayer;
        nextPrayer = preview.NextPrayer;
        nextTime = preview.NextTime;
        return true;
    }

    private void ShowSimulatedPrayerCountdown()
    {
        if (!TryGetSimulatedPrayerPreview(out DateTime now, out _, out string current,
            out string next, out DateTime nextTime))
        {
            SetBroadcastScheduleCard("أوقات الصلاة", "جاري تحميل أوقات المحاكاة...", "", false);
            return;
        }

        if (!string.IsNullOrEmpty(current))
        {
            SetBroadcastScheduleCard(BuildBroadcastTitle(current), "حان وقت الصلاة", "", false);
            return;
        }

        if (string.IsNullOrEmpty(next))
        {
            SetBroadcastScheduleCard("أوقات الصلاة", "تعذر تحديد الصلاة القادمة", "", false);
            return;
        }

        SetBroadcastScheduleCard(BuildBroadcastTitle(next), "موعد الصلاة بعد",
            FormatCountdown(nextTime - now), true);
    }

    private PrayerPreview GetOrLoadTestPrayerPreview()
    {
        DateTime now = RamadanEvaluationClock.Now;
        bool ramadanEnabled = RamadanEvaluationClock.IsEnabled;
        bool confirmed = RamadanEvaluationClock.AnnouncementConfirmed;
        int revision = prayerTimesManager.TestTimeRevision;

        if (testPrayerPreview != null &&
            testPrayerPreview.Now == now &&
            testPrayerPreview.RamadanEnabled == ramadanEnabled &&
            testPrayerPreview.AnnouncementConfirmed == confirmed &&
            testPrayerPreview.TimeRevision == revision)
            return testPrayerPreview;

        var preview = new PrayerPreview
        {
            Now = now,
            RamadanEnabled = ramadanEnabled,
            AnnouncementConfirmed = confirmed,
            TimeRevision = revision
        };
        testPrayerPreview = preview;

        prayerTimesManager.GetPrayerTimesForDate(now.Date, (ok, times) =>
        {
            if (!IsCurrentTestPrayerPreview(preview))
                return;

            if (!ok || times == null)
            {
                preview.Ready = true;
                return;
            }

            preview.DayTimes = times;
            ResolveNightPrayerPreview(preview, () => IsCurrentTestPrayerPreview(preview), () =>
            {
                FillTestPrayerPreview(preview);
                if (preview.NextPrayer != null)
                {
                    preview.Ready = true;
                    return;
                }

                prayerTimesManager.GetPrayerTimesForDate(now.Date.AddDays(1), (nextOk, nextTimes) =>
                {
                    if (!IsCurrentTestPrayerPreview(preview))
                        return;

                    if (nextOk && nextTimes != null)
                    {
                        preview.NextPrayer = "الفجر";
                        preview.NextTime = nextTimes.fajr;
                    }

                    preview.Ready = true;
                });
            });
        });

        return preview;
    }

    private bool IsCurrentTestPrayerPreview(PrayerPreview preview)
    {
        return ReferenceEquals(testPrayerPreview, preview) &&
            IsPrayerPreviewEnabled &&
            RamadanEvaluationClock.Now == preview.Now &&
            RamadanEvaluationClock.IsEnabled == preview.RamadanEnabled &&
            RamadanEvaluationClock.AnnouncementConfirmed == preview.AnnouncementConfirmed &&
            prayerTimesManager != null && prayerTimesManager.TestTimeRevision == preview.TimeRevision;
    }

    private static void FillTestPrayerPreview(PrayerPreview preview)
    {
        var times = preview.DayTimes;
        var daily = new[]
        {
            (name: "الفجر", start: times.fajr, minutes: 60),
            (name: "الظهر", start: times.dhuhr, minutes: 60),
            (name: "العصر", start: times.asr, minutes: 60),
            (name: "المغرب", start: times.maghrib, minutes: 60),
            (name: "العشاء", start: times.isha, minutes: 120)
        };

        foreach (var prayer in daily)
        {
            if (preview.DailyPrayer == null && preview.Now >= prayer.start &&
                preview.Now <= prayer.start.AddMinutes(prayer.minutes))
                preview.DailyPrayer = prayer.name;

            ConsiderNext(prayer.name, prayer.start);
        }

        ConsiderNext("التراويح", preview.Taraweeh);
        ConsiderNext("القيام", preview.Qiyam);
        ConsiderNext("الفجر", preview.FollowingFajr);

        void ConsiderNext(string name, DateTime? start)
        {
            if (!start.HasValue || start.Value <= preview.Now ||
                (preview.NextPrayer != null && start.Value >= preview.NextTime))
                return;

            preview.NextPrayer = name;
            preview.NextTime = start.Value;
        }
    }

    private void ResolveNightPrayerPreview(
        PrayerPreview preview,
        Func<bool> isCurrent,
        Action onFinished)
    {
        DateTime now = preview.Now;
        var todayTimes = preview.DayTimes;
        DateTime? scheduleDate = GetNightScheduleDate(now, todayTimes);
        if (!scheduleDate.HasValue)
        {
            onFinished();
            return;
        }

        DateTime nightDate = scheduleDate.Value;
        var schedule = broadcastScheduleDataManager;
        if (schedule == null)
            schedule = FindFirstObjectByType<ImamScheduleDataManager>();

        DateTime? ramadanStart = preview.RamadanEnabled
            ? (preview.AnnouncementConfirmed
                ? RamadanEvaluationClock.RamadanStart : (DateTime?)null)
            : (schedule != null && schedule.RamadanStartConfirmed
                ? schedule.ConfirmedRamadanStartDate : null);

        DateTime? shawwalStart = preview.RamadanEnabled
            ? RamadanEvaluationClock.RamadanStart.AddDays(RamadanEvaluationClock.RamadanDays)
            : (schedule != null && schedule.ShawwalStartConfirmed
                ? schedule.ConfirmedShawwalStartDate : null);

        int ramadanDay = ramadanStart.HasValue
            ? (nightDate - ramadanStart.Value.Date).Days + 1
            : RamadanEvaluationClock.GetDayOfMonth(nightDate);

        bool isRamadanNight = ramadanStart.HasValue
            ? ramadanDay >= 0 && ramadanDay <= 30
            : RamadanEvaluationClock.GetMonth(nightDate) == 9;

        if (!isRamadanNight ||
            (shawwalStart.HasValue && nightDate.AddDays(1) >= shawwalStart.Value.Date))
        {
            onFinished();
            return;
        }

        bool afterMidnight = nightDate < now.Date;
        DateTime otherDate = afterMidnight ? nightDate : now.Date.AddDays(1);

        prayerTimesManager.GetPrayerTimesForDate(otherDate, (otherOk, otherTimes) =>
        {
            if (!isCurrent())
                return;

            if (!otherOk || otherTimes == null)
            {
                onFinished();
                return;
            }

            DateTime isha = afterMidnight ? otherTimes.isha : todayTimes.isha;
            DateTime fajr = afterMidnight ? todayTimes.fajr : otherTimes.fajr;
            preview.FollowingFajr = fajr;
            if (now < isha || now >= fajr)
            {
                onFinished();
                return;
            }

            StartCoroutine(ReadNightPrayerTimesForPopup(nightDate, (taraweeh, qiyam) =>
            {
                if (!isCurrent())
                    return;

                var offsets = PrayerSettingsSync.Iqama;
                TimeSpan taraweehDefault = offsets == null ? TimeSpan.Zero :
                    isha.AddMinutes(offsets.isha_minutes + 20).TimeOfDay;

                preview.NightDate = nightDate;
                preview.TaraweehPlan = taraweeh;
                preview.QiyamPlan = qiyam;
                preview.Taraweeh = offsets == null && string.IsNullOrWhiteSpace(taraweeh?.prayer_time)
                    ? null : GetNightPrayerStart(nightDate, isha, fajr, taraweeh?.prayer_time, taraweehDefault);

                preview.Qiyam = ramadanDay >= 20
                    ? GetNightPrayerStart(
                        nightDate, isha, fajr, qiyam?.prayer_time, TimeSpan.FromHours(1))
                    : null;

                bool matchesTaraweeh = IsNightPrayerActive(now, preview.Taraweeh);
                bool matchesQiyam = IsNightPrayerActive(now, preview.Qiyam);
                if (preview.RamadanEnabled && ramadanDay == 0)
                {
                    Debug.Log(
                        $"[Ramadan Test] First Taraweeh: now={now:yyyy-MM-dd HH:mm}, " +
                        $"night={nightDate:yyyy-MM-dd}, isha={isha:HH:mm}, " +
                        $"saved={taraweeh?.prayer_time ?? "(none)"}, " +
                        $"start={preview.Taraweeh:HH:mm}, active={matchesTaraweeh}");
                }
                if (matchesQiyam && (!matchesTaraweeh || preview.Qiyam.Value >= preview.Taraweeh.Value))
                    preview.NightPrayerKey = "Qiyam";
                else if (matchesTaraweeh)
                    preview.NightPrayerKey = "Taraweeh";

                onFinished();
            }));
        });
    }

    private static bool IsNightPrayerActive(DateTime now, DateTime? start)
    {
        return start.HasValue && now >= start.Value && now < start.Value.AddMinutes(60);
    }

    private void DetectNightPrayerForPopup()
    {
        int requestId = ++nightPopupRequestId;
        detectedNightPrayerKey = null;
        manualNightScheduleDate = null;
        nightPlanPreview = null;
        if (qiyamOption != null)
            qiyamOption.SetActive(false);
        if (taraweehOption != null)
            taraweehOption.SetActive(false);
        if (prayerTimesManager == null)
            return;

        if (IsPrayerPreviewEnabled)
        {
            StartCoroutine(WaitForTestPrayerPreview(requestId));
            return;
        }

        var preview = new PrayerPreview { Now = DateTime.Now };
        prayerTimesManager.GetPrayerTimesForDate(preview.Now.Date, (ok, times) =>
        {
            if (!ok || times == null || !IsCurrentPopup())
                return;
            preview.DayTimes = times;
            ResolveNightPrayerPreview(preview, IsCurrentPopup, () => ApplyPrayerPreviewToPopup(preview));
        });

        bool IsCurrentPopup() => IsPrayerPopupOpen(requestId) && !IsPrayerPreviewEnabled;
    }

    private bool IsPrayerPopupOpen(int requestId)
    {
        return requestId == nightPopupRequestId &&
            manualBroadcastStartPopup != null &&
            manualBroadcastStartPopup.activeInHierarchy &&
            !isBroadcastStartingOrActive;
    }

    private IEnumerator WaitForTestPrayerPreview(int requestId)
    {
        PrayerPreview preview = GetOrLoadTestPrayerPreview();

        while (IsPrayerPopupOpen(requestId) && IsCurrentTestPrayerPreview(preview))
        {
            if (preview.Ready)
            {
                if (preview.DayTimes != null)
                    ApplyPrayerPreviewToPopup(preview);
                yield break;
            }

            yield return null;
        }
    }

    private void ApplyPrayerPreviewToPopup(PrayerPreview preview)
    {
        nightPlanPreview = preview;
        string prayer = preview.CurrentPrayer;
        if (!string.IsNullOrWhiteSpace(prayer))
        {
            detectedManualPrayerName = prayer;
            detectedPrayerScheduleDate = preview.NightPrayerKey != null
                ? preview.NightDate : preview.Now.Date;
            detectedNightPrayerKey = preview.NightPrayerKey;
            ShowDetectedPrayerConfirmation();
            UpdateManualPopupMicrophoneState();
            return;
        }

        if (!preview.NightDate.HasValue || !string.IsNullOrWhiteSpace(detectedManualPrayerName))
            return;

        manualNightScheduleDate = preview.NightDate;
        if (taraweehOption != null)
            taraweehOption.SetActive(preview.Taraweeh.HasValue);
        if (qiyamOption != null)
            qiyamOption.SetActive(preview.Qiyam.HasValue);
    }

    public void OpenManualBroadcastStartPopup()
    {
        if (isBroadcastStartingOrActive)
        {
            Debug.LogWarning(
                "A broadcast is already starting or active."
            );

            return;
        }

        if (manualBroadcastStartPopup == null)
        {
            Debug.LogError(
                "Manual Broadcast Start Popup is not assigned."
            );

            return;
        }

        if (prayerTimesManager == null)
        {
            prayerTimesManager =
                PrayerTimesManager.Instance;
        }

        detectedManualPrayerName = "";
        detectedPrayerScheduleDate = null;

        bool prayerDetected =
            !RamadanEvaluationClock.IsEnabled &&
            !RamadanEvaluationClock.HasTestTime &&
            prayerTimesManager != null &&
            prayerTimesManager.TryGetCurrentPrayer(
                out detectedManualPrayerName,
                out DateTime detectedPrayerTime
            );
        if (prayerDetected)
        {
            ShowDetectedPrayerConfirmation();
        }
        else
        {
            ShowManualBroadcastOptions();
        }


        manualBroadcastStartPopup.SetActive(true);

        // Immediately update the microphone warning and
        // confirmation button without waiting for the next check.
        UpdateManualPopupMicrophoneState();
        DetectNightPrayerForPopup();

    }

    /// <summary>
    /// Shows a confirmation for the scheduled prayer
    /// detected automatically by the system.
    /// </summary>
    private void ShowDetectedPrayerConfirmation()
    {

        if (taraweehOption != null)
            taraweehOption.SetActive(false);

        if (qiyamOption != null)
            qiyamOption.SetActive(false);
        ResetManualBroadcastSelection();

        if (manualPopupTitleText != null)
        {
            manualPopupTitleText.text =
                "تأكيد بدء البث";
        }

        if (manualPopupMessageText != null)
        {
            manualPopupMessageText.text =
                "تم التعرّف على الصلاة الحالية:\n"
                + "صلاة "
                + detectedManualPrayerName
                + "\n\nهل تريد بدء البث؟";
        }
        if (confirmManualStartButton != null)
        {
            confirmManualStartButton.gameObject.SetActive(true);

            // The microphone validation method decides
            // whether the button can be pressed.
            confirmManualStartButton.interactable = false;
        }
        // Detected-prayer confirmation excludes the alternative-prayer and rehearsal choices.
        if (testBroadcastButton != null)
        {
            testBroadcastButton.gameObject.SetActive(false);
        }

        if (cancelManualStartButton != null)
        {
            cancelManualStartButton.gameObject.SetActive(true);
        }
    }

    /// <summary>
    /// Clears the temporary manual selection and hides both checkmarks.
    /// </summary>
    private void ResetManualBroadcastSelection()
    {
        selectedManualBroadcastType =
            ManualBroadcastType.None;

        UpdateManualBroadcastCheckmarks();

        if (confirmManualStartButton != null)
        {
            confirmManualStartButton.interactable = false;
        }
    }

    /// <summary>
    /// Shows special manual broadcast options when the current
    /// time is outside a scheduled prayer.
    /// </summary>
    private void ShowManualBroadcastOptions()
    {
        detectedManualPrayerName = "";

        ResetManualBroadcastSelection();

        if (manualPopupTitleText != null)




        {
            manualPopupTitleText.text =
                "اختيار نوع البث";
        }

        if (manualPopupMessageText != null)
        {
            manualPopupMessageText.text =
                "ليس الآن وقت إحدى الصلوات الخمس.\n"
                + "اختر نوع البث للمتابعة.";
        }

        // The manual-choice screen exposes the alternative-prayer and rehearsal paths separately.
        if (testBroadcastButton != null)
        {
            testBroadcastButton.gameObject.SetActive(true);
        }

        if (confirmManualStartButton != null)
        {
            confirmManualStartButton.gameObject.SetActive(true);
            confirmManualStartButton.interactable = false;
        }

        if (cancelManualStartButton != null)
        {
            cancelManualStartButton.gameObject.SetActive(true);
        }
    }

    /// <summary>
    /// Confirms either the detected scheduled prayer
    /// or the manual type selected by the Imam.
    /// </summary>
    /// <summary>
    /// Confirms either the detected scheduled prayer
    /// or the manual type selected by the Imam.
    /// The popup remains open until the microphone is connected.
    /// </summary>
    /// <remarks>
    /// Commits the selected manual option into the existing startup path. Test selection and scheduled
    /// prayer identity/date have different context requirements; selection labels are not backend
    /// authorization or inferred prayer structure.
    /// </remarks>
    private void ConfirmDetectedPrayerBroadcast()
    {
        // Safety check in case the microphone was disconnected
        // immediately before the button press.
        if (!IsManualMicrophoneConnected())
        {
            UpdateManualPopupMicrophoneState();

            Debug.LogWarning(
                "Manual broadcast confirmation blocked because the microphone is disconnected."
            );

            return;
        }

        // A scheduled prayer was detected by the system.
        if (!string.IsNullOrWhiteSpace(
            detectedManualPrayerName))
        {
            Debug.Log(
                "Manual scheduled prayer confirmed: "
                + detectedManualPrayerName
            );

            activeManualBroadcastType =
                ManualBroadcastType.None;

            // Do not close the popup before verifying
            // that the broadcast actually started.
            if (detectedPrayerScheduleDate.HasValue &&
                (detectedNightPrayerKey != null || IsPrayerPreviewEnabled))
            {
                StartBroadcastInternal(
                    requireScheduledPrayerTime: false,
                    isAutomaticAttempt: false,
                    selectedPrayerName: detectedManualPrayerName,
                    selectedScheduleDate: detectedPrayerScheduleDate,
                    selectedPlan: GetPreviewPlan(detectedManualPrayerName, detectedPrayerScheduleDate));
            }
            else
            {
                StartBroadcast();
            }

            if (isBroadcastStartingOrActive)
            {
                CloseManualBroadcastPopup();
            }

            return;
        }

        // Outside a scheduled prayer, the Imam
        // must select a manual broadcast type.
        if (selectedManualBroadcastType ==
            ManualBroadcastType.None)
        {
            Debug.LogWarning(
                "No manual broadcast type was selected."
            );

            UpdateManualPopupMicrophoneState();
            return;
        }

        activeManualBroadcastType =
            selectedManualBroadcastType;

        Debug.Log(
            "Manual broadcast confirmed: "
            + activeManualBroadcastType
        );

        bool isNightSelection = selectedManualBroadcastType == ManualBroadcastType.Taraweeh ||
            selectedManualBroadcastType == ManualBroadcastType.Qiyam;
        if (isNightSelection && !manualNightScheduleDate.HasValue)
            return;

        string selectedPrayer = null;
        if (isNightSelection)
            selectedPrayer = selectedManualBroadcastType == ManualBroadcastType.Taraweeh
                ? "التراويح" : "القيام";

        StartBroadcastInternal(
            requireScheduledPrayerTime: false,
            isAutomaticAttempt: false,
            selectedPrayerName: selectedPrayer,
            selectedScheduleDate: isNightSelection ? manualNightScheduleDate : null,
            selectedPlan: GetPreviewPlan(selectedPrayer, manualNightScheduleDate)
        );

        if (isBroadcastStartingOrActive)
        {
            CloseManualBroadcastPopup();
        }
    }

    public void SelectTaraweehBroadcast()
    {
        SelectManualNightPrayer(ManualBroadcastType.Taraweeh, taraweehOption);
    }

    public void SelectQiyamBroadcast()
    {
        SelectManualNightPrayer(ManualBroadcastType.Qiyam, qiyamOption);
    }

    private void SelectManualNightPrayer(ManualBroadcastType type, GameObject option)
    {
        if (!manualNightScheduleDate.HasValue || option == null || !option.activeInHierarchy)
            return;

        SelectManualBroadcast(type);
    }

    private void SelectTestBroadcast()
    {
        SelectManualBroadcast(ManualBroadcastType.Test);
    }

    private void SelectManualBroadcast(ManualBroadcastType type)
    {
        selectedManualBroadcastType = type;
        UpdateManualBroadcastCheckmarks();

        if (confirmManualStartButton != null)
            confirmManualStartButton.gameObject.SetActive(true);

        UpdateManualPopupMicrophoneState();
    }

    private void UpdateManualBroadcastCheckmarks()
    {
        if (testBroadcastCheckmark != null)
            testBroadcastCheckmark.SetActive(selectedManualBroadcastType == ManualBroadcastType.Test);
        if (taraweehCheckmark != null)
            taraweehCheckmark.SetActive(selectedManualBroadcastType == ManualBroadcastType.Taraweeh);
        if (qiyamCheckmark != null)
            qiyamCheckmark.SetActive(selectedManualBroadcastType == ManualBroadcastType.Qiyam);
    }

    /// <summary>
    /// Closes the manual popup and clears its temporary state.
    /// </summary>
    public void CloseManualBroadcastPopup()
    {
        if (manualBroadcastStartPopup != null)
        {
            manualBroadcastStartPopup.SetActive(false);
        }

        if (manualMicErrorText != null)
        {
            manualMicErrorText.gameObject.SetActive(false);
        }
        detectedManualPrayerName = "";

        ResetManualBroadcastSelection();
    }

    /// <summary>
    /// Starts a scheduled prayer broadcast.
    /// </summary>
    public void StartBroadcast()
    {
        StartBroadcastInternal(
            requireScheduledPrayerTime: true,
            isAutomaticAttempt: false
        );
    }

    /// <summary>
    /// Starts from the caller's selected prayer and owning schedule date.
    /// No selection is retained for a later Start click or another session.
    /// </summary>
    /// <remarks>
    /// Accepts an explicitly selected prayer and owning schedule date from existing UI callers.
    /// Validation precedes the common startup path; accepting the request does not mean server
    /// registration or microphone startup has completed.
    /// </remarks>
    public bool TryStartSelectedPrayerBroadcast(string sessionPrayerName, DateTime sessionGregorianDate,
        out string error, string requestedStructureMode = "PLANNED", bool intentionallyUnspecifiedStructure = false)
    {
        if (!TryValidateBroadcastPrayerSelection(sessionPrayerName, sessionGregorianDate,
            requestedStructureMode, intentionallyUnspecifiedStructure, out error)) return false;
        if (isBroadcastStartingOrActive || isBroadcastStopping || shutdownCleanupRequired || sceneExitInProgress)
        { error = "Another broadcast is starting, active or stopping."; return false; }
        if (imamAudioCapture == null || !imamAudioCapture.UnifiedRC1PrayerContextEnabled)
        { error = "Authenticated Prayer Context initialization is required for a selected prayer."; return false; }
        int previousGeneration = broadcastStartupGeneration;
        StartBroadcastInternal(requireScheduledPrayerTime: false, isAutomaticAttempt: false,
            selectedPrayerName: sessionPrayerName, selectedScheduleDate: sessionGregorianDate.Date,
            requestedStructureMode: requestedStructureMode, intentionallyUnspecifiedStructure: intentionallyUnspecifiedStructure);
        if (broadcastStartupGeneration == previousGeneration || !isBroadcastStartingOrActive)
        { error = "Broadcast startup prerequisites were not met; selection was not queued."; return false; }
        error = null;
        return true;
    }

    /// <summary>
    /// Starts the shared audio and database broadcast flow.
    /// All manual and automatic paths use this one method.
    /// </summary>
    /// <remarks>
    /// Validates the requested scheduled or manual start and records its generation, canonical identity
    /// and owning date before launching asynchronous preparation. Reentrant start, stop and scene-exit
    /// work is rejected. The method orchestrates existing gates rather than authorizing publication
    /// from a database flag.
    /// </remarks>
    private void StartBroadcastInternal(
       bool requireScheduledPrayerTime,
       bool isAutomaticAttempt,
       string automaticPrayerKey = "",
       string automaticPrayerName = "",
       string selectedPrayerName = null,
       DateTime? selectedScheduleDate = null,
       string requestedStructureMode = "PLANNED",
       bool intentionallyUnspecifiedStructure = false,
       ImamScheduleDataManager.PrayerRecord selectedPlan = null)
    {
        if (awaitingPrayerPerformedAnswer)
            return;

        // Do not allocate another broadcast until the previous startup or shutdown has fully resolved.
        if (!IsBroadcastShutdownComplete || sceneExitInProgress)
        {
            Debug.LogWarning(
                "Cannot start broadcast while another broadcast is starting, active or stopping."
            );
            return;
        }

        // Automatic scheduled starts retain the prayer-time gate; explicit alternative modes use their own entry path.
        if (requireScheduledPrayerTime && !IsPrayerTimeAllowed())
        {
            ShowPrayerTimeWarningPopup();
            Debug.LogWarning(
                "Cannot start scheduled broadcast outside the allowed prayer period."
            );
            return;
        }

        if (audioDetector == null)
        {
            Debug.LogError(
                "AndroidExternalAudioDetector is not assigned in ImamBroadcastSessionManager."
            );
            return;
        }

        if (!audioDetector.IsExternalAudioConnected())
        {
            if (isAutomaticAttempt)
            {
                BeginAutomaticMicrophoneWaiting(
                    automaticPrayerKey,
                    automaticPrayerName
                );
            }
            else
            {
                bool manualPopupIsOpen =
                    manualBroadcastStartPopup != null &&
                    manualBroadcastStartPopup.activeInHierarchy;

                if (manualPopupIsOpen)
                {
                    UpdateManualPopupMicrophoneState();
                }
                else
                {
                    audioDetector.ShowManualMicPopup(
                        "الرجاء توصيل الميكروفون بالجوال"
                    );
                }
            }

            Debug.LogWarning(
                "Cannot start broadcast because the external microphone is disconnected."
            );
            return;
        }

        if (imamAudioCapture == null)
        {
            Debug.LogError(
                "ImamAudioCapture is not assigned in ImamBroadcastSessionManager."
            );
            return;
        }

        // Check the optional Azure dependency *before* activating a session.
        if (useAzureSTT && !imamAudioCapture.ServerAzurePrayerEnabled && imamSTT == null)
        {
            Debug.LogError(
                "Azure STT is enabled, but ImamSTT is not assigned."
            );
            return;
        }

        if (selectedPrayerName != null)
            activeBroadcastDisplayName = selectedPrayerName;
        else
            CaptureActiveBroadcastDisplayName(isAutomaticAttempt, automaticPrayerName);

        // Freeze prayer identity and date for this attempt; popup changes cannot retarget it.
        rc1TestMode = selectedPrayerName == null && !isAutomaticAttempt && activeManualBroadcastType == ManualBroadcastType.Test;
        rc1StructureMode = rc1TestMode ? "OPEN_ENDED" : requestedStructureMode;
        rc1UnspecifiedStructureIntent = rc1TestMode || intentionallyUnspecifiedStructure;
        rc1PrayerName = rc1TestMode ? "UNSPECIFIED_PRAYER" :
            selectedPrayerName ?? (isAutomaticAttempt ? automaticPrayerName : detectedManualPrayerName);
        rc1PrayerDate = selectedScheduleDate.HasValue ? selectedScheduleDate.Value.Date : DateTime.Now.Date;
        if (selectedPrayerName == null && isAutomaticAttempt && DateTime.TryParseExact(
            automaticPrayerKey.Substring(Math.Min(automaticPrayerKey.Length, automaticPrayerName.Length + 1)),
            "yyyy-MM-dd_HH-mm", System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out DateTime automaticDate))
            rc1PrayerDate = automaticDate.Date;
        if (selectedPrayerName == null && !isAutomaticAttempt && !rc1TestMode &&
            prayerTimesManager != null && prayerTimesManager.TryGetCurrentPrayer(out string currentPrayer, out DateTime currentPrayerDate))
        {
            if (string.IsNullOrWhiteSpace(rc1PrayerName)) rc1PrayerName = currentPrayer;
            if (rc1PrayerName == currentPrayer) rc1PrayerDate = currentPrayerDate.Date;
        }
        rc1SelectedPlan = selectedPlan;
        if (imamAudioCapture.UnifiedRC1PrayerContextEnabled && !rc1TestMode)
        {
            // Detection/UI use Arabic names; Scheduling and RC1 require canonical keys.
            // Convert only after the original name has resolved the session date/key.
            string detectedPrayerName = rc1PrayerName;
            rc1PrayerName = CanonicalPrayerContextName(detectedPrayerName);
            if (rc1PrayerName == null)
            {
                Debug.LogError("[PrayerContext] Unsupported detected prayer identity: '" + detectedPrayerName +
                    "'. Cannot load Scheduling context; no schedule will be invented.");
                return;
            }
            if (selectedPrayerName == null && (rc1PrayerName == "Taraweeh" || rc1PrayerName == "Qiyam"))
            {
                Debug.LogError("[PrayerContext] Night prayer requires an explicitly selected owning schedule date.");
                return;
            }
        }
        automaticStartupPrayerKey = isAutomaticAttempt ? automaticPrayerKey : null;
        automaticStartupPrayerName = automaticPrayerName;
        TrackManualBroadcastBeforeIqama(isAutomaticAttempt);

        broadcastStartupGeneration++;
        isBroadcastStartingOrActive = true;
        broadcastDatabaseStartSucceeded = false;
        UpdateBroadcastScheduleCard();
        activatedBroadcastSessionId = "";

        if (startButton != null) startButton.SetActive(false);
        if (stopButton != null) stopButton.SetActive(true);

        if (GlobalUIManager.Instance != null)
        {
            GlobalUIManager.Instance.ShowLoading("جاري بدء البث...");
        }

        StartCoroutine(StartBroadcastAfterMicrophonePermission(broadcastStartupGeneration));
    }

    // Preflight only: no server preparation, database activation or publication exists yet.
    private bool awaitingMicrophonePermission;
    private bool microphonePermissionApplicationPaused;

    private void OnApplicationPause(bool paused)
    {
        // Android dialogs can change focus without backgrounding the Activity.
        // Track actual pause only; this does not change active-broadcast interruption handling.
        microphonePermissionApplicationPaused = paused;
    }

    private IEnumerator StartBroadcastAfterMicrophonePermission(int generation)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone))
        {
            awaitingMicrophonePermission = true;
            // Native callbacks may arrive independently of the coroutine/permission query.
            int result = 0; // pending, granted, denied, dismissed, request failed
            bool granted = false;
            float started = Time.realtimeSinceStartup;
            var callbacks = new UnityEngine.Android.PermissionCallbacks();
            Action<string> allow = permission =>
            {
                if (permission == UnityEngine.Android.Permission.Microphone)
                    System.Threading.Interlocked.Exchange(ref result, 1);
            };
            Action<string> deny = permission =>
            {
                if (permission == UnityEngine.Android.Permission.Microphone)
                    System.Threading.Interlocked.CompareExchange(ref result, 2, 0);
            };
            Action<string> dismiss = permission =>
            {
                if (permission == UnityEngine.Android.Permission.Microphone)
                    System.Threading.Interlocked.CompareExchange(ref result, 3, 0);
            };
            callbacks.PermissionGranted += allow;
            callbacks.PermissionDenied += deny;
            callbacks.PermissionRequestDismissed += dismiss;
            Debug.Log("[Broadcast Permission] Requesting microphone access before backend preparation.");
            try
            {
                try
                {
                    UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone, callbacks);
                }
                catch (Exception exception)
                {
                    System.Threading.Interlocked.CompareExchange(ref result, 4, 0);
                    Debug.LogWarning("[Broadcast Permission] Request failed: " + exception.GetType().Name);
                }
                float pendingWait = 0f;
                // Stop waiting if this startup generation is cancelled or replaced while the native dialog is open.
                while (IsCurrentBroadcastStartup(generation))
                {
                    int observed = System.Threading.Volatile.Read(ref result);
                    // Either source can establish authorization. A missing callback must not veto
                    // an OS grant, and a lagging query must not veto an explicit Allow callback.
                    granted = observed == 1 || UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone);
                    // Do not exhaust the foreground wait budget while Android has paused the application.
                    if (!microphonePermissionApplicationPaused)
                    {
                        if (granted || observed != 0 || pendingWait >= 120f) break;
                        pendingWait += Time.unscaledDeltaTime;
                    }
                    yield return null;
                }
            }
            finally
            {
                // Detach native callbacks even on cancellation so they cannot complete a later startup.
                callbacks.PermissionGranted -= allow;
                callbacks.PermissionDenied -= deny;
                callbacks.PermissionRequestDismissed -= dismiss;
                if (generation == broadcastStartupGeneration) awaitingMicrophonePermission = false;
            }
            if (!IsCurrentBroadcastStartup(generation)) yield break;
            int resolved = System.Threading.Volatile.Read(ref result);
            granted = granted || resolved == 1 || UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone);
            Debug.Log("[Broadcast Permission] Result=" + resolved + " authorized=" + granted +
                " elapsedSeconds=" + (Time.realtimeSinceStartup - started).ToString("F1"));
            if (!granted)
            {
                RestoreStartUIAfterFailedStart();
                GlobalUIManager.Instance?.ShowTransientWarning(resolved == 2
                    ? "يلزم السماح بالوصول إلى الميكروفون لبدء البث. اسمح به ثم حاول مجدداً."
                    : "تعذر إكمال طلب إذن الميكروفون. يرجى المحاولة مجدداً.");
                yield break;
            }
        }
#endif
        if (!IsCurrentBroadcastStartup(generation)) yield break;
        Debug.Log("[Broadcast Permission] Gate passed; entering existing account and server preparation.");
        yield return StartCoroutine(StartBroadcastAfterAccountCheck(generation));
    }

    // Check before server preparation/reset, then check again immediately before database insertion.
    private IEnumerator StartBroadcastAfterAccountCheck(int generation)
    {
        bool available = false;
        string warning = null;
        broadcastStartRequestInProgress = true;
        try { yield return CheckAccountBroadcastAvailability((ok, message) => { available = ok; warning = message; }); }
        finally { broadcastStartRequestInProgress = false; }
        if (!IsCurrentBroadcastStartup(generation)) yield break;
        if (!available)
        {
            RestoreStartUIAfterFailedStart();
            GlobalUIManager.Instance?.ShowTransientWarning(warning);
            yield break;
        }
        imamAudioCapture.PrepareServerConnection();
        yield return StartCoroutine(StartBroadcastAfterFastConformerReady(generation));
    }

    /// <summary>
    /// Orders readiness and side effects: HTTP session preparation, capability check, database
    /// activation, exact publication registration, context/PCM acknowledgement, then microphone
    /// capture. Each asynchronous boundary rechecks the startup generation; failures use existing
    /// verified shutdown after activation, or UI restoration before activation. Preparation does not open the prayer PCM socket; context
    /// initialization does that later.
    /// </summary>
    private IEnumerator StartBroadcastAfterFastConformerReady(int generation)
    {
        float waitStart = Time.realtimeSinceStartup;

        while (IsCurrentBroadcastStartup(generation) && !imamAudioCapture.IsServerReady)
        {
            if (imamAudioCapture.ServerPreparationFailed)
            {
                Debug.LogError(
                    "[ImamBroadcastSessionManager] FastConformer not ready: " +
                    imamAudioCapture.ServerPreparationError
                );
                RestoreStartUIAfterFailedStart();
                yield break;
            }

            if (Time.realtimeSinceStartup - waitStart >= fastConformerStartupTimeoutSeconds)
            {
                Debug.LogError("[ImamBroadcastSessionManager] Timed out waiting for FastConformer readiness.");
                RestoreStartUIAfterFailedStart();
                yield break;
            }

            yield return null;
        }

        if (!IsCurrentBroadcastStartup(generation)) yield break;

        // Gate 1 passed: HTTP reset/preparation succeeded with the microphone off.
        // Authenticated prayer PCM connects later, during context initialization;
        // database activation and exact publication checks remain separate gates.
        Debug.Log("<color=#00C853>✅ [Broadcast Start Gate]</color> FastConformer server is ready. Activating broadcast session before microphone.");

        // Verify the backend prayer contract before creating the broadcast row or starting microphone capture.
        if (imamAudioCapture.UnifiedRC1PrayerContextEnabled)
        {
            bool compatible = false; string reason = null;
            yield return StartCoroutine(imamAudioCapture.VerifyUnifiedRC1Capabilities((ok, error) => { compatible = ok; reason = error; }));
            if (!IsCurrentBroadcastStartup(generation)) yield break;
            if (!compatible)
            { Debug.LogError("[PrayerContext] " + reason); RestoreStartUIAfterFailedStart(); yield break; }
        }
        if (automaticStartupPrayerKey != null && !IsCurrentAutomaticPrayer(automaticStartupPrayerKey, automaticStartupPrayerName))
        {
            RestoreStartUIAfterFailedStart();
            yield break;
        }
        yield return StartCoroutine(StartBroadcastCoroutine());

        if (!IsCurrentBroadcastStartup(generation) || !broadcastDatabaseStartSucceeded)
        {
            yield break;
        }

        // Register publication against the exact activated row before sending its prayer context.
        yield return StartCoroutine(imamAudioCapture.RegisterServerQuranPublishing(mosqueId, activatedBroadcastSessionId));
        if (!IsCurrentBroadcastStartup(generation)) yield break;
        if (imamAudioCapture.UnifiedRC1PrayerContextEnabled)
        {
            // A rejected prayer context terminates this startup rather than capturing audio with guessed structure.
            bool contextOk = false; string contextError = null;
            yield return StartCoroutine(PrepareBroadcastPrayerContext(generation, (ok, error) => { contextOk = ok; contextError = error; }));
            if (!IsCurrentBroadcastStartup(generation)) yield break;
            if (!contextOk)
            {
                Debug.LogError("[PrayerContext] " + contextError);
                StopBroadcast();
                yield break;
            }
        }

        Debug.Log("<color=#00C853>✅ [Broadcast Start Gate]</color> Broadcast session is active. Starting microphone.");

        if (!imamAudioCapture.TryStartCapture())
        {
            Debug.LogError("[ImamBroadcastSessionManager] Microphone capture could not start after all start gates passed.");
            StopBroadcast();
            yield break;
        }

        // Keep the loading screen visible until Unity confirms the microphone is live.
        float micWaitStart = Time.realtimeSinceStartup;
        while (
            IsCurrentBroadcastStartup(generation) &&
            !imamAudioCapture.IsRecording &&
            imamAudioCapture.IsStarting &&
            Time.realtimeSinceStartup - micWaitStart < 6f
        )
        {
            yield return null;
        }

        if (!IsCurrentBroadcastStartup(generation))
        {
            yield break;
        }

        if (!imamAudioCapture.IsRecording)
        {
            Debug.LogError("[ImamBroadcastSessionManager] Microphone did not become live after the broadcast session became active.");
            StopBroadcast();
            yield break;
        }

        Debug.Log("<color=#00C853>✅ [Broadcast Start Gate]</color> Microphone is live and ASR sender is ready.");

        if (useAzureSTT && !imamAudioCapture.ServerAzurePrayerEnabled && imamSTT != null)
        {
            imamSTT.StartListening();
        }

        if (GlobalUIManager.Instance != null) GlobalUIManager.Instance.HideLoading();
        Debug.Log("<color=#00C853>✅ [Broadcast Fully Ready]</color> ASR ready + broadcast session active + microphone live.");
    }

    /// <summary>
    /// Restores pre-activation failures immediately. Once activation may exist, verified shutdown
    /// owns cleanup and keeps Start blocked until the original remote session is inactive.
    /// </summary>
    private void RestoreStartUIAfterFailedStart()
    {
        if (activationMayExist || shutdownCleanupRequired || isBroadcastStopping || broadcastStartRequestInProgress)
        {
            StopBroadcast();
            return;
        }
        broadcastStartupGeneration++;
        isBroadcastStartingOrActive = false;
        activeBroadcastDisplayName = "";
        broadcastDatabaseStartSucceeded = false;

        UpdateBroadcastScheduleCard();

        if (useAzureSTT && imamSTT != null)
        {
            imamSTT.StopListening();
        }

        // Stop even if capture is still starting; the actual capture
        // component is responsible for making StopCapture safe.
        if (imamAudioCapture != null)
        {
            imamAudioCapture.StopCapture();
        }

        if (startButton != null) startButton.SetActive(true);
        if (stopButton != null) stopButton.SetActive(false);

        if (GlobalUIManager.Instance != null)
        {
            GlobalUIManager.Instance.HideLoading();
        }
    }

    [Serializable]
    private class BroadcastSessionRecord
    {
        public long id;
    }

    private void RecordActivatedBroadcastId(string response)
    {
        try
        {
            BroadcastSessionRecord[] records = JsonHelper.FromJson<BroadcastSessionRecord>(response);
            if (records != null && records.Length == 1 && records[0].id > 0)
            {
                string returnedId = records[0].id.ToString(System.Globalization.CultureInfo.InvariantCulture);
                if (string.IsNullOrEmpty(activatedBroadcastSessionId) || activatedBroadcastSessionId == returnedId)
                    activatedBroadcastSessionId = returnedId;
                else
                    Debug.LogError("[QuranSession] Activation returned a different identity; retaining the requested ID.");
            }
            else
                Debug.LogWarning("[QuranSession] Database activation identity unconfirmed; retaining any known exact ID for cleanup.");
        }
        catch (Exception)
        {
            Debug.LogWarning("[QuranSession] Activation response invalid; retaining any known exact ID for cleanup.");
        }
    }


    /// <summary>
    /// Rejects an existing active broadcast anywhere in this Imam account before sending any write.
    /// Each accepted attempt inserts its own row; historical rows are never claimed or reactivated.
    /// The read/insert pair is not an atomic account lock: database uniqueness is required for that.
    /// </summary>
    private IEnumerator StartBroadcastCoroutine()
    {
        broadcastStartRequestInProgress = true;
        int generation = broadcastStartupGeneration;
        try
        {
            bool available = false;
            string warning = null;
            yield return CheckAccountBroadcastAvailability((ok, message) => { available = ok; warning = message; });
            // A completed account check is usable only by the startup generation that requested it.
            if (generation != broadcastStartupGeneration || !isBroadcastStartingOrActive) yield break;
            if (!available)
            {
                // This attempt has not activated or adopted any row. Never stop the other device.
                broadcastDatabaseStartSucceeded = false;
                broadcastStartRequestInProgress = false;
                if (!isBroadcastStopping)
                {
                    RestoreStartUIAfterFailedStart();
                    GlobalUIManager.Instance?.ShowTransientWarning(warning);
                }
                Debug.LogWarning("[Broadcast Start] Account active-session check rejected Start; no database write sent.");
                yield break;
            }
            if (generation != broadcastStartupGeneration || !isBroadcastStartingOrActive) yield break;
            yield return StartCoroutine(CreateNewBroadcastSession());
        }
        finally { broadcastStartRequestInProgress = false; }
    }

    private IEnumerator CheckAccountBroadcastAvailability(Action<bool, string> completed)
    {
        bool available = false;
        string warning = "تعذّر التحقق من حالة البث. حاولي مرة أخرى.";
        if (!string.IsNullOrEmpty(imamId) && !string.IsNullOrEmpty(mosqueId))
        {
            string checkUrl = url + "?imam_id=eq." + UnityWebRequest.EscapeURL(imamId) +
                "&status=eq.active&select=id,imam_id,status&limit=1";
            using (var request = UnityWebRequest.Get(checkUrl))
            {
                SetShutdownHeaders(request);
                yield return request.SendWebRequest();
                if (request.result == UnityWebRequest.Result.Success)
                {
                    try
                    {
                        var rows = Newtonsoft.Json.Linq.JArray.Parse(request.downloadHandler.text);
                        available = rows.Count == 0;
                        if (rows.Count == 1 && rows[0] is Newtonsoft.Json.Linq.JObject row &&
                            MatchesIdentity(row["imam_id"], imamId) &&
                            row["status"]?.Type == Newtonsoft.Json.Linq.JTokenType.String &&
                            (string)row["status"] == "active" && row["id"] != null)
                            warning = "توجد جلسة بث نشطة لهذا الحساب. أوقف البث السابق قبل بدء بث جديد.";
                    }
                    catch (Newtonsoft.Json.JsonException) { /* Ambiguous reads reject Start. */ }
                    catch (ArgumentException) { /* Missing data is not permission to start. */ }
                }
            }
        }
        completed(available, warning);
    }

    private IEnumerator CreateNewBroadcastSession()
    {
        string json =
            "{"
            + "\"mosque_id\":\"" + mosqueId + "\","
            + "\"imam_id\":\"" + imamId + "\","
            + "\"status\":\"active\""
            + "}";

        UnityWebRequest request =
            new UnityWebRequest(
                url,
                "POST"
            );

        byte[] bodyRaw =
            System.Text.Encoding.UTF8.GetBytes(
                json
            );

        request.uploadHandler =
            new UploadHandlerRaw(bodyRaw);

        request.downloadHandler =
            new DownloadHandlerBuffer();

        request.SetRequestHeader(
            "Content-Type",
            "application/json"
        );

        request.SetRequestHeader(
            "apikey",
            apiKey
        );

        request.SetRequestHeader(
            "Authorization",
            "Bearer " + apiKey
        );

        request.SetRequestHeader(
            "Prefer",
            "return=representation"
        );

        request.timeout = 10;
        activationMayExist = true; // Retain unresolved creation if the response is lost.
        yield return request.SendWebRequest();

        if (request.result ==
            UnityWebRequest.Result.Success)
        {
            broadcastDatabaseStartSucceeded = true;
            RecordActivatedBroadcastId(request.downloadHandler.text);
            Debug.Log(
                "New Broadcast Session Created!"
            );

            Debug.Log(
                request.downloadHandler.text
            );
        }
        else
        {
            broadcastDatabaseStartSucceeded = false;
            if (GlobalUIManager.Instance != null)
            {
                GlobalUIManager.Instance.HideLoading();
            }

            Debug.LogError(
                "Create Broadcast Session Error: "
                + request.error
            );

            Debug.LogError(
                request.downloadHandler.text
            );

            if (!isBroadcastStopping) RestoreStartUIAfterFailedStart();
        }
    }
    /// <summary>
    /// Stops acquisition once, then verifies publication and exact database teardown. The existing Stop
    /// control retries unresolved cleanup; Start is restored only after both remote checks succeed.
    /// </summary>
    public void StopBroadcast()
    {
        // Cancel a pending permission-only start without attempting to stop a broadcast that was never activated.
        if (awaitingMicrophonePermission)
        {
            awaitingMicrophonePermission = false;
            RestoreStartUIAfterFailedStart();
            return;
        }
        if (isBroadcastStopping || (!isBroadcastStartingOrActive && !shutdownCleanupRequired))
        {
            return;
        }

        bool retry = shutdownCleanupRequired;
        // A previous attempt's read cannot authorize this attempt, even if only publication failed.
        shutdownDatabaseConfirmed = false;
        if (!retry)
        {
            shutdownMosqueId = mosqueId;
            shutdownImamId = imamId;
            shutdownBroadcastId = activatedBroadcastSessionId;
            shutdownCapture = imamAudioCapture;
            shutdownAudioHandled = false;
            shutdownCaptureStopped = false;
            shutdownPublicationConfirmed = false;
            shutdownDatabaseConfirmed = false;
            shutdownDeleteAttempted = false;
        }
        // Preserve the old identity until verified cleanup; a retry cannot become a new broadcast.
        shutdownCleanupRequired = true;
        // Invalidate outstanding startup callbacks before beginning asynchronous shutdown.
        broadcastStartupGeneration++;
        isBroadcastStopping = true;
        isBroadcastStartingOrActive = false;
        activeBroadcastDisplayName = "";
        activeManualBroadcastType = ManualBroadcastType.None;
        selectedManualBroadcastType = ManualBroadcastType.None;

        UpdateBroadcastScheduleCard();

        if (startButton != null) startButton.SetActive(false);
        if (stopButton != null) stopButton.SetActive(true);
        if (GlobalUIManager.Instance != null)
        {
            GlobalUIManager.Instance.HideNoInternet();
            GlobalUIManager.Instance.AcquireLoading(this);
            GlobalUIManager.Instance.ShowLoading("جاري إيقاف البث...");
        }

        try
        {
            if (!retry && useAzureSTT && imamSTT != null) imamSTT.StopListening();
            // Stop acquisition once; only an acquisition failure requires repeating this step.
            if (!shutdownCaptureStopped && shutdownCapture != null)
            {
                shutdownCapture.StopCapture(deferPublicationStop: true);
                shutdownCaptureStopped = !shutdownCapture.IsRecording && !shutdownCapture.IsStarting;
            }
        }
        catch (Exception exception)
        {
            // Still run bounded remote cleanup and release loading, but do not permit another Start.
            Debug.LogError("[Broadcast Stop] Capture stop unconfirmed: " + exception.GetType().Name);
        }

        // Final callbacks must be published while the session is still active.
        shutdownAttempt = StartCoroutine(RunShutdownAttempt(broadcastStartupGeneration));
        Debug.Log("Broadcast stop requested");
    }

    // Scene-exit callers must await this before clearing credentials/destroying
    // Imam objects. Final audio drains before END_BROADCAST and the DB PATCH.
    /// <summary>
    /// Provides the lifecycle completion boundary used by logout and scene-exit callers. Waiting covers
    /// the bounded stop attempt. Callers must check IsBroadcastShutdownComplete before navigating or
    /// clearing credentials; this boundary does not acknowledge delivery to every Worshipper.
    /// </summary>
    public IEnumerator StopBroadcastAndWait()
    {
        if (!sceneExitInProgress)
        {
            sceneExitInProgress = true;
            sceneExitStopPending = true;
            StartCoroutine(StopBroadcastForSceneExit());
        }
        while (sceneExitStopPending) yield return null;
    }

    private IEnumerator StopBroadcastForSceneExit()
    {
        try { yield return StopBroadcastForSceneExitInternal(); }
        finally
        {
            sceneExitStopPending = false;
            if (!IsBroadcastShutdownComplete) sceneExitInProgress = false;
        }
    }

    private IEnumerator StopBroadcastForSceneExitInternal()
    {
        StopBroadcast();
        if (isBroadcastStopping && imamAudioCapture != null)
            yield return imamAudioCapture.WaitForBroadcastAudioDrain(SceneExitDrainTimeoutSeconds);
        // Also shorten a manual drain already in progress when scene exit begins.
        // Allow bounded publication/DB cleanup before credentials disappear.
        float deadline = Time.realtimeSinceStartup + SceneExitDrainTimeoutSeconds + 30f;
        while (isBroadcastStopping && Time.realtimeSinceStartup < deadline) yield return null;
        if (isBroadcastStopping)
            Debug.LogWarning("[QuranSession] Scene exit cleanup unconfirmed; inspect broadcast before restarting.");
    }

    /// <summary>
    /// Uses the retained ImamSTT sending facade for the legacy terminal packet even when client Azure
    /// listening is disabled. Invoking the async sender proves neither transport acknowledgement nor AR
    /// rendering; the receiver verifies an unscoped END against its bound broadcast.
    /// </summary>
    private void SendEndBroadcastToWorshippers()
    {
        ImamSTT broadcaster =
            FindObjectOfType<ImamSTT>();

        if (broadcaster != null)
        {
            BroadcastPacket packet =
                new BroadcastPacket
                {
                    action = "END_BROADCAST",
                    text = "انتهى البث",
                    currentState = "OFFLINE"
                };

            string jsonOutput =
                JsonUtility.ToJson(packet);

            Debug.Log(
                "Trying to send END_BROADCAST: "
                + jsonOutput
            );

            broadcaster.SendToRealtimeBroadcast(
                jsonOutput
            );

            Debug.Log(
                "END_BROADCAST send function called"
            );
        }
        else
        {
            Debug.LogError(
                "ImamSTT not found, cannot send END_BROADCAST"
            );
        }
    }

    [Header("RC1 Prayer Context")]
    [SerializeField] private ImamScheduleDataManager broadcastScheduleDataManager;
    [SerializeField] private float prayerContextLoadTimeoutSeconds = 30f;
    private string rc1PrayerName = "";
    private DateTime rc1PrayerDate;
    private ImamScheduleDataManager.PrayerRecord rc1SelectedPlan;
    private PrayerPreview nightPlanPreview;

    private ImamScheduleDataManager.PrayerRecord GetPreviewPlan(string prayerName, DateTime? date)
    {
        if (!date.HasValue || nightPlanPreview?.NightDate != date.Value.Date) return null;
        switch (CanonicalPrayerContextName(prayerName))
        {
            case "Taraweeh": return nightPlanPreview.TaraweehPlan;
            case "Qiyam": return nightPlanPreview.QiyamPlan;
            default: return null;
        }
    }
    private bool rc1TestMode;
    private string rc1StructureMode = "PLANNED";
    private bool rc1UnspecifiedStructureIntent;
    private int broadcastStartupGeneration;
    private string automaticStartupPrayerKey;
    private string automaticStartupPrayerName;

    /// <summary>
    /// Checks generation and active-start ownership after asynchronous work. A successful response from
    /// an older start must not mutate the current broadcast lifecycle.
    /// </summary>
    private bool IsCurrentBroadcastStartup(int generation)
    {
        return generation == broadcastStartupGeneration && isBroadcastStartingOrActive && !isBroadcastStopping;
    }

    private static string CanonicalPrayerContextName(string prayerName)
    {
        switch (prayerName == null ? null : prayerName.Trim())
        {
            case "الفجر": case "Fajr": return "Fajr";
            case "الظهر": case "Dhuhr": return "Dhuhr";
            case "العصر": case "Asr": return "Asr";
            case "المغرب": case "Maghrib": return "Maghrib";
            case "العشاء": case "Isha": return "Isha";
            case "التراويح": case "Taraweeh": return "Taraweeh";
            case "القيام": case "Qiyam": return "Qiyam";
            default: return null;
        }
    }

    private static bool TryValidateBroadcastPrayerSelection(string prayerName, DateTime owningDate,
        string structureMode, bool unspecifiedIntent, out string error)
    {
        error = null;
        if (string.IsNullOrWhiteSpace(prayerName) || prayerName != CanonicalPrayerContextName(prayerName))
            error = "A canonical selected prayer name is required.";
        else if (structureMode != "PLANNED" && structureMode != "OPEN_ENDED")
            error = "Unknown prayer structure mode.";
        else if (structureMode == "OPEN_ENDED" &&
            ((prayerName != "Taraweeh" && prayerName != "Qiyam") || !unspecifiedIntent))
            error = "OPEN_ENDED requires an explicitly unspecified Taraweeh or Qiyam structure.";
        else if (structureMode == "PLANNED" && unspecifiedIntent)
            error = "Unspecified-structure intent does not agree with PLANNED mode.";
        else
        {
            var calendar = new System.Globalization.UmAlQuraCalendar();
            if (owningDate.Date < calendar.MinSupportedDateTime.Date || owningDate.Date > calendar.MaxSupportedDateTime.Date)
                error = "Owning schedule date is outside the supported calendar range.";
        }
        return error == null;
    }

    private static string GetBroadcastDuaPolicy(Newtonsoft.Json.Linq.JObject context)
    {
        // Night-prayer identity enables contextual Qunoot independently of saved Witr.
        if (context["prayerName"]?.Type != Newtonsoft.Json.Linq.JTokenType.String ||
            ((string)context["prayerName"] != "Qiyam" && (string)context["prayerName"] != "Taraweeh"))
            return "DISABLED";
        return "CONTEXTUAL_POST_RUKU_EXPLICIT_PHRASE";
    }

    /// <summary>
    /// Reuses the TEST protocol for an intentionally unspecified, unscheduled broadcast.
    /// Positive provenance IDs are compatibility placeholders, never a saved prayer plan.
    /// </summary>
    private static string BuildUnscheduledPrayerContext(DateTime broadcastDate)
    {
        var context = new Newtonsoft.Json.Linq.JObject
        {
            ["schemaVersion"] = 1,
            ["hasPrayer"] = false,
            ["hasPlan"] = false,
            ["prayerName"] = "UNSPECIFIED_PRAYER",
            ["gregorianDate"] = broadcastDate.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
            ["scheduleId"] = int.MaxValue,
            ["dayId"] = 1,
            ["prayerId"] = 8,
            ["prayerTime"] = Newtonsoft.Json.Linq.JValue.CreateNull(),
            ["iqamaTime"] = Newtonsoft.Json.Linq.JValue.CreateNull(),
            ["tasleemCount"] = Newtonsoft.Json.Linq.JValue.CreateNull(),
            ["mainRakahCount"] = Newtonsoft.Json.Linq.JValue.CreateNull(),
            ["totalRakahCount"] = Newtonsoft.Json.Linq.JValue.CreateNull(),
            ["rakahs"] = new Newtonsoft.Json.Linq.JArray()
        };
        return new Newtonsoft.Json.Linq.JObject
        {
            ["mode"] = "TEST",
            ["testModeAcknowledged"] = true,
            ["broadcastIntent"] = "TEST",
            ["structureMode"] = "OPEN_ENDED",
            ["structureIntent"] = "INTENTIONALLY_UNSPECIFIED",
            ["planLoadStatus"] = "NOT_APPLICABLE",
            ["context"] = context,
            ["duaPolicy"] = "DISABLED",
            ["tilawahPolicy"] = "MARKER_THEN_TAKBIR_AND_SUJUD_DHIKR"
        }.ToString(Newtonsoft.Json.Formatting.None);
    }

    private bool IsSchedulingSessionReady(out string error)
    {
        error = null;
        string currentUser = PlayerPrefs.GetString("user_id", "");
        string currentMosque = PlayerPrefs.GetString("mosque_id", "");
        if (string.IsNullOrWhiteSpace(currentUser))
            error = "Scheduling session missing user_id; sign in again.";
        else if (currentUser != imamId)
            error = "Scheduling user_id differs from the broadcast Imam; restart from the current account.";
        else if (string.IsNullOrWhiteSpace(PlayerPrefs.GetString("access_token", "")))
            error = "Scheduling session missing access_token; sign in again.";
        else if (string.IsNullOrWhiteSpace(currentMosque))
            error = "Scheduling session missing mosque_id; wait for the Imam mosque lookup to finish.";
        else if (!long.TryParse(currentMosque, out long selectedMosque) || selectedMosque <= 0 ||
                 !long.TryParse(mosqueId, out long broadcastMosque) || broadcastMosque <= 0 || selectedMosque != broadcastMosque)
            error = "Scheduling mosque_id is invalid or differs from the broadcast mosque; reload the Imam session.";
        return error == null;
    }

    /// <summary>
    /// Builds the immutable server envelope for the current startup. Test uses an unspecified
    /// open-ended context; scheduled prayer uses a dedicated reader for the owning date so the visible Scheduling
    /// UI is not repurposed. Invalid, failed or partial structure cannot become an invented plan;
    /// OPEN_ENDED requires its explicit supported contract. The temporary reader is caller-owned and
    /// cleaned up.
    /// </summary>
    private IEnumerator PrepareBroadcastPrayerContext(int generation, Action<bool, string> done)
    {
        string envelope;
        // The retained Test selection is unscheduled; named prayers keep their scheduling context.
        if (rc1TestMode)
        {
            envelope = BuildUnscheduledPrayerContext(rc1PrayerDate);
        }
        else
        {
            if (!IsSchedulingSessionReady(out string sessionError))
            { done(false, sessionError); yield break; }
            var schedule = broadcastScheduleDataManager;
            if (schedule == null) schedule = FindFirstObjectByType<ImamScheduleDataManager>();
            if (schedule == null || string.IsNullOrWhiteSpace(rc1PrayerName))
            { done(false, "Select an identified prayer or explicit Test Mode; Scheduling manager required."); yield break; }
            var reader = schedule.CreateBroadcastContextReader();
            if (reader == null) { done(false, "Scheduling configuration is unavailable."); yield break; }
            bool completed = false, success = false;
            string json = null, error = null;
            Coroutine load = null;
            float deadline = Time.realtimeSinceStartup + prayerContextLoadTimeoutSeconds;
            try
            {
                var candidate = rc1SelectedPlan;
                if (candidate == null && schedule.IsScheduleReadyFor(rc1PrayerDate))
                    candidate = schedule.LoadedPrayer;

                bool resolved = false, calendarReady = false;
                load = reader.StartCoroutine(reader.ResolveBroadcastSchedule(rc1PrayerDate, rc1PrayerName,
                    candidate, ok => { calendarReady = ok; resolved = true; }));
                while (IsCurrentBroadcastStartup(generation) && !resolved && Time.realtimeSinceStartup < deadline)
                    yield return null;
                if (!IsCurrentBroadcastStartup(generation)) { done(false, "Broadcast cancelled while selecting schedule date."); yield break; }
                if (!resolved || !calendarReady)
                { done(false, "Could not resolve the broadcast schedule date."); yield break; }
                while (IsCurrentBroadcastStartup(generation) && !reader.IsSelectedDateReady && Time.realtimeSinceStartup < deadline)
                    yield return null;
                if (!IsCurrentBroadcastStartup(generation)) { done(false, "Broadcast cancelled while selecting schedule date."); yield break; }
                if (!reader.IsSelectedDateReady || reader.SelectedGregorianDate.Date != rc1PrayerDate)
                { done(false, "Expected schedule date did not become ready."); yield break; }
                // Run on the dedicated reader: shared UI plan loads cannot overwrite these fields.
                load = reader.StartCoroutine(reader.LoadBroadcastPrayerContextCoroutine(rc1PrayerDate, rc1PrayerName,
                    (ok, value, message) => { success = ok; json = value; error = message; completed = true; }));
                while (IsCurrentBroadcastStartup(generation) && !completed && Time.realtimeSinceStartup < deadline)
                    yield return null;
                if (!IsCurrentBroadcastStartup(generation)) { done(false, "Broadcast cancelled while loading prayer plan."); yield break; }
                if (!completed || !success) { done(false, error ?? "Prayer Context load timed out."); yield break; }
                // Authentication may have changed while the Scheduling request was in flight.
                if (!IsSchedulingSessionReady(out string loadedSessionError))
                { done(false, loadedSessionError); yield break; }
                Newtonsoft.Json.Linq.JObject context = null;
                try { context = Newtonsoft.Json.Linq.JObject.Parse(json); } catch (Exception) { }
                // Reject a stale or mismatched response even when the scheduling request itself succeeded.
                if (context == null || context["prayerName"]?.Type != Newtonsoft.Json.Linq.JTokenType.String ||
                    context["gregorianDate"]?.Type != Newtonsoft.Json.Linq.JTokenType.String ||
                    (string)context["prayerName"] != rc1PrayerName ||
                    (string)context["gregorianDate"] != rc1PrayerDate.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture))
                { done(false, "Scheduling returned mismatched prayer/date."); yield break; }
                int prayerId = Array.IndexOf(new[] { "Fajr", "Dhuhr", "Asr", "Maghrib", "Isha", "Taraweeh", "Qiyam" }, rc1PrayerName) + 1;
                // Cross-check wrapper IDs and types against the same reader that loaded the selected date.
                if (!Newtonsoft.Json.Linq.JToken.DeepEquals(context["schemaVersion"], new Newtonsoft.Json.Linq.JValue(1)) ||
                    !Newtonsoft.Json.Linq.JToken.DeepEquals(context["scheduleId"], new Newtonsoft.Json.Linq.JValue(reader.CurrentScheduleId)) ||
                    !Newtonsoft.Json.Linq.JToken.DeepEquals(context["prayerId"], new Newtonsoft.Json.Linq.JValue(prayerId)) ||
                    (context["dayId"]?.Type != Newtonsoft.Json.Linq.JTokenType.Integer && context["dayId"]?.Type != Newtonsoft.Json.Linq.JTokenType.Float) ||
                    !decimal.TryParse(context["dayId"].ToString(Newtonsoft.Json.Formatting.None), System.Globalization.NumberStyles.Number,
                        System.Globalization.CultureInfo.InvariantCulture, out decimal dayId) || dayId != reader.CurrentDayId ||
                    context["hasPrayer"]?.Type != Newtonsoft.Json.Linq.JTokenType.Boolean ||
                    context["hasPlan"]?.Type != Newtonsoft.Json.Linq.JTokenType.Boolean ||
                    !(context["rakahs"] is Newtonsoft.Json.Linq.JArray scheduledRakahs))
                { done(false, "Scheduling returned an invalid or inconsistent Prayer Context wrapper."); yield break; }

                if (!(bool)context["hasPrayer"])
                {
                    // A successful absent read is distinct from a failed/partial plan.
                    // With no saved night structure, continue using existing OPEN_ENDED.
                    if (prayerId == 6 || prayerId == 7)
                    {
                        rc1StructureMode = "OPEN_ENDED";
                        rc1UnspecifiedStructureIntent = true;
                    }
                    if (rc1StructureMode == "OPEN_ENDED")
                    {
                        bool countsAbsent = Array.TrueForAll(new[] { "totalRakahCount", "mainRakahCount", "tasleemCount" }, key =>
                            context[key] == null || context[key].Type == Newtonsoft.Json.Linq.JTokenType.Null);
                        if (!rc1UnspecifiedStructureIntent || (prayerId != 6 && prayerId != 7) ||
                            (bool)context["hasPlan"] || scheduledRakahs.Count != 0 || !countsAbsent)
                        { done(false, "OPEN_ENDED requires a successful absent night-prayer structure with no counts."); yield break; }
                    }
                    // Preserve the existing named-Fard fallback in PLANNED mode.
                    else if (prayerId < 1 || prayerId > 5 || (bool)context["hasPlan"] || scheduledRakahs.Count != 0 ||
                        context["totalRakahCount"] != null || context["mainRakahCount"] != null || context["tasleemCount"] != null)
                    { done(false, "Only an explicit no-plan Fard wrapper may omit saved rakahs; variable prayers require saved structure."); yield break; }
                }
                else if (rc1StructureMode == "OPEN_ENDED")
                { done(false, "Saved prayer structure exists; select PLANNED mode rather than overriding it."); yield break; }
                else if (scheduledRakahs.Count == 0)
                { done(false, "Scheduling returned a saved prayer without rakah structure."); yield break; }
                // No client-invented rakah counts. RC1 validates the unmodified wrapper.
                var wrapper = new Newtonsoft.Json.Linq.JObject
                {
                    ["mode"] = "PRAYER",
                    ["context"] = context,
                    ["duaPolicy"] = GetBroadcastDuaPolicy(context),
                    ["tilawahPolicy"] = "MARKER_THEN_TAKBIR_AND_SUJUD_DHIKR"
                };
                if (rc1StructureMode == "OPEN_ENDED")
                {
                    wrapper["structureMode"] = "OPEN_ENDED";
                    wrapper["structureIntent"] = "INTENTIONALLY_UNSPECIFIED";
                    wrapper["planLoadStatus"] = "SUCCESS_ABSENT";
                    wrapper["duaPolicy"] = "CONTEXTUAL_POST_RUKU_EXPLICIT_PHRASE";
                }
                envelope = wrapper.ToString(Newtonsoft.Json.Formatting.None);
            }
            finally
            {
                if (load != null) reader.StopCoroutine(load);
                reader.StopAllCoroutines();
                Destroy(reader.gameObject);
            }
        }
        // Cancellation can occur during schedule cleanup; recheck ownership before sending context.
        if (!IsCurrentBroadcastStartup(generation)) { done(false, "Broadcast changed before sending context."); yield break; }
        Debug.Log(
    $"[Broadcast Context] prayer={rc1PrayerName}, " +
    $"scheduleDate={rc1PrayerDate:yyyy-MM-dd}, test={rc1TestMode}");
        yield return StartCoroutine(imamAudioCapture.InitializeServerPrayerContext(envelope, done));
    }

    private bool TryGetPopupIqamaTiming(
    out string prayerName, out DateTime adhanTime, out DateTime iqamaTime)
    {
        if (!IsPrayerPreviewEnabled)
            return prayerTimesManager.TryGetRelevantAutomaticBroadcast(
                out prayerName, out adhanTime, out iqamaTime);

        adhanTime = iqamaTime = default;

        if (!TryGetSimulatedPrayerPreview(
            out _, out var times, out prayerName, out _, out _))
            return false;

        adhanTime = prayerName switch
        {
            "الفجر" => times.fajr,
            "الظهر" => times.dhuhr,
            "العصر" => times.asr,
            "المغرب" => times.maghrib,
            "العشاء" => times.isha,
            _ => default
        };

        if (adhanTime == default || PrayerSettingsSync.Iqama == null)
            return false;

        iqamaTime = adhanTime.AddMinutes(
            prayerTimesManager.GetIqamaDelayMinutes(prayerName));
        return true;
    }
    private void TrackManualBroadcastBeforeIqama(bool isAutomaticAttempt)
    {
        manualBeforeIqamaPrayerKey = "";
        manualBeforeIqamaPrayerName = "";

        if (isAutomaticAttempt || rc1TestMode ||
            !ImamAutoBroadcastToggleUI.GetSavedAutoBroadcastSetting() ||
            prayerTimesManager == null)
            return;

        if (!TryGetPopupIqamaTiming(
            out string prayerName,
            out DateTime adhanTime,
            out DateTime iqamaTime))
            return;

        DateTime now = RamadanEvaluationClock.Now;
        if (now < adhanTime || now >= iqamaTime)
            return;

        string broadcastPrayer = CanonicalPrayerContextName(rc1PrayerName);
        string automaticPrayer = CanonicalPrayerContextName(prayerName);

        if (broadcastPrayer == null || broadcastPrayer != automaticPrayer)
            return;

        manualBeforeIqamaPrayerName = prayerName;
        manualBeforeIqamaPrayerKey =
            prayerName + "_" + iqamaTime.ToString("yyyy-MM-dd_HH-mm");
    }
}
