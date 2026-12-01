using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class KhatmahSurahRowUI : MonoBehaviour
{
    [Header("Surah")]
    [SerializeField] private RTLTMPro.RTLTextMeshPro surahNameText;
    [SerializeField] private RTLTMPro.RTLTextMeshPro surahNumberText;
    [SerializeField] private Image selectedIcon;
    [SerializeField] private Button surahButton;

    [Header("Ayah Input")]
    [SerializeField] private GameObject ayahInputRow;
    [SerializeField] private TMP_InputField ayahInputField;
    [SerializeField] private GameObject ayahErrorRow;
    [SerializeField] private RTLTMPro.RTLTextMeshPro ayahErrorText;
    [SerializeField] private TMP_Text ayahErrorRangeText;

    [Header("Disabled")]
    [SerializeField] private CanvasGroup canvasGroup;

    public int SurahNumber { get; private set; }
    public string SurahName { get; private set; }

    private KhatmahStartPointPickerUI picker;
    private int maxAyahCount = 1;
    private bool suppressInputCallback;

    private LayoutElement expandedRowLayout;
    private float originalPreferredHeight;
    private bool errorExpanded;

    public void Setup(
        int surahNumber,
        string surahName,
        KhatmahStartPointPickerUI ownerPicker)
    {
        SurahNumber = surahNumber;
        SurahName = surahName;
        picker = ownerPicker;

        if (surahNameText != null)
            surahNameText.text = KhatmahCardUI.FormatSurahName(surahName);

        if (surahNumberText != null)
            surahNumberText.text = ToArabicDigits(surahNumber.ToString());

        DatabaseManager databaseManager =
            FindFirstObjectByType<DatabaseManager>();

        if (databaseManager != null)
            maxAyahCount = databaseManager.GetAyahCount(SurahNumber);

        if (surahButton != null)
        {
            surahButton.onClick.RemoveAllListeners();
            surahButton.onClick.AddListener(OnSurahPressed);
        }

        if (ayahInputField != null)
        {
            ayahInputField.onValueChanged.RemoveAllListeners();
            ayahInputField.onValueChanged.AddListener(OnAyahInputChanged);

            ayahInputField.contentType = TMP_InputField.ContentType.Custom;
            ayahInputField.lineType = TMP_InputField.LineType.SingleLine;
            ayahInputField.keyboardType = TouchScreenKeyboardType.NumberPad;
            ayahInputField.characterValidation = TMP_InputField.CharacterValidation.None;
            ayahInputField.characterLimit = 3;
            ayahInputField.onValidateInput = ValidateDigit;
            ayahInputField.onEndEdit.RemoveListener(FormatAyahAfterEdit);
            ayahInputField.onEndEdit.AddListener(FormatAyahAfterEdit);
        }

        if (ayahErrorText != null)
            ayahErrorText.gameObject.SetActive(false);

        ResetTemporarySelection();
    }

    private void OnSurahPressed()
    {
        if (picker != null)
            picker.SelectSurahRow(this);
    }

    public void OpenDropdown()
    {
        OpenDropdown(1);
    }

    public void OpenDropdown(int ayahNumber)
    {
        HideError();

        if (ayahInputRow != null)
            ayahInputRow.SetActive(true);

        RefreshSelectedAyah(ayahNumber);
        ValidateAyah(ayahNumber);
    }

    public void CloseDropdown()
    {
        HideError();

        if (ayahInputRow != null)
            ayahInputRow.SetActive(false);
    }

    private void OnAyahInputChanged(string value)
    {
        if (suppressInputCallback)
            return;

        if (string.IsNullOrWhiteSpace(value))
        {
            ShowSimpleError("أدخلي رقم الآية");
            return;
        }

        if (!TryReadAyahNumber(value, out int ayahNumber))
        {
            ShowSimpleError("رقم غير صحيح");
            return;
        }

        ValidateAyah(ayahNumber);
    }

    private static char ValidateDigit(string value, int index, char digit) =>
        digit >= '0' && digit <= '9' || digit >= '٠' && digit <= '٩' ? digit : '\0';

    private bool TryReadAyahNumber(string value, out int ayahNumber)
    {
        ayahNumber = 0;
        return !string.IsNullOrEmpty(value) && value.Length <= 3 &&
            int.TryParse(NormalizeDigits(value), System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture, out ayahNumber);
    }

    private void FormatAyahAfterEdit(string value)
    {
        if (TryReadAyahNumber(value, out int ayahNumber) && IsAyahInRange(ayahNumber))
            ayahInputField.SetTextWithoutNotify(ToArabicDigits(value));
    }

    internal bool IsAyahInRange(int ayahNumber) => ayahNumber >= 1 && ayahNumber <= maxAyahCount;

    private void ValidateAyah(int ayahNumber)
    {
        if (!IsAyahInRange(ayahNumber))
        {
            ShowRangeError();
            return;
        }

        HideError();
        SelectAyah(ayahNumber);
    }

    public void SelectAyah(int ayahNumber)
    {
        if (picker != null)
            picker.SelectAyah(this, ayahNumber);
    }

    public void RefreshSelectedAyah(int selectedAyah)
    {
        suppressInputCallback = true;

        if (ayahInputField != null)
        {
            ayahInputField.SetTextWithoutNotify(selectedAyah > 0
                ? ToArabicDigits(selectedAyah.ToString())
                : "");
        }

        suppressInputCallback = false;

        if (selectedAyah <= 0)
            HideError();
    }

    public void SetSelected(bool selected)
    {
        if (selectedIcon != null)
            selectedIcon.gameObject.SetActive(selected);
    }

    public void SetDisabled(bool disabled)
    {
        if (surahButton != null)
            surahButton.interactable = !disabled;

        if (canvasGroup != null)
            canvasGroup.alpha = disabled ? 0.45f : 1f;

        if (disabled)
        {
            SetSelected(false);
            CloseDropdown();
        }
    }

    private void ShowRangeError()
    {
        ShowAyahError(
            "أدخلي رقم آية من ١ إلى " +
            ToArabicDigits(maxAyahCount.ToString())
        );
    }

    private void ShowSimpleError(string message)
    {
        ShowAyahError(message);
    }

    private void ShowAyahError(string message)
    {
        if (picker != null)
            picker.InvalidateAyahSelection(this);

        if (ayahErrorText != null)
            ayahErrorText.gameObject.SetActive(false);

        if (ayahErrorRow == null || ayahErrorRangeText == null)
            return;

        // نعيد الارتفاع السابق قبل قياس الرسالة الجديدة.
        HideError();

        ayahErrorRow.SetActive(true);
        ayahErrorRangeText.gameObject.SetActive(true);

        if (ayahErrorRangeText is RTLTMPro.RTLTextMeshPro rtlText)
        {
            rtlText.text = message;
        }
        else
        {
            ayahErrorRangeText.isRightToLeftText = false;
            ayahErrorRangeText.text =
                ArabicSupport.Fix(message, false, true);
        }

        FixErrorTextWidth();

        RectTransform textRect = ayahErrorRangeText.rectTransform;

        // نحسب الارتفاع باستخدام عرض النص بعد تصحيحه.
        float textHeight = ayahErrorRangeText.GetPreferredValues(
            ayahErrorRangeText.text,
            Mathf.Max(1f, textRect.rect.width),
            Mathf.Infinity
        ).y;

        LayoutElement errorLayout =
            ayahErrorRow.GetComponent<LayoutElement>();

        if (errorLayout == null)
            errorLayout = ayahErrorRow.AddComponent<LayoutElement>();

        errorLayout.minHeight = textHeight;
        errorLayout.preferredHeight = textHeight;

        Canvas.ForceUpdateCanvases();

        expandedRowLayout = GetComponent<LayoutElement>();

        if (expandedRowLayout == null)
            expandedRowLayout = gameObject.AddComponent<LayoutElement>();

        originalPreferredHeight = expandedRowLayout.preferredHeight;

        RectTransform rowRect = (RectTransform)transform;
        RectTransform errorRect =
            (RectTransform)ayahErrorRow.transform;

        float currentHeight = Mathf.Max(
            rowRect.rect.height,
            LayoutUtility.GetPreferredHeight(rowRect)
        );

        float errorHeight = Mathf.Max(
            errorRect.rect.height,
            textHeight
        );

        expandedRowLayout.preferredHeight =
            currentHeight + errorHeight;

        errorExpanded = true;

        LayoutRebuilder.MarkLayoutForRebuild(rowRect);
    }

    private void FixErrorTextWidth()
    {
        RectTransform errorRect =
            (RectTransform)ayahErrorRow.transform;

        VerticalLayoutGroup parentLayout =
            errorRect.parent.GetComponent<VerticalLayoutGroup>();

        if (parentLayout != null)
        {
            parentLayout.childControlWidth = true;
            parentLayout.childForceExpandWidth = true;
        }

        // صار صف الخطأ يحتوي نصًا واحدًا ممتدًا.
        HorizontalLayoutGroup horizontalLayout =
            ayahErrorRow.GetComponent<HorizontalLayoutGroup>();

        if (horizontalLayout != null)
            horizontalLayout.enabled = false;

        RectTransform textRect = ayahErrorRangeText.rectTransform;

        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        ayahErrorRangeText.alignment =
            TextAlignmentOptions.MidlineRight;

        ayahErrorRangeText.raycastTarget = false;

        LayoutRebuilder.ForceRebuildLayoutImmediate(
            (RectTransform)errorRect.parent
        );
    }

    private void HideError()
    {
        if (ayahErrorRow != null)
            ayahErrorRow.SetActive(false);

        if (errorExpanded && expandedRowLayout != null)
            expandedRowLayout.preferredHeight = originalPreferredHeight;

        errorExpanded = false;

        LayoutRebuilder.MarkLayoutForRebuild(
            (RectTransform)transform
        );
    }

    private string NormalizeDigits(string value)
    {
        return value
            .Replace('٠', '0')
            .Replace('١', '1')
            .Replace('٢', '2')
            .Replace('٣', '3')
            .Replace('٤', '4')
            .Replace('٥', '5')
            .Replace('٦', '6')
            .Replace('٧', '7')
            .Replace('٨', '8')
            .Replace('٩', '9');
    }

    private string ToArabicDigits(string value)
    {
        return value
            .Replace('0', '٠')
            .Replace('1', '١')
            .Replace('2', '٢')
            .Replace('3', '٣')
            .Replace('4', '٤')
            .Replace('5', '٥')
            .Replace('6', '٦')
            .Replace('7', '٧')
            .Replace('8', '٨')
            .Replace('9', '٩');
    }

    public void ResetTemporarySelection()
    {
        SetSelected(false);
        RefreshSelectedAyah(-1);
        CloseDropdown();
    }
}
