using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public class AnnouncementCard : MonoBehaviour
{
    public enum AnnouncementStatus
    {
        Published,
        Scheduled
    }

    public enum MockAnnouncementType
    {
        Custom,
        Maintenance,
        Competition,
        Lecture
    }

    [Header("Mock Data")]
    [SerializeField] private bool useMockData = true;
    [SerializeField] private MockAnnouncementType mockType;

    [Header("UI Text Components")]
    [SerializeField] private TMP_Text cardTitleText;
    [SerializeField] private TMP_Text cardContentText;
    [SerializeField] private TMP_Text cardDateText;

    [Header("Announcement Data")]
    [SerializeField] private string announcementId;
    [SerializeField] private string announcementTitle;
    [SerializeField] private string announcementContent;
    [SerializeField] private string creationDate;
    [SerializeField] private string scheduledDate;
    [SerializeField] private string rawPublishDateStr;
    [SerializeField] private bool isEditedInDB = false;

    [Header("Status Badge UI")]
    [SerializeField] private AnnouncementStatus status;
    [SerializeField] private Image statusBadge;
    [SerializeField] private TMP_Text statusText;

    [Header("Actions Buttons")]
    [SerializeField] private Button editButton;
    [SerializeField] private Button deleteButton;

    [Header("Navigation & Details")]
    [SerializeField] private AdminPanelNavigator navigator;
    [SerializeField] private AnnouncementDetailsView detailsView;

    private DateTime internalPublishDateTime;
    private bool isTimeParsedForUpdate = false;

    public string AnnouncementId => announcementId;
    public string AnnouncementTitle => announcementTitle;
    public string AnnouncementContent => announcementContent;
    public string CreationDate => creationDate;
    public string ScheduledDate => scheduledDate;
    public string RawPublishDateStr => rawPublishDateStr;
    public DateTime InternalPublishDateTime => internalPublishDateTime;
    public bool IsEdited => isEditedInDB;
    public AnnouncementStatus Status => status;

    public DateTime GetCreationDateTime()
    {
        if (DateTime.TryParse(creationDate, out DateTime parsedDate))
        {
            return parsedDate;
        }

        return DateTime.MinValue;
    }




    private void Start()
    {
        if (useMockData)
        {
            ApplyMockData();
        }

        SetupActionButtons();
        SetupCardClickable(); // 💡 تفعيل الضغط على البطاقة بالكامل لفتح التفاصيل
        UpdateStatusUI();
    }

    private void SetupCardClickable()
    {
        // التحقق من وجود مكون Button على نفس كائن البطاقة لجعله قابلاً للضغط
        Button cardButton = GetComponent<Button>();
        if (cardButton == null)
        {
            // إذا لم يكن موجوداً، نقوم بإضافته برمجياً لتجنب نسيانه في الـ Inspector
            cardButton = gameObject.AddComponent<Button>();
        }

        cardButton.onClick.RemoveAllListeners();
        cardButton.onClick.AddListener(() =>
        {
            OpenDetails(); // استدعاء دالة فتح التفاصيل عند الضغط على البطاقة
        });
    }

    private void SetupActionButtons()
    {
        if (deleteButton != null)
        {
            deleteButton.onClick.RemoveAllListeners();
            deleteButton.onClick.AddListener(OnDeleteClicked);
        }

        if (editButton != null)
        {
            editButton.onClick.RemoveAllListeners();
            editButton.onClick.AddListener(OnEditClicked);
        }
    }

    private void Update()
    {
        if (status == AnnouncementStatus.Scheduled && isTimeParsedForUpdate)
        {
            if (DateTime.Now >= internalPublishDateTime)
            {
                status = AnnouncementStatus.Published;

                string timeFormat = internalPublishDateTime.ToString("yyyy/MM/dd - hh:mm");
                string amPmMarker = internalPublishDateTime.ToString("tt");
                scheduledDate = timeFormat + (amPmMarker.ToUpper() == "AM" || amPmMarker.Contains("ص") ? " ص" : " م");

                UpdateStatusUI();

                AnnouncementFilterTabs filterTabs = FindObjectOfType<AnnouncementFilterTabs>();
                if (filterTabs != null)
                {
                    filterTabs.SortAndRefreshCards();
                }

                Debug.Log($"[تحديث تلقائي] الإعلان '{announcementTitle}' تحول إلى منشور!");
            }
        }
    }

    private void ApplyMockData()
    {
        switch (mockType)
        {
            case MockAnnouncementType.Maintenance:
                announcementId = "mock-id-1";
                announcementTitle = "صيانة مكيفات المسجد";
                announcementContent = "نحيطكم علماً بأنه سيتم إغلاق نظام التكييف مؤقتاً لإجراء الصيانة الدورية.";
                creationDate = "2026/07/08";
                rawPublishDateStr = "2026-07-15 04:40:00";
                scheduledDate = "2026/07/15 - 04:40 ص";
                isTimeParsedForUpdate = DateTime.TryParse(rawPublishDateStr, out internalPublishDateTime);
                break;

            case MockAnnouncementType.Competition:
                announcementId = "mock-id-2";
                announcementTitle = "مسابقة حفظ القرآن الكريم";
                announcementContent = "تعلن إدارة المسجد عن بدء التسجيل في مسابقة حفظ القرآن السنوية لجميع الأعمار.";
                creationDate = "2026/07/07";
                rawPublishDateStr = "2026-07-15 16:00:00";
                scheduledDate = "2026/07/15 - 04:00 م";
                isTimeParsedForUpdate = DateTime.TryParse(rawPublishDateStr, out internalPublishDateTime);
                break;

            case MockAnnouncementType.Lecture:
                announcementId = "mock-id-3";
                announcementTitle = "محاضرة بعد صلاة العشاء";
                announcementContent = "ندعوكم لحضور محاضرة إيمانية بعنوان رحلة اليقين لفضيلة الشيخ بعد صلاة العشاء.";
                creationDate = "2026/07/05";
                rawPublishDateStr = "";
                scheduledDate = "";
                isTimeParsedForUpdate = false;
                break;

            case MockAnnouncementType.Custom:
                break;
        }

        if (cardTitleText != null) cardTitleText.text = ArabicSupport.Fix(announcementTitle);
        if (cardContentText != null) cardContentText.text = ArabicSupport.Fix(announcementContent);
    }

    public void OpenDetails()
    {
        if (detailsView != null)
        {
            detailsView.gameObject.SetActive(true);
            detailsView.DisplayAnnouncement(this);
        }
        else
        {
            AnnouncementDetailsView autoFind = FindObjectOfType<AnnouncementDetailsView>(true);
            if (autoFind != null)
            {
                autoFind.gameObject.SetActive(true);
                autoFind.DisplayAnnouncement(this);
            }
        }

        if (navigator != null)
        {
            navigator.ShowRequestDetailsPanel();
        }
    }

    public string GetStatusArabicText()
    {
        return status == AnnouncementStatus.Published ? "منشور" : "مجدول";
    }

    private void UpdateStatusUI()
    {
        if (statusBadge == null || statusText == null) return;

        if (cardTitleText != null) cardTitleText.text = ArabicSupport.Fix(announcementTitle);

        // 💡 التعديل هنا: كلمة (معدّل) تظهر فقط إذا كان الإعلان منشوراً بالفعل وليس مجدولاً
        string editedLabel = (status == AnnouncementStatus.Published && isEditedInDB) ? " (معدّل)" : "";

        if (status == AnnouncementStatus.Published)
        {
            statusText.text = ArabicSupport.Fix("منشور");
            statusBadge.color = new Color32(221, 243, 223, 255);
            statusText.color = new Color32(74, 155, 87, 255);

            if (cardDateText != null)
            {
                cardDateText.alignment = TextAlignmentOptions.Right;
                string line1 = "تاريخ الإنشاء: " + creationDate + editedLabel;
                string line2 = string.IsNullOrEmpty(scheduledDate) ? "" : "تاريخ النشر: " + scheduledDate;
                cardDateText.text = ArabicSupport.Fix(line1) + (string.IsNullOrEmpty(line2) ? "" : "\n" + ArabicSupport.Fix(line2));
            }
        }
        else if (status == AnnouncementStatus.Scheduled)
        {
            statusText.text = ArabicSupport.Fix("مجدول");
            statusBadge.color = new Color32(255, 238, 185, 255);
            statusText.color = new Color32(215, 154, 43, 255);

            if (cardDateText != null)
            {
                cardDateText.alignment = TextAlignmentOptions.Right;
                // في حالة المجدول لن تظهر كلمة (معدّل) أبداً لان editedLabel ستكون فارغة
                string line1 = "تاريخ الإنشاء: " + creationDate;
                string line2 = "مجدول لـ: " + scheduledDate;
                cardDateText.text = ArabicSupport.Fix(line1) + "\n" + ArabicSupport.Fix(line2);
            }
        }

        if (cardContentText != null)
        {
            cardContentText.text = ArabicSupport.Fix(GetTruncatedContent(announcementContent));
        }
    }
    private string GetTruncatedContent(string fullContent)
    {
        if (string.IsNullOrEmpty(fullContent)) return "";
        int maxCharacters = 45;
        if (fullContent.Length > maxCharacters)
        {
            return fullContent.Substring(0, maxCharacters) + "...";
        }
        return fullContent;
    }

    public void SetupCardFromDB(string id, string title, string content, DateTime creationTime, bool isScheduledInDB, string publishDateStr, bool isEditedFromDB = false)
    {
        useMockData = false;
        announcementId = id;
        announcementTitle = title;
        announcementContent = content;
        isEditedInDB = isEditedFromDB;
        rawPublishDateStr = publishDateStr;

        creationDate = creationTime != DateTime.MinValue ? creationTime.ToString("yyyy/MM/dd") : creationDate;

        isTimeParsedForUpdate = DateTime.TryParse(publishDateStr, out internalPublishDateTime);

        if (isTimeParsedForUpdate)
        {
            string timeFormat = internalPublishDateTime.ToString("yyyy/MM/dd - hh:mm");
            string amPmMarker = internalPublishDateTime.ToString("tt");
            scheduledDate = timeFormat + (amPmMarker.ToUpper() == "AM" || amPmMarker.Contains("ص") ? " ص" : " م");

            if (isScheduledInDB && internalPublishDateTime > DateTime.Now)
            {
                status = AnnouncementStatus.Scheduled;
            }
            else
            {
                status = AnnouncementStatus.Published;
            }
        }
        else
        {
            scheduledDate = publishDateStr;
            status = isScheduledInDB ? AnnouncementStatus.Scheduled : AnnouncementStatus.Published;
        }

        SetupActionButtons();
        SetupCardClickable();
        UpdateStatusUI();
    }

    private void OnDeleteClicked()
    {
        DeletePopupController popup = FindObjectOfType<DeletePopupController>(true);
        if (popup != null)
        {
            popup.ShowPopupForCard(this);
        }
        else
        {
            ExecuteActualDelete();
        }
    }

    public void ExecuteActualDelete()
    {
        if (useMockData)
        {
            Debug.Log($"[تجربة] تم تأكيد حذف كارد الـ MockData: {announcementTitle}");
            DestroyCardAndRefreshUI();
            return;
        }

        if (string.IsNullOrEmpty(announcementId))
        {
            Debug.LogWarning("لا يوجد أيدي (ID) مرتبط بهذا الإعلان لحذفه!");
            // لا نخفي البطاقة عند غياب المعرف؛ لا يوجد حذف مؤكد.
            return;
        }

        StartCoroutine(DeleteFromSupabase());
    }

    private void DestroyCardAndRefreshUI()
    {
        gameObject.SetActive(false);
        Destroy(gameObject);

        AnnouncementFilterTabs filterTabs = FindObjectOfType<AnnouncementFilterTabs>();
        if (filterTabs != null)
        {



            filterTabs.SortAndRefreshCards();
        }
    }

    private IEnumerator DeleteFromSupabase()
    {
        GlobalUIManager.Instance?.ShowLoading("جاري حذف الإعلان...");

        SupabaseConfig config = FindFirstObjectByType<SupabaseConfig>(
            FindObjectsInactive.Include
        );

        Debug.Log(
            config == null
                ? "[DELETE DEBUG] SupabaseConfig NOT FOUND"
                : "[DELETE DEBUG] SupabaseConfig found on: " +
                  config.gameObject.name +
                  " | Active: " + config.gameObject.activeInHierarchy +
                  " | URL configured: " + !string.IsNullOrWhiteSpace(config.supabaseUrl)
        );
        string accessToken = PlayerPrefs.GetString("access_token", "");

        if (config == null || string.IsNullOrEmpty(config.supabaseUrl))
        {
            Debug.LogError("فشل الحذف: إعدادات Supabase غير متوفرة.");
            GlobalUIManager.Instance?.HideLoading();
            yield break;
        }

        if (string.IsNullOrWhiteSpace(accessToken))
        {
            Debug.LogError("فشل الحذف: جلسة المستخدم غير متوفرة. سجّل الدخول مجددًا.");
            GlobalUIManager.Instance?.HideLoading();
            yield break;
        }

        string cleanBaseUrl = config.supabaseUrl.Replace("https://", "").Replace("http://", "").TrimEnd('/');
        string url = $"https://{cleanBaseUrl}.supabase.co/rest/v1/announcement?announcement_id=eq.{UnityWebRequest.EscapeURL(announcementId)}&select=announcement_id";
        bool deleted = false;

        using (UnityWebRequest request = new UnityWebRequest(url, "PATCH"))
        {
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(
                "{\"is_deleted\":true}"
            );

            request.uploadHandler = new UploadHandlerRaw(bodyRaw);
            request.downloadHandler = new DownloadHandlerBuffer();

            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("apikey", config.publishableKey);
            request.SetRequestHeader("Authorization", "Bearer " + accessToken);
            request.SetRequestHeader("Prefer", "return=representation");
            request.SetRequestHeader("Accept", "application/json");

            yield return request.SendWebRequest();

            string response = request.downloadHandler != null
                ? request.downloadHandler.text
                : "";

            if (request.result == UnityWebRequest.Result.Success &&
                !string.IsNullOrWhiteSpace(response) &&
                response.Trim() != "[]")
            {
                deleted = true;
                Debug.Log($"تم تحديث حالة الإعلان إلى محذوف ID: {announcementId}");
            }
            else
            {
                Debug.LogError(
                    $"فشل تحديث حالة الحذف ID: {announcementId}. " +
                    $"HTTP {request.responseCode}; Error: {request.error}; Response: {response}"
                );
            }
        }
        GlobalUIManager.Instance?.HideLoading();
        if (deleted)
        {
            DestroyCardAndRefreshUI();
        }
        // عند الفشل نبقي البطاقة كما هي؛ لا نظهر نجاحًا وهميًا.
    }

    private void OnEditClicked()
    {
        AnnouncementFormView formView = FindObjectOfType<AnnouncementFormView>(true);
        if (formView != null)
        {
            formView.OpenFormForEdit(this);
        }
        else
        {
            Debug.LogWarning("لم يتم العثور على AnnouncementFormView لتحديث البيانات!");
        }
    }
}