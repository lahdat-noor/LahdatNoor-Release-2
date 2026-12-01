using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using RTLTMPro;

/// <summary>
/// Builds an approved-khatmah popup entirely at runtime.
/// Attach to an EMPTY GameObject underneath the scene's Canvas.
/// No existing setup popup or card needs to be duplicated or changed.
/// UI creation does not save/delete any data.
/// </summary>
public class KhatmahApprovedPopupBuilder : MonoBehaviour
{
    [Header("Arabic Text")]
    [SerializeField] private TMP_FontAsset arabicFont;

    [Header("Popup Actions")]
    [SerializeField] private UnityEvent onDeleteRequested = new UnityEvent();

    [Header("Colors")]
    [SerializeField] private Color burgundy = new Color32(100, 47, 58, 255);
    [SerializeField] private Color background = new Color32(251, 248, 247, 255);
    [SerializeField] private Color muted = new Color32(105, 92, 95, 255);

    private GameObject overlay;
    private RTLTextMeshPro titleText;
    private RTLTextMeshPro periodText;
    private RTLTextMeshPro prayersText;
    private RTLTextMeshPro tasleemText;
    private RTLTextMeshPro readingText;
    private Action deleteCallback;

    private void Awake()
    {
        Build();
        Hide();
    }

    public void Show(
        int khatmahNumber,
        int startDay,
        int endDay,
        IEnumerable<string> selectedPrayers,
        int taraweehTasleems,
        int qiyamTasleems,
        string startSurahName,
        int startAyah,
        Action onConfirmedDeleteRequest = null)
    {
        if (overlay == null) Build();
        deleteCallback = onConfirmedDeleteRequest;

        titleText.text = "الختمة " + ArabicDigits(khatmahNumber);
        periodText.text = ArabicDigits(startDay) + " – " + ArabicDigits(endDay) + " رمضان";

        var prayers = selectedPrayers == null
            ? new List<string>()
            : selectedPrayers.Select(ArabicPrayerName).ToList();
        prayersText.text = prayers.Count == 0 ? "—" : string.Join("، ", prayers);

        var counts = new List<string>();
        if (prayers.Contains("التراويح"))
            counts.Add("التراويح: " + ArabicDigits(taraweehTasleems));
        if (prayers.Contains("القيام"))
            counts.Add("القيام: " + ArabicDigits(qiyamTasleems));
        tasleemText.text = counts.Count == 0 ? "لا ينطبق" : string.Join(" | ", counts);

        readingText.text = "سورة " + (string.IsNullOrWhiteSpace(startSurahName) ? "—" : startSurahName)
            + " – الآية " + ArabicDigits(startAyah);

        overlay.SetActive(true);
        overlay.transform.SetAsLastSibling();
    }

    public void Hide()
    {
        if (overlay != null) overlay.SetActive(false);
    }

    private void Build()
    {
        if (overlay != null) return;
        var ownRect = transform as RectTransform;
        if (ownRect != null) Stretch(ownRect);
        if (arabicFont == null)
            Debug.LogWarning("[KhatmahApprovedPopup] Assign Arabic Font in Inspector for correct rendering.", this);

        overlay = new GameObject("ApprovedOverlay", typeof(RectTransform), typeof(Image));
        overlay.transform.SetParent(transform, false);
        var overlayRect = (RectTransform)overlay.transform;
        Stretch(overlayRect);
        overlay.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);

        var card = new GameObject("ApprovedPopupCard", typeof(RectTransform), typeof(Image));
        card.transform.SetParent(overlay.transform, false);
        var cardRect = (RectTransform)card.transform;
        cardRect.anchorMin = cardRect.anchorMax = new Vector2(.5f, .5f);
        cardRect.pivot = new Vector2(.5f, .5f);
        cardRect.sizeDelta = new Vector2(680, 710);
        card.GetComponent<Image>().color = background;

        // Larger Arabic type and tighter visual hierarchy for phone layouts.
        titleText = AddText(card.transform, "TitleText", 45, -35, 430, 80, 52, burgundy, TextAlignmentOptions.Right);
        AddText(card.transform, "BadgeText", -245, -40, 135, 76, 35,
            new Color32(22, 122, 80, 255), TextAlignmentOptions.Center).text = "معتمدة";

        AddRow(card.transform, "PeriodRow", 140, "الفترة", out periodText);
        AddRow(card.transform, "PrayersRow", 235, "الصلوات", out prayersText);
        AddRow(card.transform, "TasleemRow", 330, "عدد التسليمات", out tasleemText);
        AddRow(card.transform, "StartReadingRow", 425, "بداية القراءة", out readingText);

        var infoBox = new GameObject("InfoBackground", typeof(RectTransform), typeof(Image));
        infoBox.transform.SetParent(card.transform, false);
        var infoRect = (RectTransform)infoBox.transform;
        infoRect.anchorMin = infoRect.anchorMax = new Vector2(.5f, 1f);
        infoRect.pivot = new Vector2(.5f, 1f);
        infoRect.anchoredPosition = new Vector2(0, -545);
        infoRect.sizeDelta = new Vector2(600, 76);
        infoBox.GetComponent<Image>().color = new Color32(239, 234, 232, 255);
        AddText(infoBox.transform, "InfoText", 0, -6, 580, 68, 29, muted, TextAlignmentOptions.Center)
            .text = "تم تحميل الختمة وتوزيع قراءاتها على جدول الصلوات";

        var deleteButton = MakeButton(card.transform, "DeleteKhatmahButton", "حذف الختمة", 0, -626, 390, 68);
        deleteButton.onClick.AddListener(() =>
        {
            // Ask the owning screen to show its delete-confirmation popup.
            // Never delete anything or hide the summary just because this button was pressed.
            onDeleteRequested?.Invoke();
            if (deleteCallback != null) deleteCallback();
            else Debug.LogWarning("[KhatmahApprovedPopup] Wire delete confirmation before using this button.", this);
        });

        var close = MakeButton(card.transform, "CloseButton", "×", -300, -35, 56, 56);
        close.onClick.AddListener(Hide);
    }

    private void AddRow(Transform parent, string name, float topOffset, string label, out RTLTextMeshPro value)
    {
        var row = new GameObject(name, typeof(RectTransform));
        row.transform.SetParent(parent, false);
        var rect = (RectTransform)row.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1f);
        rect.pivot = new Vector2(.5f, 1f);
        rect.anchoredPosition = new Vector2(0, -topOffset);
        rect.sizeDelta = new Vector2(600, 86);

        // Value on the left, Arabic label on the right.
        AddText(row.transform, "LabelText", 179, 0, 225, 83, 39, muted, TextAlignmentOptions.Right).text = label;
        value = AddText(row.transform, "ValueText", -122, 0, 360, 83, 41, burgundy, TextAlignmentOptions.Left);
    }

    private RTLTextMeshPro AddText(Transform parent, string name, float x, float y, float width, float height,
        float size, Color color, TextAlignmentOptions alignment)
    {
        var obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        var rt = (RectTransform)obj.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(.5f, 1f);
        rt.pivot = new Vector2(.5f, 1f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(width, height);
        var txt = obj.AddComponent<RTLTextMeshPro>();
        if (arabicFont != null) txt.font = arabicFont;
        txt.fontSize = size;
        txt.color = color;
        txt.alignment = alignment;
        txt.enableWordWrapping = true;
        txt.raycastTarget = false;
        return txt;
    }

    private Button MakeButton(Transform parent, string name, string label, float x, float y, float width, float height)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);
        var rect = (RectTransform)obj.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1f);
        rect.pivot = new Vector2(.5f, 1f);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);
        obj.GetComponent<Image>().color = burgundy;
        var btn = obj.GetComponent<Button>();
        var buttonLabel = AddText(obj.transform, "Text", 0, 0, width - 10, height, 36,
            Color.white, TextAlignmentOptions.Center);
        var labelRect = (RectTransform)buttonLabel.transform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;
        buttonLabel.text = label;
        return btn;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private static string ArabicDigits(int number)
    {
        return number.ToString().Replace('0', '٠').Replace('1', '١').Replace('2', '٢')
            .Replace('3', '٣').Replace('4', '٤').Replace('5', '٥').Replace('6', '٦')
            .Replace('7', '٧').Replace('8', '٨').Replace('9', '٩');
    }

    private static string ArabicPrayerName(string name)
    {
        switch (name)
        {
            case "Fajr": return "الفجر";
            case "Dhuhr": return "الظهر";
            case "Asr": return "العصر";
            case "Maghrib": return "المغرب";
            case "Isha": return "العشاء";
            case "Taraweeh": return "التراويح";
            case "Qiyam": return "القيام";
            default: return name;
        }
    }
}
