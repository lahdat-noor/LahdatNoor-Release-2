using System.Collections;
using RTLTMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Controls the Imam automatic broadcast toggle UI.
///
/// Responsibilities:
/// - Saves and restores the automatic broadcast setting.
/// - Displays the automatic broadcast setup popup.
/// - Saves the default Iqama delay values.
/// - Shows a button for starting the current prayer when applicable.
/// - Verifies the external microphone before starting the current prayer.
/// - Animates the toggle handle, background, and text.
/// </summary>
/// <remarks>
/// Maintains existing automatic-broadcast settings and routes the default current-prayer start into
/// the common broadcast manager. It does not own a separate recognizer or bypass startup/context
/// validation.
/// </remarks>
public class ImamAutoBroadcastToggleUI : MonoBehaviour
{
    [Header("Toggle References")]
    [SerializeField] private Toggle autoBroadcastToggle;
    [SerializeField] private Image toggleBackground;
    [SerializeField] private RectTransform toggleHandle;

    [Header("Text Reference")]
    [SerializeField] private RTLTextMeshPro stateText;

    [Header("Optional Card Animation")]
    [SerializeField] private RectTransform cardRectTransform;
    [SerializeField] private CanvasGroup cardCanvasGroup;

    [Header("Handle Positions")]
    [SerializeField]
    private Vector2 disabledHandlePosition =
        new Vector2(-8f, 0f);

    [SerializeField]
    private Vector2 enabledHandlePosition =
        new Vector2(8f, 0f);

    [Header("Toggle Colors")]
    [SerializeField]
    private Color disabledBackgroundColor =
        new Color(0.72f, 0.68f, 0.66f, 1f);

    [SerializeField]
    private Color enabledBackgroundColor =
        new Color(0.45f, 0.23f, 0.27f, 1f);

    [Header("Text Colors")]
    [SerializeField]
    private Color disabledTextColor =
        new Color(0.45f, 0.42f, 0.40f, 1f);

    [SerializeField]
    private Color enabledTextColor =
        new Color(0.42f, 0.65f, 0.40f, 1f);

    [Header("Animation")]
    [SerializeField] private float animationDuration = 0.2f;
    [SerializeField] private float cardBounceAmount = 0.035f;

    [Header("Automatic Broadcast Setup Popup")]
    [SerializeField] private GameObject autoBroadcastSetupPopup;

    // Continues using the default Iqama times
    // without starting the current prayer.
    [SerializeField] private Button useDefaultsButton;

    // Opens the future Iqama-times customization page.
    [SerializeField] private Button customizeTimesButton;


    [Header("Iqama Settings Page")]
    [SerializeField] private ImamSchedulePageUI imamSchedulePageUI;

    [Header("Start Current Prayer")]
    // This button appears only when the system detects
    // one of the five prayers inside its valid prayer period.
    [SerializeField] private Button startCurrentPrayerButton;

    // Displays a dynamic label such as:
    // "بدء صلاة العشاء"
    [SerializeField] private RTLTextMeshPro startCurrentPrayerButtonText;

    // Displays a red message when the Imam tries
    // to start the current prayer without a microphone.
    [SerializeField] private RTLTextMeshPro micErrorText;

    [Header("Current Prayer Dependencies")]
    [SerializeField] private PrayerTimesManager prayerTimesManager;
    [SerializeField] private AndroidExternalAudioDetector audioDetector;
    [SerializeField] private ImamBroadcastSessionManager broadcastSessionManager;

    // Stores whether automatic broadcasting is enabled.
    private const string AutoBroadcastPreferenceKey =
        "imam_auto_broadcast_enabled";

    // Stores whether the Imam completed the first-time setup.
    private const string AutoBroadcastSetupCompletedKey =
        "imam_auto_broadcast_setup_completed";



    private Coroutine toggleAnimationCoroutine;

    /// <summary>
    /// Provides the current setting to other scripts
    /// during the current application session.
    /// </summary>
    public static bool IsAutoBroadcastEnabled { get; private set; }

    private void Awake()
    {
        // The setup popup should always start hidden.
        if (autoBroadcastSetupPopup != null)
        {
            autoBroadcastSetupPopup.SetActive(false);
        }

        // The current-prayer button is configured again
        // whenever the setup popup is opened.
        if (startCurrentPrayerButton != null)
        {
            startCurrentPrayerButton.gameObject.SetActive(false);
        }

        HideMicError();

        LoadSavedSetting();

        if (autoBroadcastToggle != null)
        {
            autoBroadcastToggle.onValueChanged.AddListener(
                HandleToggleValueChanged
            );
        }
        else
        {
            Debug.LogError(
                "Auto Broadcast Toggle is not assigned."
            );
        }

        if (useDefaultsButton != null)
        {
            useDefaultsButton.onClick.AddListener(
                UseDefaultIqamaTimes
            );
        }

        if (customizeTimesButton != null)
        {
            customizeTimesButton.onClick.AddListener(
                OpenIqamaTimesPage
            );
        }

        // The button is connected through code,
        // so its Inspector OnClick list must remain empty.
        if (startCurrentPrayerButton != null)
        {
            startCurrentPrayerButton.onClick.AddListener(
                StartCurrentPrayerUsingDefaults
            );
        }
    }
    public void CloseAutoBroadcastSetupPopup()
    {
        if (autoBroadcastSetupPopup != null)
            autoBroadcastSetupPopup.SetActive(false);

        // Keep auto broadcast disabled if setup was cancelled.
        IsAutoBroadcastEnabled = false;

        if (autoBroadcastToggle != null)
            autoBroadcastToggle.SetIsOnWithoutNotify(false);

        HideMicError();
        ApplyVisualStateImmediately(false);
    }

    private void OnDestroy()
    {
        if (autoBroadcastToggle != null)
        {
            autoBroadcastToggle.onValueChanged.RemoveListener(
                HandleToggleValueChanged
            );
        }

        if (useDefaultsButton != null)
        {
            useDefaultsButton.onClick.RemoveListener(
                UseDefaultIqamaTimes
            );
        }

        if (customizeTimesButton != null)
        {
            customizeTimesButton.onClick.RemoveListener(
                OpenIqamaTimesPage
            );
        }

        if (startCurrentPrayerButton != null)
        {
            startCurrentPrayerButton.onClick.RemoveListener(
                StartCurrentPrayerUsingDefaults
            );
        }
    }

    /// <summary>
    /// Loads the previously saved setting.
    ///
    /// Automatic broadcasting cannot be restored as enabled
    /// unless the first-time setup was completed.
    /// </summary>
    private void OnEnable() => PrayerSettingsSync.Changed += LoadSavedSetting;
    private void OnDisable() => PrayerSettingsSync.Changed -= LoadSavedSetting;

    private void LoadSavedSetting()
    {
        bool setupCompleted =
            PlayerPrefs.GetInt(
                PrayerSettingsSync.AutoKey(AutoBroadcastSetupCompletedKey),
                0
            ) == 1;

        bool savedValue =
            PrayerSettingsSync.IqamaReady && setupCompleted &&
            PlayerPrefs.GetInt(
                PrayerSettingsSync.AutoKey(AutoBroadcastPreferenceKey),
                0
            ) == 1;

        IsAutoBroadcastEnabled = savedValue;

        if (autoBroadcastToggle != null)
        {
            autoBroadcastToggle.SetIsOnWithoutNotify(savedValue);
        }

        ApplyVisualStateImmediately(savedValue);

        Debug.Log(
            "Auto broadcast setting loaded: " + savedValue
        );
    }

    /// <summary>
    /// Handles changes to the automatic broadcast toggle.
    ///
    /// Every time the Imam attempts to enable automatic broadcasting,
    /// the setup popup is displayed before the feature is activated.
    /// Disabling the feature is applied immediately.
    /// </summary>
    private void HandleToggleValueChanged(bool isEnabled)
    {
        if (!PrayerSettingsSync.IqamaReady)
        {
            LoadSavedSetting();
            return;
        }
        // When the Imam tries to enable automatic broadcasting,
        // keep the toggle disabled until an option is selected.
        if (isEnabled)
        {
            IsAutoBroadcastEnabled = false;

            PlayerPrefs.SetInt(
                PrayerSettingsSync.AutoKey(AutoBroadcastPreferenceKey),
                0
            );

            PlayerPrefs.Save();

            if (autoBroadcastToggle != null)
            {
                autoBroadcastToggle.SetIsOnWithoutNotify(false);
            }

            ApplyVisualStateImmediately(false);

            if (autoBroadcastSetupPopup != null)
            {
                autoBroadcastSetupPopup.SetActive(true);

                // Check whether there is a current prayer
                // and configure the middle popup button.
                ConfigureCurrentPrayerButton();
            }
            else
            {
                Debug.LogError(
                    "Auto Broadcast Setup Popup is not assigned."
                );
            }

            Debug.Log(
                "Auto broadcast setup popup opened."
            );

            return;
        }

        // Disabling automatic broadcasting
        // does not require confirmation.
        SaveAndApplyAutoBroadcastSetting(
            false,
            true
        );
    }

    /// <summary>
    /// Saves the automatic broadcast setting
    /// and updates the visual state.
    /// </summary>
    private void SaveAndApplyAutoBroadcastSetting(
        bool isEnabled,
        bool playAnimation)
    {
        IsAutoBroadcastEnabled = isEnabled;

        PlayerPrefs.SetInt(
            PrayerSettingsSync.AutoKey(AutoBroadcastPreferenceKey),
            isEnabled ? 1 : 0
        );

        PlayerPrefs.Save();

        if (autoBroadcastToggle != null)
        {
            autoBroadcastToggle.SetIsOnWithoutNotify(
                isEnabled
            );
        }

        if (toggleAnimationCoroutine != null)
        {
            StopCoroutine(toggleAnimationCoroutine);
            toggleAnimationCoroutine = null;
        }

        if (playAnimation)
        {
            toggleAnimationCoroutine =
                StartCoroutine(
                    AnimateToggle(isEnabled)
                );
        }
        else
        {
            ApplyVisualStateImmediately(isEnabled);
        }

        Debug.Log(
            "Auto broadcast setting changed: " + isEnabled
        );
    }

    /// <summary>
    /// Enables automatic broadcasting using the current
    /// mosque Iqama values without starting the current prayer.
    ///
    /// This preserves the existing behavior:
    /// enabling automatic broadcasting during a prayer
    /// does not start that prayer automatically.
    /// </summary>
    private void UseDefaultIqamaTimes()
    {
        HideMicError();

        if (!PrayerSettingsSync.IqamaReady)
        {
            ShowMicError("إعدادات الإقامة غير متاحة حاليًا");
            return;
        }

        PlayerPrefs.SetInt(
            PrayerSettingsSync.AutoKey(AutoBroadcastSetupCompletedKey),
            1
        );

        PlayerPrefs.Save();

        if (autoBroadcastSetupPopup != null)
        {
            autoBroadcastSetupPopup.SetActive(false);
        }

        SaveAndApplyAutoBroadcastSetting(
            true,
            true
        );

        Debug.Log(
            "Auto broadcast enabled using the mosque Iqama times."
        );
    }

    /// <summary>
    /// Completes the first-time automatic broadcast setup
    /// after the Imam saves custom Iqama times.
    /// </summary>
    public void CompleteCustomIqamaSetup()
    {
        if (!PrayerSettingsSync.IqamaReady) return;
        PlayerPrefs.SetInt(
            PrayerSettingsSync.AutoKey(AutoBroadcastSetupCompletedKey),
            1
        );

        PlayerPrefs.Save();

        SaveAndApplyAutoBroadcastSetting(
            true,
            true
        );

        Debug.Log(
            "Auto broadcast enabled using custom Iqama times."
        );
    }
    /// <summary>
    /// Shows the current-prayer button only when the current time
    /// is inside one of the valid scheduled prayer periods.
    /// </summary>
    private void ConfigureCurrentPrayerButton()
{
    HideMicError();

    if (prayerTimesManager == null)
    {
        prayerTimesManager = PrayerTimesManager.Instance;
    }

    // Declare output values before the condition.
    // This prevents CS0165 when PrayerTimesManager is null.
    string prayerName = "";
    System.DateTime prayerTime = default;

    bool hasCurrentPrayer = false;

    if (prayerTimesManager != null)
    {
        hasCurrentPrayer =
            prayerTimesManager.TryGetCurrentPrayer(
                out prayerName,
                out prayerTime
            );
    }

    if (startCurrentPrayerButton != null)
    {
        startCurrentPrayerButton.gameObject.SetActive(
            hasCurrentPrayer
        );
    }

    if (hasCurrentPrayer &&
        startCurrentPrayerButtonText != null)
    {
        startCurrentPrayerButtonText.text =
            "بدء صلاة " + prayerName;
    }

    // Rearranges the remaining popup buttons
    // when the current-prayer button appears or disappears.
    RefreshPopupButtonsLayout();
}
    /// <summary>
    /// Starts the currently detected prayer after:
    /// 1. Saving the default Iqama times.
    /// 2. Enabling automatic broadcasting.
    /// 3. Verifying that the external microphone is connected.
    ///
    /// If the microphone is disconnected, the popup remains open
    /// and a red error message is shown. The Imam can connect
    /// the microphone and press the button again.
    /// </summary>
    /// <remarks>
    /// Uses the existing default timing/current-prayer selection and microphone checks before calling
    /// the common selected-prayer startup. UI acceptance is provisional until registration, context and
    /// capture gates complete.
    /// </remarks>
    private void StartCurrentPrayerUsingDefaults()
    {
        HideMicError();

        if (prayerTimesManager == null)
        {
            prayerTimesManager = PrayerTimesManager.Instance;
        }

        // Declare output values before checking the manager.
        // This prevents CS0165 if the manager reference is missing.
        string prayerName = "";
        System.DateTime prayerTime = default;

        bool hasCurrentPrayer = false;

        if (prayerTimesManager != null)
        {
            hasCurrentPrayer =
                prayerTimesManager.TryGetCurrentPrayer(
                    out prayerName,
                    out prayerTime
                );
        }

        // The prayer period may have ended
        // while the setup popup was still open.
        if (!hasCurrentPrayer)
        {
            Debug.LogWarning(
                "The current prayer period ended before the button was pressed."
            );

            ConfigureCurrentPrayerButton();
            return;
        }
            

        // The prayer period may have ended while
        // the setup popup was still open.
        if (!hasCurrentPrayer)
        {
            Debug.LogWarning(
                "The current prayer period ended before the button was pressed."
            );

            ConfigureCurrentPrayerButton();
            return;
        }

        if (audioDetector == null)
        {
            Debug.LogError(
                "AndroidExternalAudioDetector is not assigned."
            );

            ShowMicError(
                "تعذر التحقق من اتصال الميكروفون"
            );

            return;
        }

        // The microphone state is checked again
        // every time the Imam presses the button.
        bool isMicrophoneConnected =
            audioDetector.IsExternalAudioConnected();

        if (!isMicrophoneConnected)
        {
            ShowMicError(
                "يرجى توصيل الميكروفون أولًا"
            );

            Debug.LogWarning(
                "Cannot start current prayer because the external microphone is disconnected."
            );

            return;
        }

        if (broadcastSessionManager == null)
        {
            Debug.LogError(
                "ImamBroadcastSessionManager is not assigned."
            );

            ShowMicError(
                "تعذر بدء البث حاليًا"
            );

            return;
        }

        // The middle button uses the same default values
        // as the normal Continue button.
        if (!PrayerSettingsSync.IqamaReady)
        {
            ShowMicError("إعدادات الإقامة غير متاحة حاليًا");
            return;
        }

        PlayerPrefs.SetInt(
            PrayerSettingsSync.AutoKey(AutoBroadcastSetupCompletedKey),
            1
        );

        PlayerPrefs.Save();

        if (autoBroadcastSetupPopup != null)
        {
            autoBroadcastSetupPopup.SetActive(false);
        }

        // Enable future automatic broadcasts.
        SaveAndApplyAutoBroadcastSetting(
            true,
            true
        );

        // Start the current prayer through the existing
        // central broadcast flow. No parallel microphone
        // or broadcast system is created here.
        broadcastSessionManager.StartBroadcast();

        Debug.Log(
            "Auto broadcast enabled and current prayer started: "
            + prayerName
        );
    }

    /// <summary>
    /// Displays a red microphone-related error
    /// inside the setup popup.
    /// </summary>
    private void ShowMicError(string message)
    {
        if (micErrorText == null)
        {
            Debug.LogWarning(
                "Mic Error Text is not assigned."
            );

            return;
        }

        micErrorText.text = message;

        micErrorText.color =
            new Color32(
                217,
                74,
                74,
                255
            ); // #D94A4A

        micErrorText.gameObject.SetActive(true);
    }

    /// <summary>
    /// Clears and hides the microphone error.
    /// </summary>
    private void HideMicError()
    {
        if (micErrorText == null)
        {
            return;
        }

        micErrorText.text = "";
        micErrorText.gameObject.SetActive(false);
    }

    /// <summary>
    /// Refreshes the Horizontal Layout Group after
    /// showing or hiding the current-prayer button.
    /// </summary>
    private void RefreshPopupButtonsLayout()
    {
        if (startCurrentPrayerButton == null)
        {
            return;
        }

        RectTransform buttonsRow =
            startCurrentPrayerButton.transform.parent
                as RectTransform;

        if (buttonsRow == null)
        {
            return;
        }

        Canvas.ForceUpdateCanvases();

        LayoutRebuilder.ForceRebuildLayoutImmediate(
            buttonsRow
        );
    }

    /// <summary>
    /// Saves the temporary default Iqama delay values.
    ///
    /// These values will later be editable from
    /// the mosque Iqama settings page.
    /// </summary>


    /// <summary>
    /// Placeholder for the future Iqama settings page.
    ///
    /// The feature stays disabled until the Imam
    /// saves the custom Iqama values.
    /// </summary>
    /// <summary>
    /// Opens the shared Iqama settings popup.
    ///
    /// Automatic broadcast stays disabled until
    /// the Imam saves the custom Iqama values.
    /// </summary>
    private void OpenIqamaTimesPage()
    {
        if (autoBroadcastSetupPopup != null)
        {
            autoBroadcastSetupPopup.SetActive(false);
        }

        SaveAndApplyAutoBroadcastSetting(
            false,
            true
        );

        if (imamSchedulePageUI != null)
        {
            imamSchedulePageUI.OpenIqamaSettingsPopupFromAutoBroadcastSetup();
        }
        else
        {
            Debug.LogError(
                "ImamSchedulePageUI is not assigned."
            );
        }
    }

    /// <summary>
    /// Applies the toggle state immediately
    /// without animation.
    /// </summary>
    private void ApplyVisualStateImmediately(bool isEnabled)
    {
        if (toggleHandle != null)
        {
            toggleHandle.anchoredPosition =
                isEnabled
                    ? enabledHandlePosition
                    : disabledHandlePosition;
        }

        if (toggleBackground != null)
        {
            toggleBackground.color =
                isEnabled
                    ? enabledBackgroundColor
                    : disabledBackgroundColor;
        }

        UpdateTexts(isEnabled);

        if (cardCanvasGroup != null)
        {
            cardCanvasGroup.alpha =
                isEnabled ? 1f : 0.88f;
        }
    }

    /// <summary>
    /// Animates the handle position, background color,
    /// text state, and optional card feedback.
    /// </summary>
    private IEnumerator AnimateToggle(bool isEnabled)
    {
        Vector2 startHandlePosition =
            toggleHandle != null
                ? toggleHandle.anchoredPosition
                : Vector2.zero;

        Vector2 targetHandlePosition =
            isEnabled
                ? enabledHandlePosition
                : disabledHandlePosition;

        Color startBackgroundColor =
            toggleBackground != null
                ? toggleBackground.color
                : Color.white;

        Color targetBackgroundColor =
            isEnabled
                ? enabledBackgroundColor
                : disabledBackgroundColor;

        float startAlpha =
            cardCanvasGroup != null
                ? cardCanvasGroup.alpha
                : 1f;

        float targetAlpha =
            isEnabled ? 1f : 0.88f;

        Vector3 originalCardScale =
            cardRectTransform != null
                ? cardRectTransform.localScale
                : Vector3.one;

        UpdateTexts(isEnabled);

        float elapsedTime = 0f;

        while (elapsedTime < animationDuration)
        {
            elapsedTime += Time.unscaledDeltaTime;

            float progress = Mathf.Clamp01(
                elapsedTime / animationDuration
            );

            float smoothProgress = Mathf.SmoothStep(
                0f,
                1f,
                progress
            );

            if (toggleHandle != null)
            {
                toggleHandle.anchoredPosition =
                    Vector2.Lerp(
                        startHandlePosition,
                        targetHandlePosition,
                        smoothProgress
                    );
            }

            if (toggleBackground != null)
            {
                toggleBackground.color =
                    Color.Lerp(
                        startBackgroundColor,
                        targetBackgroundColor,
                        smoothProgress
                    );
            }

            if (cardCanvasGroup != null)
            {
                cardCanvasGroup.alpha =
                    Mathf.Lerp(
                        startAlpha,
                        targetAlpha,
                        smoothProgress
                    );
            }

            if (cardRectTransform != null)
            {
                float bounce =
                    Mathf.Sin(progress * Mathf.PI)
                    * cardBounceAmount;

                cardRectTransform.localScale =
                    originalCardScale
                    * (1f + bounce);
            }

            yield return null;
        }

        if (toggleHandle != null)
        {
            toggleHandle.anchoredPosition =
                targetHandlePosition;
        }

        if (toggleBackground != null)
        {
            toggleBackground.color =
                targetBackgroundColor;
        }

        if (cardCanvasGroup != null)
        {
            cardCanvasGroup.alpha =
                targetAlpha;
        }

        if (cardRectTransform != null)
        {
            cardRectTransform.localScale =
                originalCardScale;
        }

        toggleAnimationCoroutine = null;
    }

    /// <summary>
    /// Updates the Arabic text shown
    /// inside the automatic broadcast row.
    /// </summary>
    private void UpdateTexts(bool isEnabled)
    {
        if (stateText == null)
        {
            return;
        }

        stateText.text =
            isEnabled
                ? "البث التلقائي وقت الصلاة: مفعّل"
                : "البث التلقائي وقت الصلاة: متوقف";

        stateText.color =
            isEnabled
                ? enabledTextColor
                : disabledTextColor;
    }

    /// <summary>
    /// Allows other scripts to read the saved setting
    /// even when the settings page is closed.
    /// </summary>
    public static bool GetSavedAutoBroadcastSetting()
    {
        if (!PrayerSettingsSync.IqamaReady) return false;
        bool setupCompleted =
            PlayerPrefs.GetInt(
                PrayerSettingsSync.AutoKey(AutoBroadcastSetupCompletedKey),
                0
            ) == 1;

        if (!setupCompleted)
        {
            return false;
        }

        return PlayerPrefs.GetInt(
            PrayerSettingsSync.AutoKey(AutoBroadcastPreferenceKey),
            0
        ) == 1;
    }

    /// <summary>
    /// Resets the feature for testing
    /// the setup popup again.
    /// </summary>
    [UnityEngine.ContextMenu("TEST - Reset Auto Broadcast Setup")]
    private void ResetAutoBroadcastSetupForTesting()
    {
        PlayerPrefs.DeleteKey(
            PrayerSettingsSync.AutoKey(AutoBroadcastPreferenceKey)
        );

        PlayerPrefs.DeleteKey(
            PrayerSettingsSync.AutoKey(AutoBroadcastSetupCompletedKey)
        );



        PlayerPrefs.Save();

        IsAutoBroadcastEnabled = false;

        if (autoBroadcastToggle != null)
        {
            autoBroadcastToggle.SetIsOnWithoutNotify(false);
        }

        if (autoBroadcastSetupPopup != null)
        {
            autoBroadcastSetupPopup.SetActive(false);
        }

        if (startCurrentPrayerButton != null)
        {
            startCurrentPrayerButton.gameObject.SetActive(false);
        }

        HideMicError();

        ApplyVisualStateImmediately(false);

        Debug.Log(
            "TEST: Auto broadcast setup was reset."
        );
    }
}