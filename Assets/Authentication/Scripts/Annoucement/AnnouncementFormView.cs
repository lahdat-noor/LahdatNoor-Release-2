using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using RTLTMPro;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

[System.Serializable]
public class MosqueQueryData
{
    public int mosque_id;
}

[System.Serializable]
public class AnnouncementData
{
    public string title;
    public string content;
    public string creation_date;
    public bool is_scheduled;
    public string publish_date;
    public bool is_edited;
    public string imam_id;
    public int mosque_id;
}

[System.Serializable]
public class UpdateAnnouncementData
{
    public string title;
    public string content;
    public bool is_scheduled;
    public string publish_date;
    public bool is_edited;
}

public class AnnouncementFormView : MonoBehaviour
{
    [Header("Supabase Config")]
    [SerializeField] private SupabaseConfig config;

    [Header("UI Input Fields")]
    [SerializeField] private TMP_InputField titleInputField;
    [SerializeField] private TMP_InputField contentInputField;

    [Header("Scheduling Components")]
    [SerializeField] private Toggle scheduleToggle;
    [SerializeField] private GameObject scheduleDateGroup;

    [Header("DatePicker & Time UI Components")]
    [SerializeField] private UI.Dates.DatePicker datePicker;
    [SerializeField] private TMP_InputField hourInputField;
    [SerializeField] private TMP_InputField minuteInputField;
    [SerializeField] private TMP_Dropdown amPmDropdown;

    [Header("Time Labels (تعديل ليبل الثواني ليصبح ص/م)")]
    [SerializeField] private TMP_Text HourLabelText;
    [SerializeField] private TMP_Text MinuteLabelText;
    [SerializeField] private TMP_Text SecondLabelText;

    [Header("Buttons")]
    [SerializeField] private Button submitButton;
    [SerializeField] private Button cancelButton;

    [Header("Panels Navigation")]
    [SerializeField] private GameObject formPanel;
    [SerializeField] private GameObject requestsPanel;

    [Header("Status & Error UI")]
    [SerializeField] private TMP_Text errorText;
    [SerializeField] private TMP_Text submitButtonText;

    private string currentImamId = "";
    private string currentMosqueId = "";

    private bool isEditMode = false;
    public bool IsEditMode => isEditMode;
    private string editingAnnouncementId = "";
    private bool editingWasPublished = false;

    private string CleanArabic(string text)
    {
        if (string.IsNullOrEmpty(text)) return "";
        return ArabicSupport.Fix(text, false, false);
    }

    private void OnEnable()
    {
        currentImamId = PlayerPrefs.GetString("user_id", "");
        currentMosqueId = "";

        if (!string.IsNullOrEmpty(currentImamId))
        {
            if (errorText != null) errorText.text = CleanArabic("جاري التحقق من بيانات المسجد...");
            StartCoroutine(GetMosqueIdFromImamTable());
        }
    }

    private IEnumerator GetMosqueIdFromImamTable()
    {
        GlobalUIManager.Instance?.ShowLoading("جاري التحقق من بيانات المسجد...");

        string url = $"https://{config.supabaseUrl}.supabase.co/rest/v1/mosque?imam_id=eq.{currentImamId}&select=mosque_id";

        UnityWebRequest request = UnityWebRequest.Get(url);
        request.SetRequestHeader("apikey", config.publishableKey);
        request.SetRequestHeader("Authorization", "Bearer " + PlayerPrefs.GetString("access_token", ""));

        yield return request.SendWebRequest();

        GlobalUIManager.Instance?.HideLoading();

        if (request.result == UnityWebRequest.Result.Success)
        {
            string jsonResult = request.downloadHandler.text;

            if (!string.IsNullOrEmpty(jsonResult) && jsonResult.Trim() != "[]")
            {
                try
                {
                    // استخدام التحليل الآمن للمصفوفات من Supabase
                    MosqueQueryData[] dataArray = SupabaseJsonHelper.FromJsonArray<MosqueQueryData>(jsonResult);

                    if (dataArray != null && dataArray.Length > 0)
                    {
                        currentMosqueId = dataArray[0].mosque_id.ToString();
                        if (errorText != null) errorText.text = "";
                    }
                    else
                    {
                        ShowMessage("خطأ: بيانات المسجد فارغة.");
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogError("خطأ في معالجة الـ JSON: " + ex.Message);
                    ShowMessage("خطأ في تحليل بيانات السيرفر.");
                }
            }
            else
            {
                ShowMessage("خطأ: حساب الإمام هذا غير مرتبط بمسجد في الداتا بيس.");
            }
        }
        else
        {
            Debug.LogError($"[Supabase Error] فشل الكويري: {request.error} | الجواب: {request.downloadHandler.text}");
            ShowMessage("فشل جلب بيانات المسجد من السيرفر.");
        }
    }

    private void Start()
    {
        SetupPlaceholders();
        PopulateAmPmDropdown();
        SetTimeLabelsText();

        if (submitButton != null) submitButton.onClick.AddListener(OnSubmitClicked);
        if (cancelButton != null) cancelButton.onClick.AddListener(OnCancelClicked);
        if (scheduleToggle != null) scheduleToggle.onValueChanged.AddListener(OnScheduleToggleChanged);

        UpdateLabelsVisibility(false);
    }

    private void SetTimeLabelsText()
    {
        if (HourLabelText != null)
        {
            HourLabelText.text = CleanArabic("الساعة");
            HourLabelText.SetAllDirty();
            HourLabelText.ForceMeshUpdate();
        }
        if (MinuteLabelText != null)
        {
            MinuteLabelText.text = CleanArabic("الدقيقة");
            MinuteLabelText.SetAllDirty();
            MinuteLabelText.ForceMeshUpdate();
        }
        if (SecondLabelText != null)
        {
            SecondLabelText.text = CleanArabic("ص / م");
            SecondLabelText.SetAllDirty();
            SecondLabelText.ForceMeshUpdate();
        }
    }

    private void SetupPlaceholders()
    {
        if (hourInputField != null && hourInputField.placeholder != null)
        {
            TMP_Text hourPlaceholderText = hourInputField.placeholder.GetComponent<TMP_Text>();
            if (hourPlaceholderText != null)
            {
                hourPlaceholderText.text = CleanArabic("الساعة");
                hourPlaceholderText.color = new Color(0.4f, 0.4f, 0.4f, 0.7f);
            }
        }

        if (minuteInputField != null && minuteInputField.placeholder != null)
        {
            TMP_Text minutePlaceholderText = minuteInputField.placeholder.GetComponent<TMP_Text>();
            if (minutePlaceholderText != null)
            {
                minutePlaceholderText.text = CleanArabic("الدقيقة");
                minutePlaceholderText.color = new Color(0.4f, 0.4f, 0.4f, 0.7f);
            }
        }
    }

    private void PopulateAmPmDropdown()
    {
        if (amPmDropdown != null)
        {
            amPmDropdown.ClearOptions();
            List<TMP_Dropdown.OptionData> amPmOptions = new List<TMP_Dropdown.OptionData>
            {
                new TMP_Dropdown.OptionData(CleanArabic("ص")),
                new TMP_Dropdown.OptionData(CleanArabic("م"))
            };
            amPmDropdown.options = amPmOptions;
            amPmDropdown.value = 0;
            amPmDropdown.RefreshShownValue();

            Transform templateTransform = amPmDropdown.transform.Find("Template");
            if (templateTransform != null)
            {
                if (templateTransform.TryGetComponent<RectTransform>(out RectTransform templateRect))
                {
                    templateRect.sizeDelta = new Vector2(templateRect.sizeDelta.x, 120f);
                }

                Transform contentTransform = templateTransform.Find("Viewport/Content");
                if (contentTransform != null)
                {
                    if (contentTransform.TryGetComponent<VerticalLayoutGroup>(out VerticalLayoutGroup vLayout))
                    {
                        vLayout.spacing = 8f;
                    }

                    foreach (Transform item in contentTransform)
                    {
                        if (item.TryGetComponent<RectTransform>(out RectTransform itemRect))
                        {
                            itemRect.sizeDelta = new Vector2(itemRect.sizeDelta.x, 50f);
                        }

                        TMP_Text[] itemTexts = item.GetComponentsInChildren<TMP_Text>(true);
                        foreach (var t in itemTexts)
                        {
                            t.fontSize = 30f;
                            t.alignment = TextAlignmentOptions.Center;
                        }
                    }
                }
            }
        }
    }

    private void OnScheduleToggleChanged(bool isChecked)
    {
        if (scheduleDateGroup != null)
        {
            scheduleDateGroup.SetActive(isChecked);
        }

        UpdateLabelsVisibility(isChecked);

        if (isChecked)
        {
            if (amPmDropdown != null) amPmDropdown.RefreshShownValue();
            SetTimeLabelsText();
            StartCoroutine(ForceRefreshTimeLabelsLayout());
        }
    }

    private void UpdateLabelsVisibility(bool isVisible)
    {
        if (HourLabelText != null) HourLabelText.gameObject.SetActive(isVisible);
        if (MinuteLabelText != null) MinuteLabelText.gameObject.SetActive(isVisible);
        if (SecondLabelText != null) SecondLabelText.gameObject.SetActive(isVisible);
    }

    private IEnumerator ForceRefreshTimeLabelsLayout()
    {
        yield return null;

        SetTimeLabelsText();

        if (HourLabelText != null) LayoutRebuilder.ForceRebuildLayoutImmediate(HourLabelText.rectTransform);
        if (MinuteLabelText != null) LayoutRebuilder.ForceRebuildLayoutImmediate(MinuteLabelText.rectTransform);
        if (SecondLabelText != null) LayoutRebuilder.ForceRebuildLayoutImmediate(SecondLabelText.rectTransform);

        Canvas.ForceUpdateCanvases();
    }

    public void OpenForm()
    {
        if (requestsPanel != null) requestsPanel.SetActive(false);
        if (formPanel != null) formPanel.SetActive(true);

        if (scheduleToggle != null)
        {
            scheduleToggle.gameObject.SetActive(true);
            scheduleToggle.interactable = true;
            scheduleToggle.isOn = false;
        }

        SetupPlaceholders();
        PopulateAmPmDropdown();
        SetTimeLabelsText();
        ClearForm();
        // A new announcement must have an explicitly selected scheduling date.
        if (datePicker != null) datePicker.SelectedDate = default;
        isEditMode = false;
        editingAnnouncementId = "";
        editingWasPublished = false;

        if (submitButtonText != null) submitButtonText.text = CleanArabic("نشر الإعلان");
    }

    public void OpenFormForEdit(AnnouncementCard card)
    {
        if (card == null) return;

        AnnouncementDetailsView detailsView = FindObjectOfType<AnnouncementDetailsView>(true);
        if (detailsView != null && detailsView.gameObject.activeInHierarchy)
        {
            detailsView.gameObject.SetActive(false);
        }

        if (requestsPanel != null) requestsPanel.SetActive(false);
        if (formPanel != null) formPanel.SetActive(true);

        if (errorText != null) errorText.text = "";
        isEditMode = true;
        editingAnnouncementId = card.AnnouncementId;
        editingWasPublished = card.Status == AnnouncementCard.AnnouncementStatus.Published;

        if (titleInputField != null) titleInputField.text = card.AnnouncementTitle;
        if (contentInputField != null) contentInputField.text = card.AnnouncementContent;

        SetupPlaceholders();
        PopulateAmPmDropdown();
        SetTimeLabelsText();

        if (card.Status == AnnouncementCard.AnnouncementStatus.Scheduled)
        {
            if (scheduleToggle != null)
            {
                scheduleToggle.gameObject.SetActive(true);
                scheduleToggle.interactable = true;
                scheduleToggle.isOn = true;
            }
            if (scheduleDateGroup != null) scheduleDateGroup.SetActive(true);
            UpdateLabelsVisibility(true);

            SetScheduleData(card.RawPublishDateStr, card.InternalPublishDateTime, card.ScheduledDate);
        }
        else
        {
            if (scheduleToggle != null)
            {
                scheduleToggle.isOn = false;
                scheduleToggle.gameObject.SetActive(false);
            }
            if (scheduleDateGroup != null) scheduleDateGroup.SetActive(false);
            UpdateLabelsVisibility(false);
        }

        if (submitButtonText != null) submitButtonText.text = CleanArabic("حفظ التعديلات");
    }

    private void SetScheduleData(string rawDateStr, DateTime internalDateTime, string formattedScheduledDate)
    {
        DateTime targetDt = DateTime.MinValue;

        if (internalDateTime != DateTime.MinValue)
        {
            targetDt = internalDateTime;
        }
        else if (!string.IsNullOrEmpty(rawDateStr))
        {
            string cleanStr = rawDateStr.Replace("ص", "").Replace("م", "").Trim();
            DateTime.TryParse(cleanStr, out targetDt);
        }

        if (targetDt != DateTime.MinValue)
        {
            if (datePicker != null)
            {
                datePicker.SelectedDate = targetDt;
            }

            int hour12 = targetDt.Hour % 12;
            if (hour12 == 0) hour12 = 12;

            bool isPm = targetDt.Hour >= 12;
            if (!string.IsNullOrEmpty(formattedScheduledDate))
            {
                if (formattedScheduledDate.Contains("م") || formattedScheduledDate.ToUpper().Contains("PM"))
                    isPm = true;
                else if (formattedScheduledDate.Contains("ص") || formattedScheduledDate.ToUpper().Contains("AM"))
                    isPm = false;
            }

            if (hourInputField != null) hourInputField.text = hour12.ToString("D2");
            if (minuteInputField != null) minuteInputField.text = targetDt.Minute.ToString("D2");

            if (amPmDropdown != null && amPmDropdown.options.Count >= 2)
            {
                amPmDropdown.value = isPm ? 1 : 0;
                amPmDropdown.RefreshShownValue();
            }
        }
    }

    private void OnCancelClicked()
    {
        ClearForm();
        if (formPanel != null) formPanel.SetActive(false);
        if (requestsPanel != null) requestsPanel.SetActive(true);
    }

    private void OnSubmitClicked()
    {
        if (errorText != null) errorText.text = "";

        string title = titleInputField != null ? titleInputField.text.Trim() : "";
        string content = contentInputField != null ? contentInputField.text.Trim() : "";

        if (string.IsNullOrEmpty(title) && string.IsNullOrEmpty(content))
        {
            ShowMessage("يرجى إدخال عنوان ومحتوى الإعلان!");
            return;
        }
        else if (string.IsNullOrEmpty(title))
        {
            ShowMessage("عنوان الإعلان مطلوب!");
            return;
        }
        else if (string.IsNullOrEmpty(content))
        {
            ShowMessage("محتوى الإعلان مطلوب!");
            return;
        }

        if (string.IsNullOrEmpty(currentImamId) || string.IsNullOrEmpty(currentMosqueId))
        {
            ShowMessage("المسجد التابع لك لم يتم التحقق منه بعد، حاول مجدداً.");
            return;
        }

        bool isScheduled = false;
        string publishDateFormatted = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

        if (scheduleToggle != null && scheduleToggle.gameObject.activeSelf && scheduleToggle.isOn)
        {
            if (datePicker != null)
            {
                // The calendar can display today's date without selecting it.
                // HasValue also accepts an explicit click on today's date.
                if (!datePicker.SelectedDate.HasValue)
                {
                    ShowMessage("يرجى تحديد تاريخ الجدولة من التقويم.");
                    return;
                }

                DateTime selectedDate = datePicker.SelectedDate.Date;

                string hourStr = hourInputField != null ? hourInputField.text.Trim() : "";
                string minuteStr = minuteInputField != null ? minuteInputField.text.Trim() : "";

                if (string.IsNullOrEmpty(hourStr))
                {
                    ShowMessage("يرجى إدخال الساعة!");
                    return;
                }

                if (string.IsNullOrEmpty(minuteStr))
                {
                    ShowMessage("يرجى إدخال الدقيقة!");
                    return;
                }

                int hour = 0;
                int minute = 0;

                if (!int.TryParse(hourStr, out hour) || hour < 1 || hour > 12)
                {
                    ShowMessage("الساعة يجب أن تكون بين 1 و 12!");
                    return;
                }

                if (!int.TryParse(minuteStr, out minute) || minute < 0 || minute > 59)
                {
                    ShowMessage("الدقائق يجب أن تكون بين 0 و 59!");
                    return;
                }

                bool isPM = (amPmDropdown != null && amPmDropdown.value == 1);

                if (isPM && hour < 12)
                {
                    hour += 12;
                }
                else if (!isPM && hour == 12)
                {
                    hour = 0;
                }

                DateTime targetDateTime = new DateTime(selectedDate.Year, selectedDate.Month, selectedDate.Day, hour, minute, 0);

                if (targetDateTime > DateTime.Now)
                {
                    isScheduled = true;
                    publishDateFormatted = targetDateTime.ToString("yyyy-MM-dd HH:mm:ss");
                }
                else
                {
                    ShowMessage("تاريخ ووقت الجدولة يجب أن يكون في المستقبل!");
                    return;
                }
            }
            else
            {
                ShowMessage("يرجى ربط مكون التقويم DatePicker في الانسبكتور!");
                return;
            }
        }


        if (isEditMode)
        {
            StartCoroutine(UpdateAnnouncementInSupabase(title, content, isScheduled, publishDateFormatted));
        }
        else
        {
            StartCoroutine(InsertAnnouncementToSupabase(title, content, isScheduled, publishDateFormatted));
        }
    }

    private IEnumerator InsertAnnouncementToSupabase(string title, string content, bool isScheduled, string publishDate)
    {
        GlobalUIManager.Instance?.ShowLoading("جاري نشر الإعلان...");

        string url = $"https://{config.supabaseUrl}.supabase.co/rest/v1/announcement";

        AnnouncementData postData = new AnnouncementData();
        postData.title = title;
        postData.content = content;
        postData.creation_date = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        postData.is_scheduled = isScheduled;
        postData.publish_date = publishDate;
        postData.is_edited = false;
        postData.imam_id = currentImamId;

        int.TryParse(currentMosqueId, out postData.mosque_id);

        string jsonBody = JsonUtility.ToJson(postData);

        UnityWebRequest request = new UnityWebRequest(url, "POST");
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);
        request.uploadHandler = new UploadHandlerRaw(bodyRaw);
        request.downloadHandler = new DownloadHandlerBuffer();

        request.SetRequestHeader("Content-Type", "application/json");
        request.SetRequestHeader("apikey", config.publishableKey);
        request.SetRequestHeader("Authorization", "Bearer " + PlayerPrefs.GetString("access_token", ""));
        request.SetRequestHeader("Prefer", "return=representation");

        yield return request.SendWebRequest();

        GlobalUIManager.Instance?.HideLoading();

        if (request.result == UnityWebRequest.Result.Success)
        {
            ShowMessage("تم إنشاء ونشر الإعلان بنجاح!");
            // 💡 تم إلغاء الاستدعاء المحلي القديم للاعتماد الكلي على Firebase Push Notifications
            RefreshAndClose();
        }
        else
        {
            ShowMessage("فشل إرسال الإعلان, يرجى المحاولة لاحقاً.");
        }
    }
    private IEnumerator UpdateAnnouncementInSupabase(string title, string content, bool isScheduled, string publishDate)
    {
        GlobalUIManager.Instance?.ShowLoading("جاري حفظ التعديلات...");

        string cleanBaseUrl = config.supabaseUrl.Replace("https://", "").Replace("http://", "").TrimEnd('/');
        string url = $"https://{cleanBaseUrl}.supabase.co/rest/v1/announcement?announcement_id=eq.{editingAnnouncementId}";

        UpdateAnnouncementData patchData = new UpdateAnnouncementData();
        patchData.title = title;
        patchData.content = content;
        patchData.is_scheduled = isScheduled;
        patchData.publish_date = publishDate;
        patchData.is_edited = editingWasPublished;

        string jsonBody = JsonUtility.ToJson(patchData);

        UnityWebRequest request = new UnityWebRequest(url, "PATCH");
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody);
        request.uploadHandler = new UploadHandlerRaw(bodyRaw);
        request.downloadHandler = new DownloadHandlerBuffer();

        request.SetRequestHeader("Content-Type", "application/json");
        request.SetRequestHeader("apikey", config.publishableKey);
        request.SetRequestHeader("Authorization", "Bearer " + PlayerPrefs.GetString("access_token", ""));

        yield return request.SendWebRequest();

        GlobalUIManager.Instance?.HideLoading();

        if (request.result == UnityWebRequest.Result.Success)
        {
            ShowMessage("تم حفظ التعديلات بنجاح!");
            RefreshAndClose();
        }
        else
        {
            ShowMessage("فشل تعديل الإعلان, يرجى المحاولة لاحقاً.");
        }
    }

    private void RefreshAndClose()
    {
        AnnouncementDatabaseService dbService = FindObjectOfType<AnnouncementDatabaseService>();
        if (dbService != null)
        {
            dbService.LoadAnnouncementsFromDatabase();
        }

        StartCoroutine(WaitAndClose());
    }

    private IEnumerator WaitAndClose()
    {
        yield return new WaitForSeconds(1.2f);
        OnCancelClicked();
    }

    public void ClearForm()
    {
        if (titleInputField != null) titleInputField.text = "";
        if (contentInputField != null) contentInputField.text = "";
        if (hourInputField != null) hourInputField.text = "";
        if (minuteInputField != null) minuteInputField.text = "";

        if (scheduleToggle != null)
        {
            scheduleToggle.isOn = false;
            scheduleToggle.gameObject.SetActive(true);
        }

        if (scheduleDateGroup != null) scheduleDateGroup.SetActive(false);

        UpdateLabelsVisibility(false);

        if (errorText != null) errorText.text = "";
        isEditMode = false;
        editingAnnouncementId = "";
        editingWasPublished = false;

        SetupPlaceholders();
        PopulateAmPmDropdown();
        SetTimeLabelsText();
    }

    private void ShowMessage(string message)
    {
        if (errorText != null)
        {
            errorText.text = CleanArabic(message);
        }
    }
}