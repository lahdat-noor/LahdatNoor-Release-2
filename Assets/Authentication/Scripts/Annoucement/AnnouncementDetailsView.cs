using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AnnouncementDetailsView : MonoBehaviour
{
    private AnnouncementCard currentAnnouncementCard;
    public AnnouncementCard CurrentAnnouncementCard => currentAnnouncementCard;

    [Header("Announcement Title & Content (Values)")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text contentText;

    
    [Header("Time & Dates (Values Only)")]
    [SerializeField] private TMP_Text creationDateValue;

    [Header("Status & Scheduling Details")]
    [SerializeField] private TMP_Text statusText;

    [Header("Fixed Main Titles")]
    [SerializeField] private TMP_Text mainTitleLabel;
    [SerializeField] private TMP_Text descriptionLabel;
    [SerializeField] private TMP_Text statusInfoLabel;

    [Header("Auto Header Switcher")]
    [SerializeField] private GameObject requestsHeaderGroup;
    [SerializeField] private GameObject requestDetailsHeaderGroup;

    [Header("Action Buttons")]
    [SerializeField] private Button deleteButtonInDetails;
    [SerializeField] private Button editButtonInDetails;

    // 🔥 الحل الجذري الأول: مرجع مباشر للوحة بدلاً من البحث عنها 🔥
    [Header("Main Panels")]
    [SerializeField] private GameObject requestsPanel;

    private void Start()
    {
        if (deleteButtonInDetails != null)
        {
            deleteButtonInDetails.onClick.RemoveAllListeners();
            deleteButtonInDetails.onClick.AddListener(OnDeleteFromDetailsClicked);
        }

        if (editButtonInDetails != null)
        {
            editButtonInDetails.onClick.RemoveAllListeners();
            editButtonInDetails.onClick.AddListener(OnEditFromDetailsClicked);
        }
    }

    private void OnEnable()
    {
        if (currentAnnouncementCard != null)
        {
            DisplayAnnouncement(currentAnnouncementCard);
        }
    }

    public void DisplayAnnouncement(AnnouncementCard card)
    {
        if (card == null) return;
        currentAnnouncementCard = card;


        if (requestsHeaderGroup != null) requestsHeaderGroup.SetActive(false);
        if (requestDetailsHeaderGroup != null) requestDetailsHeaderGroup.SetActive(true);

        if (mainTitleLabel != null) mainTitleLabel.text = ArabicSupport.Fix("عنوان الإعلان");
        if (descriptionLabel != null) descriptionLabel.text = ArabicSupport.Fix("تفاصيل الإعلان");
        if (statusInfoLabel != null) statusInfoLabel.text = ArabicSupport.Fix("تفاصيل النشر");

        if (titleText != null) titleText.text = ArabicSupport.Fix(card.AnnouncementTitle);
        if (contentText != null) contentText.text = ArabicSupport.Fix(card.AnnouncementContent);

        if (creationDateValue != null)
            creationDateValue.text = ArabicSupport.Fix("تاريخ الإنشاء: " + card.CreationDate);

        if (statusText != null)
        {
            if (card.Status == AnnouncementCard.AnnouncementStatus.Scheduled)
            {
                string combinedText = "حالة الإعلان: مجدول\n" + "تاريخ ووقت الجدولة: " + card.ScheduledDate;
                statusText.text = ArabicSupport.Fix(combinedText);
            }
            else
            {
                string combinedText = "حالة الإعلان: منشور\n" + "تاريخ ووقت النشر: " + card.ScheduledDate;
                statusText.text = ArabicSupport.Fix(combinedText);
            }
        }
    }

    private void OnDeleteFromDetailsClicked()
    {
        if (currentAnnouncementCard == null) return;

        DeletePopupController popup = FindObjectOfType<DeletePopupController>(true);
        if (popup != null)
        {
            popup.ShowPopupForCard(currentAnnouncementCard);
        }
        else
        {
            currentAnnouncementCard.ExecuteActualDelete();
            GoBackToRequests();
        }
    }

    private void OnEditFromDetailsClicked()
    {
        if (currentAnnouncementCard == null) return;

        AnnouncementFormView formView = FindObjectOfType<AnnouncementFormView>(true);
        if (formView != null)
        {
            formView.OpenFormForEdit(currentAnnouncementCard);
        }
    }

    public void GoBackToRequests()
    {

        

        if (requestsHeaderGroup != null) requestsHeaderGroup.SetActive(true);
        if (requestDetailsHeaderGroup != null) requestDetailsHeaderGroup.SetActive(false);

        // إخفاء صفحة التفاصيل
        this.gameObject.SetActive(false);

        // 🔥 تشغيل اللوحة الرئيسية مباشرة ومضمونة 100% 🔥
        if (requestsPanel != null)
        {
            requestsPanel.SetActive(true);
        }
        else
        {
            Debug.LogError("عفواً: نسيتي تسحبين لوحة RequestsPanel في الإنسبكتور!");
        }
    }
}