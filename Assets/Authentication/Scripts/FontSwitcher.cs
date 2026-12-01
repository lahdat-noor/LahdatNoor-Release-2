using UnityEngine;
using TMPro;
using RTLTMPro;
using System.Collections;
using UnityEngine.SceneManagement; // مكتبة التنقل بين المشاهد
using UnityEngine.EventSystems;

public static class FooterNavigationState
{
    public static int TabToOpenAfterLoad = -1;
}
public class FontSwitcher : MonoBehaviour


{
    [Header("Global Text Settings")]
    public RTLTextMeshPro targetText;
    public TextMeshProUGUI sizeIndicator;

    [Header("UI Messages")]
    public RTLTextMeshPro messageDisplay;

    [Header("Limits")]
    public float minFontSize = 35f;
    public float maxFontSize = 80f;

    [Header("Font Size Settings")]
    public float currentFontSize = 40f;
    public float step = 5f;

    private string currentHexColor = "#FFFFFF";

    void Start()
    {
        if (Display.displays.Length > 1)
        {
            Display.displays[1].Activate();
        }

        currentFontSize = PlayerPrefs.GetFloat("SavedFontSize", 40f);
        currentHexColor = PlayerPrefs.GetString("SavedFontColor", "#FFFFFF");

        ApplyColorToText(currentHexColor);
        UpdateFontSizeUI();

        if (messageDisplay != null) messageDisplay.text = "";
    }

    // --- الدوال الجديدة للانتقال ---

    // دالة زر "حفظ وخروج" (تُربط بالزر الأيمن)
    public void SaveAndGoToWorshipper()
    {
        StartCoroutine(SaveThenReturnCoroutine());
    }

    private IEnumerator SaveThenReturnCoroutine()
    {
        // 1) نحفظ الإعدادات أولًا
        PlayerPrefs.SetFloat("SavedFontSize", currentFontSize);
        PlayerPrefs.SetString("SavedFontColor", currentHexColor);
        PlayerPrefs.Save();

        Debug.Log("تم الحفظ بنجاح.. سنرجع للبروفايل بنفس مسار الإلغاء");

        // 2) بعد الحفظ نستخدم نفس مسار الرجوع الخاص بالإلغاء
        yield return StartCoroutine(ReturnToHomeCoroutine());
    }

    public void CancelAndGoToProfile()
    {
        StartCoroutine(ReturnToHomeCoroutine());
    }

    private IEnumerator ReturnToHomeCoroutine()
    {
        Debug.Log("تم الإلغاء.. العودة للصفحة الرئيسية");

        EventSystem.current?.SetSelectedGameObject(null);

        ProfileNavigationState.OpenProfileAfterLoad = false;

        yield return null;

        SceneManager.LoadScene("WorshipperHomeScene");
    }

    private IEnumerator ReturnToProfileCoroutine()
    {
        Debug.Log("العودة إلى صفحة البروفايل");

        EventSystem.current?.SetSelectedGameObject(null);

        ProfileNavigationState.OpenProfileAfterLoad = true;

        yield return null;

        SceneManager.LoadScene("WorshipperHomeScene");
    }

   
    private IEnumerator CancelAndReturnCoroutine()
    {
        Debug.Log("تم الإلغاء.. العودة لصفحة البروفايل");

        // نفرغ أي عنصر محدد في الـ UI حتى ما يعلق الضغط بعد الرجوع
        EventSystem.current?.SetSelectedGameObject(null);

        // ننتظر فريم واحد قبل الانتقال
        yield return null;

        ProfileNavigationState.OpenProfileAfterLoad = true;
        SceneManager.LoadScene("WorshipperHomeScene");
    }

    // --- الدوال الحالية (بدون تغيير) ---

    public void ChangeColor(string colorHex)
    {
        currentHexColor = colorHex;
        ApplyColorToText(currentHexColor);
    }

    private void ApplyColorToText(string hex)
    {
        if (ColorUtility.TryParseHtmlString(hex, out Color newColor))
        {
            if (targetText != null) targetText.color = newColor;
        }
    }

    public void IncreaseFontSize()
    {
        if (currentFontSize + step <= maxFontSize)
        {
            currentFontSize += step;
            UpdateFontSizeUI();
        }
        else
        {
            StartCoroutine(ShowTempMessage("وصلت للحد الأقصى!", "red"));
        }
    }

    public void DecreaseFontSize()
    {
        if (currentFontSize - step >= minFontSize)
        {
            currentFontSize -= step;
            UpdateFontSizeUI();
        }
        else
        {
            StartCoroutine(ShowTempMessage("وصلت للحد الأدنى!", "red"));
        }
    }

    void UpdateFontSizeUI()
    {
        if (targetText != null) targetText.fontSize = currentFontSize;
        if (sizeIndicator != null) sizeIndicator.text = currentFontSize.ToString();
    }

    // دالة الحفظ القديمة (اختيارية إذا كنتِ لا تزالين تحتاجينها للزر القديم)
    public void SaveSettings()
    {
        PlayerPrefs.SetFloat("SavedFontSize", currentFontSize);
        PlayerPrefs.SetString("SavedFontColor", currentHexColor);
        PlayerPrefs.Save();
        StartCoroutine(ShowTempMessage("تم حفظ الإعدادات بنجاح", "#00FF00"));
    }

    IEnumerator ShowTempMessage(string msg, string hexColor)
    {
        if (messageDisplay != null)
        {
            messageDisplay.text = $"<color={hexColor}>{msg}</color>";
            messageDisplay.ForceMeshUpdate();
            yield return new WaitForSeconds(1.5f);
            messageDisplay.text = "";
        }
    }
    public void GoToHome()
    {
        StartCoroutine(ReturnToHomeCoroutine());
    }
    public void GoToAnnouncements()
    {
        FooterNavigationState.TabToOpenAfterLoad = 1;
        SceneManager.LoadScene("WorshipperHomeScene");
    }

    public void GoToFavorites()
    {
        FooterNavigationState.TabToOpenAfterLoad = 2;
        SceneManager.LoadScene("WorshipperHomeScene");
    }
}