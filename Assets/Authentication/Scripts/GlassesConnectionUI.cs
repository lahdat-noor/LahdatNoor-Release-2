using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class GlassesConnectionUI : MonoBehaviour
{
    [Header("Glasses UI")]
    public Image glassesImage;
    public Image connectionGlowImage;
    public Image statusDotImage;
    public TMP_Text connectionStatusText;
    public Image connectionCircleImage;

    [Header("Connection Colors")]
    public Color connectedColor =
        new Color32(0x6F, 0xA8, 0x6B, 0xFF);

    public Color disconnectedColor =
        new Color32(0xD9, 0x4A, 0x4A, 0xFF);

    public Color connectedGlowColor =
        new Color32(0x3F, 0x6F, 0x3B, 0xFF);

    [Header("Glow Animation")]
    [Range(0f, 1f)]
    public float minimumGlowAlpha = 0.05f;

    [Range(0f, 1f)]
    public float maximumGlowAlpha = 0.16f;

    public float maximumGlowScale = 1.10f;
    public float glowPulseSpeed = 1.2f;

    [Header("Editor Preview")]
    public bool previewConnectedInEditor;

    [Header("Help Popup")]
    public GameObject glassesHelpPopup;
    public TMP_Text glassesHelpPopupText;

    [Header("Glasses Settings")]
    public GameObject homePagePanel;
    public GameObject glassesSettingsPanel;

    private bool lastConnectionState;
    private RectTransform glowRectTransform;
    private Vector3 originalGlowScale = Vector3.one;

    private void Start()
    {
        if (connectionGlowImage != null)
        {
            glowRectTransform = connectionGlowImage.rectTransform;
            originalGlowScale = glowRectTransform.localScale;
        }

        lastConnectionState = GetConnectionState();
        UpdateConnectionUI(lastConnectionState);
    }

    private void Update()
    {
        bool isConnected = GetConnectionState();

        if (isConnected != lastConnectionState)
        {
            lastConnectionState = isConnected;
            UpdateConnectionUI(isConnected);
        }

        AnimateGlow(isConnected);
    }

    private bool GetConnectionState()
    {
#if UNITY_EDITOR
        if (previewConnectedInEditor)
        {
            return true;
        }
#endif

        return HardwareChecker.IsGlassesConnected();
    }

    private void UpdateConnectionUI(bool isConnected)
    {
        Color currentStatusColor = isConnected
            ? connectedColor
            : disconnectedColor;

        // Update connection text.
        if (connectionStatusText != null)
        {
            string status = isConnected
                ? "متصلة"
                : "غير متصلة";

            connectionStatusText.text =
                ArabicSupport.Fix(status, true, true);

            connectionStatusText.color = currentStatusColor;
        }

        // Update the small status dot.
        if (statusDotImage != null)
        {
            statusDotImage.color = currentStatusColor;
        }

        // Update the glasses icon.
        if (glassesImage != null)
        {
            glassesImage.color = isConnected
                ? connectedColor
                : disconnectedColor;
        }

        // Show the glow only when the glasses are connected.
        if (connectionGlowImage != null)
        {
            connectionGlowImage.gameObject.SetActive(isConnected);

            if (isConnected)
            {
                Color glowColor = connectedColor;
                glowColor.a = minimumGlowAlpha;
                connectionGlowImage.color = glowColor;
            }
        }

        // Update the circle behind the glasses.
        if (connectionCircleImage != null)
        {
            connectionCircleImage.color = isConnected
                ? connectedGlowColor
                : disconnectedColor;
        }
    }

    private void AnimateGlow(bool isConnected)
    {
        if (!isConnected ||
            connectionGlowImage == null ||
            glowRectTransform == null)
        {
            return;
        }

        float pulse =
            (Mathf.Sin(Time.unscaledTime * glowPulseSpeed) + 1f) * 0.5f;

        float alpha = Mathf.Lerp(
            minimumGlowAlpha,
            maximumGlowAlpha,
            pulse
        );

        float scale = Mathf.Lerp(
            1f,
            maximumGlowScale,
            pulse
        );

        Color glowColor = connectedColor;
        glowColor.a = alpha;

        connectionGlowImage.color = glowColor;

        glowRectTransform.localScale =
            originalGlowScale * scale;
    }

    // Called by the question-mark button.
    public void OpenHelpPopup()
    {
        bool isConnected = GetConnectionState();

        if (glassesHelpPopup != null)
        {
            glassesHelpPopup.SetActive(true);
        }

        if (glassesHelpPopupText == null)
        {
            return;
        }

        string message = isConnected
     ? "النظارة متصلة بالجهاز ويمكن استخدامها."
     : "لتوصيل النظارة:\n" +
       "١. استخدم السلك الأسود.\n" +
       "٢. تأكد أن أحد الأطراف متصل بالنظارة.\n" +
       "٣. قم بتوصيل الطرف الآخر بالجوال\n" +
       "في المدخل الذي يحمل رمز النظارة.\n" +
       "٤. تأكد من أن التوصيل ثابت.";
        glassesHelpPopupText.text =
            ArabicSupport.Fix(message, true, true);
    }

    public void CloseHelpPopup()
    {
        if (glassesHelpPopup != null)
        {
            glassesHelpPopup.SetActive(false);
        }
    }

    // Called by the settings arrow.
    public void OpenGlassesSettings()
    {
        if (homePagePanel != null)
        {
            homePagePanel.SetActive(false);
        }

        if (glassesSettingsPanel != null)
        {
            glassesSettingsPanel.SetActive(true);
        }
    }

    public void CloseGlassesSettings()
    {
        if (glassesSettingsPanel != null)
        {
            glassesSettingsPanel.SetActive(false);
        }

        if (homePagePanel != null)
        {
            homePagePanel.SetActive(true);
        }
    }

    // Keeps compatibility with the previous button connection.
    public void OnGlassesWarningPanelClicked()
    {
        OpenHelpPopup();
    }
}