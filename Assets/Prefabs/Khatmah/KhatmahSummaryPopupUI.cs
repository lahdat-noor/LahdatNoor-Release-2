using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using RTLTMPro;

public class KhatmahSummaryPopupUI : MonoBehaviour
{
    public enum PopupMode { ConfirmDownload, ViewOnly, Delete }

    [Serializable]
    public class SummaryCard
    {
        public GameObject root;
        public TMP_Text titleText;
        public TMP_Text summaryText;
        public Button actionButton;
        public TMP_Text actionText;
        public Image actionBackground;
    }

    [Header("Popup")]
    [SerializeField] private GameObject popupRoot;
    [SerializeField] private Button closeButton;

    [Header("Three Cards")]
    [SerializeField] private SummaryCard[] cards = new SummaryCard[3];

    [Header("Download Confirmation")]
    [SerializeField] private GameObject bottomActions;
    [SerializeField] private Button confirmButton;
    [SerializeField] private Button cancelButton;

    [Header("Colors")]
    [SerializeField] private Color readingColor = new Color32(115, 58, 69, 255);
    [SerializeField] private Color warningColor = new Color32(195, 125, 45, 255);
    [SerializeField] private Color deleteColor = new Color32(180, 65, 65, 255);

    private Action confirmCallback;
    private readonly Action[] cardCallbacks = new Action[3];

    private void Awake()
    {
        if (closeButton != null) closeButton.onClick.AddListener(Hide);
        if (cancelButton != null) cancelButton.onClick.AddListener(Hide);
        if (confirmButton != null) confirmButton.onClick.AddListener(Confirm);
        if (cards == null) return;
        for (int i = 0; i < cards.Length && i < cardCallbacks.Length; i++)
        {
            int index = i;
            if (cards[i] != null && cards[i].actionButton != null)
                cards[i].actionButton.onClick.AddListener(() => cardCallbacks[index]?.Invoke());
        }
    }

    public void Begin(PopupMode mode, Action onConfirm = null)
    {
        confirmCallback = onConfirm;
        if (bottomActions != null)
            bottomActions.SetActive(mode == PopupMode.ConfirmDownload);
        for (int i = 0; i < cardCallbacks.Length; i++) cardCallbacks[i] = null;
        if (cards != null)
            foreach (SummaryCard card in cards)
                if (card != null && card.root != null) card.root.SetActive(false);

        if (popupRoot != null)
        {
            // Reuse the existing Inspector-built header and hide the obsolete hint.
            Transform header = popupRoot.transform.Find("PopupCard/HeaderRow/TitleText");
            if (header != null)
                SetArabicText(header.GetComponent<TMP_Text>(),
                    mode == PopupMode.ConfirmDownload ? "تأكيد تحميل الختمات" : "الختمات المحمّلة");
            Transform hint = popupRoot.transform.Find("PopupCard/DistributionHintText");
            if (hint != null) hint.gameObject.SetActive(false);
            popupRoot.SetActive(true);
            popupRoot.transform.SetAsLastSibling();
        }
    }

    public void SetCard(int index, string title, string summary, string actionLabel,
        bool deleteMode, bool showReadingWarning, Action onDelete = null)
    {
        if (cards == null || index < 0 || index >= cards.Length || index >= cardCallbacks.Length) return;
        SummaryCard card = cards[index];
        if (card == null || card.root == null) return;
        card.root.SetActive(true);
        SetArabicText(card.titleText, title);
        SetArabicText(card.summaryText, summary);
        SetArabicText(card.actionText, actionLabel);
        cardCallbacks[index] = deleteMode ? onDelete : null;
        if (card.actionButton != null)
        {
            card.actionButton.gameObject.SetActive(deleteMode || !string.IsNullOrWhiteSpace(actionLabel));
            card.actionButton.transition = Selectable.Transition.None;
            card.actionButton.interactable = deleteMode && onDelete != null;
        }
        if (card.actionBackground != null)
            card.actionBackground.color = deleteMode ? deleteColor : showReadingWarning ? warningColor : readingColor;
        LayoutSummaryCard(card);
    }

    private static void LayoutSummaryCard(SummaryCard card)
    {
        if (!(card.root.transform is RectTransform root) || card.titleText == null ||
            card.summaryText == null || card.actionButton == null)
            return;

        var layout = card.root.GetComponent<VerticalLayoutGroup>();
        if (layout == null)
        {
            layout = card.root.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(24, 24, 20, 20);
            layout.spacing = 12f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
        }

        layout.enabled = true;
        foreach (Transform child in root)
        {
            if (child == card.titleText.transform || child == card.summaryText.transform ||
                child == card.actionButton.transform)
                continue;

            var decoration = child.GetComponent<LayoutElement>();
            if (decoration == null)
                decoration = child.gameObject.AddComponent<LayoutElement>();
            decoration.ignoreLayout = true;
        }

        card.titleText.transform.SetSiblingIndex(0);
        card.summaryText.transform.SetSiblingIndex(1);
        card.actionButton.transform.SetSiblingIndex(2);
        card.summaryText.textWrappingMode = TextWrappingModes.Normal;
        card.summaryText.overflowMode = TextOverflowModes.Overflow;

        var buttonLayout = card.actionButton.GetComponent<LayoutElement>();
        if (buttonLayout == null)
        {
            buttonLayout = card.actionButton.gameObject.AddComponent<LayoutElement>();
            buttonLayout.minHeight = 88f;
        }

        LayoutRebuilder.MarkLayoutForRebuild(root);
    }

    private void Confirm()
    {
        Action callback = confirmCallback;
        Hide();
        callback?.Invoke();
    }

    public void Hide()
    {
        confirmCallback = null;
        for (int i = 0; i < cardCallbacks.Length; i++) cardCallbacks[i] = null;
        if (popupRoot != null) popupRoot.SetActive(false);
    }
    public bool IsOpen =>
    popupRoot != null && popupRoot.activeInHierarchy;
    private static void SetArabicText(TMP_Text target, string value)
    {
        if (target == null) return;
        value = value ?? "";
        if (target is RTLTextMeshPro rtlText) { rtlText.text = value; return; }
        target.isRightToLeftText = false;
        target.text = ArabicSupport.Fix(value, false, true);
    }
}
