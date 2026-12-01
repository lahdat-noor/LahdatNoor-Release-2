using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Provides existing external-audio availability and microphone-help UI gates. Inspector overrides
/// are testing evidence, not physical-device validation; actual PCM format and capture readiness
/// are checked separately by the capture owner.
/// </summary>
public class AndroidExternalAudioDetector : MonoBehaviour
{
    [Header("UI")]
    public GameObject warningPanel;
    public TMP_Text statusText;

    [Header("Microphone Status Icon")]
    [SerializeField] private GameObject microphoneDisconnectedIcon;
    [SerializeField] private GameObject microphoneConnectedIcon;

    [Header("Microphone Help Popup")]
    public GameObject micHelpPopup;
    public TMP_Text micHelpPopupText;

    [Tooltip(
        "The normal close button used for manual microphone warnings."
    )]
    public Button manualCloseButton;

    [Tooltip(
        "The X button used only while waiting for the automatic broadcast microphone."
    )]
    public Button automaticCloseButton;

    [Header("Polling")]
    public float checkInterval = 0.3f;

    [Header("Inspector Testing")]

    [Tooltip(
        "Enable this to use the microphone state selected in the Inspector instead of real hardware detection."
    )]
    public bool useInspectorMicOverride = false;

    [Tooltip(
        "When Inspector testing is enabled: checked means connected, unchecked means disconnected."
    )]
    public bool inspectorMicConnected = false;

    private float timer;

    private void Awake()
    {
        // The popup should always start hidden.
        if (micHelpPopup != null)
        {
            micHelpPopup.SetActive(false);
        }

        // The normal close button is connected through code.
        // Its Inspector OnClick list must remain empty.
        if (manualCloseButton != null)
        {
            manualCloseButton.onClick.AddListener(
                CloseMicHelpPopup
            );
        }

        // The automatic X button is controlled later
        // by ImamBroadcastSessionManager.
        if (automaticCloseButton != null)
        {
            automaticCloseButton.gameObject.SetActive(
                false
            );
        }
    }

    private void OnEnable()
    {
        UpdateAudioState();
    }

    private void OnDestroy()
    {
        if (manualCloseButton != null)
        {
            manualCloseButton.onClick.RemoveListener(
                CloseMicHelpPopup
            );
        }
    }

    private void Update()
    {
        timer += Time.deltaTime;

        if (timer >= checkInterval)
        {
            timer = 0f;
            UpdateAudioState();
        }
    }

    /// <summary>
    /// Updates the UI immediately when a testing value
    /// is changed from the Inspector during Play Mode.
    /// </summary>
    private void OnValidate()
    {
        if (!Application.isPlaying)
        {
            return;
        }

        UpdateAudioState();

        Debug.Log(
            useInspectorMicOverride
                ? inspectorMicConnected
                    ? "Inspector microphone testing: CONNECTED"
                    : "Inspector microphone testing: DISCONNECTED"
                : "Inspector microphone testing disabled. Real detection active."
        );
    }

    private void UpdateAudioState()
    {
        bool isExternalAudioConnected =
            IsExternalAudioConnected();

        if (microphoneDisconnectedIcon != null)
        {
            microphoneDisconnectedIcon.SetActive(
                !isExternalAudioConnected
            );
        }

        if (microphoneConnectedIcon != null)
        {
            microphoneConnectedIcon.SetActive(
                isExternalAudioConnected
            );
        }

        bool shouldShowMicWarning =
            IsWithin15MinutesBeforePrayer() &&
            !isExternalAudioConnected;

        // باقي الكود مثل ما هو...
    }

    /// <summary>
    /// Opens the microphone popup in manual mode.
    ///
    /// Used when the Imam manually presses Start
    /// while the external microphone is disconnected.
    /// The normal close button appears immediately.
    /// </summary>
    public void OnMicWarningPanelClicked()
    {
        ShowManualMicPopup(
            "الرجاء توصيل الميكروفون بالجوال"
        );
    }

    /// <summary>
    /// Displays the microphone popup as a normal,
    /// manually dismissible warning.
    /// </summary>
    public void ShowManualMicPopup(string message)
    {
        SetPopupMessage(message);

        if (manualCloseButton != null)
        {
            manualCloseButton.gameObject.SetActive(
                true
            );
        }

        if (automaticCloseButton != null)
        {
            automaticCloseButton.gameObject.SetActive(
                false
            );
        }

        if (micHelpPopup != null)
        {
            micHelpPopup.SetActive(true);
        }
    }

    /// <summary>
    /// Displays the popup while the automatic broadcast
    /// waits for the external microphone.
    ///
    /// Both close buttons start hidden.
    /// ImamBroadcastSessionManager will reveal the X button
    /// after the configured waiting period.
    /// </summary>
    public void ShowAutomaticMicWaitPopup(
        string message)
    {
        SetPopupMessage(message);

        if (manualCloseButton != null)
        {
            manualCloseButton.gameObject.SetActive(
                false
            );
        }

        if (automaticCloseButton != null)
        {
            automaticCloseButton.gameObject.SetActive(
                false
            );
        }

        if (micHelpPopup != null)
        {
            micHelpPopup.SetActive(true);
        }
    }

    /// <summary>
    /// Shows or hides the automatic-wait X button.
    /// </summary>
    public void SetAutomaticCloseButtonVisible(
        bool isVisible)
    {
        if (automaticCloseButton != null)
        {
            automaticCloseButton.gameObject.SetActive(
                isVisible
            );
        }
    }

    /// <summary>
    /// Returns whether the microphone popup
    /// is currently visible.
    /// </summary>
    public bool IsMicHelpPopupVisible()
    {
        return
            micHelpPopup != null &&
            micHelpPopup.activeSelf;
    }

    /// <summary>
    /// Closes the microphone popup
    /// and resets its buttons.
    /// </summary>
    public void CloseMicHelpPopup()
    {
        if (micHelpPopup != null)
        {
            micHelpPopup.SetActive(false);
        }

        if (manualCloseButton != null)
        {
            manualCloseButton.gameObject.SetActive(
                false
            );
        }

        if (automaticCloseButton != null)
        {
            automaticCloseButton.gameObject.SetActive(
                false
            );
        }
    }

    /// <summary>
    /// Updates the popup Arabic message.
    /// </summary>
    private void SetPopupMessage(string message)
    {
        if (micHelpPopupText == null)
        {
            return;
        }

        micHelpPopupText.text =
            ArabicSupport.Fix(
                message,
                true,
                true
            );

        micHelpPopupText.isRightToLeftText = false;

        micHelpPopupText.alignment =
            TextAlignmentOptions.Center;
    }

    private bool IsWithin15MinutesBeforePrayer()
    {
        GameObject managerObject =
            GameObject.Find(
                "PrayerTimesManager"
            );

        if (managerObject == null)
        {
            return false;
        }

        Component manager =
            managerObject.GetComponent(
                "PrayerTimesManager"
            );

        if (manager == null)
        {
            return false;
        }

        System.Reflection.MethodInfo method =
            manager.GetType().GetMethod(
                "IsWithin15MinutesBeforePrayer"
            );

        if (method == null)
        {
            return false;
        }

        return (bool)method.Invoke(
            manager,
            null
        );
    }

    /// <summary>
    /// Reports the existing platform/Inspector availability decision. A true result permits the
    /// UI/start gate to proceed but does not establish that Microphone.Start produced usable samples or
    /// that the backend admitted them.
    /// </summary>
    public bool IsExternalAudioConnected()
    {
        // When testing is enabled, ignore real hardware
        // and use the value selected in the Inspector.
        if (useInspectorMicOverride)
        {
            return inspectorMicConnected;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        const int getDevicesInputs = 1;
        try
        {
            using (
                AndroidJavaClass unityPlayer =
                    new AndroidJavaClass(
                        "com.unity3d.player.UnityPlayer"
                    )
            )
            using (
                AndroidJavaObject activity =
                    unityPlayer
                        .GetStatic<AndroidJavaObject>(
                            "currentActivity"
                        )
            )
            using (
                AndroidJavaObject audioService =
                    activity
                        .Call<AndroidJavaObject>(
                            "getSystemService",
                            "audio"
                        )
            )
            {
                AndroidJavaObject[] devices =
                    audioService
                        .Call<AndroidJavaObject[]>(
                            "getDevices",
                            getDevicesInputs
                        );

                if (devices == null ||
                    devices.Length == 0)
                {
                    return false;
                }

                foreach (
                    AndroidJavaObject device
                    in devices)
                {
                    int type =
                        device.Call<int>(
                            "getType"
                        );

                    // TYPE_WIRED_HEADSET = 3
                    // TYPE_BLUETOOTH_SCO = 7
                    // TYPE_USB_DEVICE = 11
                    // TYPE_USB_HEADSET = 22
                    // TYPE_BLE_HEADSET = 26

                    if (type == 3 ||
                        type == 7 ||
                        type == 11 ||
                        type == 22 ||
                        type == 26)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
        catch (System.Exception e)
        {
            Debug.LogError(
                "Audio detection failed: "
                + e.Message
            );

            return false;
        }
#else
        if (Microphone.devices != null &&
            Microphone.devices.Length > 0)
        {
            foreach (
                string deviceName
                in Microphone.devices)
            {
                if (deviceName.Contains("USB") ||
                    deviceName.Contains(
                        "USB2.0 Device"
                    ))
                {
                    return true;
                }
            }
        }

        return false;
#endif
    }
}
