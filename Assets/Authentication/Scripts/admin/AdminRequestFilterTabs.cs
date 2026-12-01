using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AdminRequestFilterTabs : MonoBehaviour
{
    public enum FilterType
    {
        All,
        Pending,
        Approved,
        Rejected
    }

    [Header("Buttons")]
    [SerializeField] private Button allButton;
    [SerializeField] private Button pendingButton;
    [SerializeField] private Button approvedButton;
    [SerializeField] private Button rejectedButton;

    [Header("Button Texts")]
    [SerializeField] private TMP_Text allText;
    [SerializeField] private TMP_Text pendingText;
    [SerializeField] private TMP_Text approvedText;
    [SerializeField] private TMP_Text rejectedText;

    [Header("Request Cards")]
    [SerializeField] private AdminRequestCard[] requestCards;

    [Header("Tab Colors")]
    [SerializeField]
    private Color selectedBackground =
        new Color32(113, 58, 70, 255);

    [SerializeField]
    private Color normalBackground =
        new Color32(255, 255, 255, 0);

    [SerializeField]
    private Color selectedText =
        new Color32(255, 245, 243, 255);

    [SerializeField]
    private Color normalText =
        new Color32(113, 58, 70, 255);

    // [NEW]
    // يحفظ الفلتر المختار حاليًا،
    // حتى نعيد تطبيقه عند وصول كروت جديدة من قاعدة البيانات.
    private FilterType currentFilter =
        FilterType.All;

    private void Awake()
    {
        allButton.onClick.AddListener(
            () => SelectFilter(FilterType.All)
        );

        pendingButton.onClick.AddListener(
            () => SelectFilter(FilterType.Pending)
        );

        approvedButton.onClick.AddListener(
            () => SelectFilter(FilterType.Approved)
        );

        rejectedButton.onClick.AddListener(
            () => SelectFilter(FilterType.Rejected)
        );

        SelectFilter(FilterType.All);
    }

    private void SelectFilter(
        FilterType selectedFilter)
    {
        // [NEW]
        // حفظ الفلتر المختار لاستخدامه عند تحديث قائمة الكروت.
        currentFilter = selectedFilter;

        UpdateTab(
            allButton,
            allText,
            selectedFilter == FilterType.All
        );

        UpdateTab(
            pendingButton,
            pendingText,
            selectedFilter == FilterType.Pending
        );

        UpdateTab(
            approvedButton,
            approvedText,
            selectedFilter == FilterType.Approved
        );

        UpdateTab(
            rejectedButton,
            rejectedText,
            selectedFilter == FilterType.Rejected
        );

        FilterCards(selectedFilter);
    }

    private void UpdateTab(
        Button button,
        TMP_Text text,
        bool isSelected)
    {
        // [NEW]
        // حماية من الخطأ إذا لم يتم ربط زر أو نص في Inspector.
        if (button == null || text == null)
        {
            return;
        }

        button.image.color =
            isSelected
                ? selectedBackground
                : normalBackground;

        text.color =
            isSelected
                ? selectedText
                : normalText;
    }

    private void FilterCards(
        FilterType filter)
    {
        // [NEW]
        // حماية في حال لم يتم إرسال الكروت بعد.
        if (requestCards == null)
        {
            return;
        }

        foreach (AdminRequestCard card
                 in requestCards)
        {
            // [NEW]
            // تجاهل أي عنصر فارغ داخل المصفوفة.
            if (card == null)
            {
                continue;
            }

            bool shouldShow =
                filter == FilterType.All ||
                (
                    filter == FilterType.Pending &&
                    card.Status ==
                    AdminRequestCard.RequestStatus.Pending
                ) ||
                (
                    filter == FilterType.Approved &&
                    card.Status ==
                    AdminRequestCard.RequestStatus.Approved
                ) ||
                (
                    filter == FilterType.Rejected &&
                    card.Status ==
                    AdminRequestCard.RequestStatus.Rejected
                );

            card.gameObject.SetActive(shouldShow);
        }
    }

    // [NEW]
    // يستقبل جميع الكروت الحقيقية التي تم إنشاؤها
    // من بيانات جدول mosque_request.
    public void SetRequestCards(
        AdminRequestCard[] databaseRequestCards)
    {
        // [NEW]
        // تخزين الكروت الجديدة بدل الكروت التجريبية القديمة.
        requestCards =
            databaseRequestCards ??
            new AdminRequestCard[0];

        // [NEW]
        // إعادة تطبيق الفلتر المختار حاليًا
        // مباشرة على الكروت الجديدة.
        FilterCards(currentFilter);
    }
}