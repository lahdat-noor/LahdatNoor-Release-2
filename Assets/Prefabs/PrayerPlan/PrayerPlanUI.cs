using System;
using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements.Experimental;
public partial class PrayerPlanUI : MonoBehaviour
{
    [Header("Feedback Styling")]
    [SerializeField] private Image feedbackBackground;

    [SerializeField] private Color successColor = new Color32(232, 243, 234, 255);
    [SerializeField] private Color errorColor = new Color32(255, 232, 232, 255);
    [SerializeField] private MonthlyCalendarTestUI monthlyCalendarUI;
    [Header("Footer Navigation")]
    [SerializeField] private SimpleBottomNavigation bottomNavigation;
    [Header("Prayer Source")]
    [SerializeField] private ImamSchedulePageUI imamSchedulePageUI;

    [Header("Rakah Cards")]
    [SerializeField] private Transform rakahCardsContainer;
    [SerializeField] private GameObject rakahCardPrefab;

    [Header("Surah Picker")]
    [SerializeField] private SurahPickerUI surahPickerUI;

    [Header("Prayer Info")]
    [SerializeField] private RTLTMPro.RTLTextMeshPro prayerNameText;
    [SerializeField] private TextMeshProUGUI adhanTimeText;
    [SerializeField] private TextMeshProUGUI iqamaTimeText;
    [SerializeField] private TextMeshProUGUI rakahCountText;

    [Header("Plan Context")]
    [SerializeField] private RTLTMPro.RTLTextMeshPro mosqueNameText;
    [SerializeField] private RTLTMPro.RTLTextMeshPro mosqueLocationText;
    [SerializeField] private TMP_Text gregorianDateText;
    [SerializeField] private TMP_Text hijriDateText;

    [Header("Prayer Plan Layout")]
    [SerializeField] private RectTransform prayerPlanContent;

    [Header("Night Prayer Time")]
    [SerializeField] private TMP_Text nightPrayerTimeText;

    [Header("Prayer Time Picker")]
    [SerializeField] private GameObject prayerTimePickerPopup;
    [SerializeField] private TMP_InputField hourInput;
    [SerializeField] private TMP_InputField minuteInput;
    [SerializeField] private TMP_Dropdown periodDropdown;
    [SerializeField] private TMP_Text timeErrorText;
    [Header("Prayer Info Rows")]
    [SerializeField] private GameObject adhanTimeRow;
    [SerializeField] private GameObject iqamaTimeRow;


    [Header("Night Prayer Settings")]
    [SerializeField] private GameObject nightPrayerSettingsRow;
    [Header("Tasleem Cards")]
    [SerializeField] private Transform tasleemCardsContainer;
    [SerializeField] private GameObject tasleemCardPrefab;

    [Header("Tasleem Count Controls")]
    [SerializeField] private TMP_Text tasleemCountText;
    [SerializeField] private UnityEngine.UI.Button minusTasleemButton;
    [SerializeField] private UnityEngine.UI.Button plusTasleemButton;

    [Header("Shaf And Witr")]
    [SerializeField] private Transform shafWitrContainer;

    [Header("Schedule Database")]
    [SerializeField] private ImamScheduleDataManager scheduleDataManager;


    [Header("Save Feedback")]
    [SerializeField] private GameObject feedbackPanel;
    [SerializeField] private RTLTMPro.RTLTextMeshPro feedbackText;

    [Header("Unsaved Changes Popup")]
    [SerializeField] private GameObject unsavedChangesPopup;

    [Header("Page Navigation")]
    [SerializeField] private GameObject prayerPlanPage;
    [SerializeField] private GameObject imamSchedulePage;

    [Header("Header Back Button")]
    [SerializeField] private GameObject prayerPlanBackButton;


    [Header("Loaded Reading Card")]
    [SerializeField] private GameObject surahReadingCardPrefab;

    [Header("Read Only Controls")]
    [SerializeField] private GameObject saveButtonObject;
    [SerializeField] private GameObject editNightPrayerTimeButton;
    [SerializeField] private GameObject deletePlanButtonObject;


    [Header("Continuous Reading")]
    [SerializeField] private Toggle continuousReadingToggle;
    [SerializeField] private GameObject continuousReadingRow;

    [SerializeField] private RectTransform continuousReadingHandle;
    [SerializeField] private Image continuousReadingBackground;


    [SerializeField] private float continuousHandleOffX = -12f;
    [SerializeField] private float continuousHandleOnX = 12f;

    [SerializeField] private GameObject continuousReadingHelpPopup;
    [SerializeField] private Button continuousReadingHelpButton;
    [SerializeField] private Button continuousReadingHelpCloseButton;
    [SerializeField] private GameObject rakahCountRow;



    [Header("Continuous Reading Action Popup")]
    [SerializeField] private GameObject continuousReadingActionPopup;

    [SerializeField] private TMP_Text continuousPopupTitleText;
    [SerializeField] private TMP_Text continuousPopupDescriptionText;

    [SerializeField] private Button continuousPopupPrimaryButton;
    [SerializeField] private TMP_Text continuousPopupPrimaryButtonText;

    [SerializeField] private Button continuousPopupSecondaryButton;
    [SerializeField] private TMP_Text continuousPopupSecondaryButtonText;

    [SerializeField] private Button continuousPopupCloseButton;
    [SerializeField] private Button continuousPopupCancelButton;
    [SerializeField] private TMP_Text continuousPopupCancelButtonText;


    [Header("Prayer Plan View Reset")]
    [SerializeField] private ScrollRect prayerPlanScrollRect;
    [SerializeField] private GameObject prayerPlanScrollView;
    [SerializeField] private GameObject surahPickerPanel;
    [SerializeField] private GameObject ayahRangePickerPanel;

    private bool hasUnsavedChanges = false;
    private string originalPlanSnapshot = null;
    private bool nightPrayerTimeEdited;
    private bool isPlanLoading = false;
    private bool isPlanSaving = false;

    private Coroutine currentPlanLoadCoroutine;
    private int planLoadVersion = 0;

    private bool planLoadFailed = false;
    private const int DefaultNightTasleemCount = 5;
    private const int MaxManualNightTasleemCount = 10;
    private int nightPrayerTasleemCount = DefaultNightTasleemCount;

    private System.Action continuousPrimaryAction;
    private System.Action continuousSecondaryAction;
    private System.Action continuousCancelAction;

    private bool hasPendingCrossPrayerContinuation = false;

    private string pendingCrossPrayerTargetPrayer = null;
    private DateTime pendingCrossPrayerTargetDate;

    private int pendingCrossPrayerSurahNumber = -1;
    private string pendingCrossPrayerSurahName = null;
    private int pendingCrossPrayerStartAyah = -1;

    private string pendingCrossPrayerChainId = null;
    private int pendingCrossPrayerChainOrder = -1;
    private ImamScheduleDataManager.RecitationRecord pendingCrossPrayerSource;
    private SurahReadingCardUI pendingCrossPrayerSourceCard;
    // True only when the loaded prayer contains khatmah-owned recitations.
    // Prevents destructive legacy save until linked-row editing is implemented.
    private bool currentPlanHasKhatmahChain;
    public bool IsLoadedKhatmahPlan => currentPlanHasKhatmahChain;
    private readonly System.Collections.Generic.Dictionary<RakahCardUI, int>
        loadedKhatmahRakahIds =
            new System.Collections.Generic.Dictionary<RakahCardUI, int>();
    private const string ContinuousReadingKey =
        "continuous_reading_enabled";
    private Coroutine prayerSettingsRefresh;
    private bool pendingTaraweehDefault;

    private long loadedScheduleId;
    private decimal loadedDayId;
    private int loadedPrayerId;
    private DateTime loadedPlanDate;
    private string planLoadFailureReason;
    private bool pendingReadingDeletion;

    private bool HasCurrentPlanContext =>
        !isPlanLoading && !planLoadFailed && scheduleDataManager != null && imamSchedulePageUI != null &&
        scheduleDataManager.IsScheduleReadyFor(loadedPlanDate) &&
        imamSchedulePageUI.GetSelectedScheduleDate().Date == loadedPlanDate &&
        scheduleDataManager.CurrentScheduleId == loadedScheduleId &&
        scheduleDataManager.CurrentDayId == loadedDayId &&
        scheduleDataManager.GetCurrentPrayerId(imamSchedulePageUI.SelectedPrayerName) == loadedPrayerId;

    private void OnEnable()
    {
        PrayerSettingsSync.Changed += QueuePrayerSettingsRefresh;
        int loadVersion = ++planLoadVersion;
        bottomNavigation?.HideFooter();
        isPlanLoading = true;
        planLoadFailed = false;
        isDeletingWholePlan = false;
        planLoadFailureReason = null;
        pendingReadingDeletion = false;
        loadedScheduleId = 0;
        UpdateMutationControls();
        originalPlanSnapshot = null;
        nightPrayerTimeEdited = false;
        hasUnsavedChanges = false;
        currentPlanHasKhatmahChain = false;
        nightPrayerTasleemCount = DefaultNightTasleemCount;
        loadedKhatmahRakahIds.Clear();
        ResetContinuousChanges();
        loadedReadingRows.Clear();

        if (GlobalUIManager.Instance != null)
        {
            GlobalUIManager.Instance.AcquireLoading(this);

            GlobalUIManager.Instance.ShowLoading(
                "جاري تحميل خطة الصلاة..."
            );
        }

        if (prayerPlanBackButton != null)
            prayerPlanBackButton.SetActive(true);


        ResetPrayerPlanView();
        UpdatePlanContext();
        UpdatePrayerInfoLayout();
        LoadContinuousReadingSetting();
        UpdatePrayerInfo();
        BuildRakahCards();
        RefreshTasleemCountUI();
        BuildShafAndWitrCards();
        ApplyReadOnlyStateToCards();



        StartCoroutine(
            RefreshPrayerPlanLayoutNextFrame()
        );

        currentPlanLoadCoroutine = StartCoroutine(
LoadCurrentPlanWhenReady(loadVersion));
    }
    private void OnDisable()
    {
        PrayerSettingsSync.Changed -= QueuePrayerSettingsRefresh;
        if (prayerSettingsRefresh != null) StopCoroutine(prayerSettingsRefresh);
        prayerSettingsRefresh = null;
        ++planLoadVersion;

        if (currentPlanLoadCoroutine != null)
        {
            StopCoroutine(currentPlanLoadCoroutine);
            currentPlanLoadCoroutine = null;
        }

        isPlanLoading = false;

        if (GlobalUIManager.Instance != null)
            GlobalUIManager.Instance.ReleaseLoading(this);
        if (feedbackPanel != null)
            feedbackPanel.SetActive(false);

        StopCoroutine(nameof(HideFeedbackAfterDelay));
    }

    private System.Collections.IEnumerator RefreshPrayerPlanLayoutNextFrame()
    {
        yield return null;

        Canvas.ForceUpdateCanvases();

        if (prayerPlanContent != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(
                prayerPlanContent
            );
        }

        yield return null;

        Canvas.ForceUpdateCanvases();

        if (prayerPlanContent != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(
                prayerPlanContent
            );
        }
    }

    public void IncreaseTasleemCount()
    {
        if (currentPlanHasKhatmahChain || isPlanLoading || planLoadFailed ||
            nightPrayerTasleemCount >= MaxManualNightTasleemCount)
            return;
        if (IsReadOnly)
        {
            Debug.Log("[PrayerPlan] Action blocked: Read Only.");
            return;
        }
        nightPrayerTasleemCount++;

        Debug.Log("PLUS CLICKED");

        RefreshTasleemCountUI();
        MarkPlanAsChanged();
    }

    public void DecreaseTasleemCount()
    {
        if (currentPlanHasKhatmahChain || isPlanLoading || planLoadFailed)
            return;
        if (IsReadOnly)
        {
            Debug.Log("[PrayerPlan] Action blocked: Read Only.");
            return;
        }

        if (nightPrayerTasleemCount <= 1)
            return;

        nightPrayerTasleemCount--;

        RefreshTasleemCountUI();
        MarkPlanAsChanged();
    }


    private void RefreshTasleemCountUI()
    {
        if (tasleemCountText != null)
        {
            tasleemCountText.text = ToArabicDigits(nightPrayerTasleemCount.ToString());
        }

        if (rakahCountText != null)
        {
            rakahCountText.text = ToArabicDigits((nightPrayerTasleemCount * 2).ToString());
        }

        BuildTasleemCards();

        RefreshTasleemButtonState();
    }

    private void RefreshTasleemButtonState()
    {
        bool canChange = !IsReadOnly
            && !isPlanLoading
            && !planLoadFailed
            && !currentPlanHasKhatmahChain;

        SetTasleemButtonState(plusTasleemButton, canChange && nightPrayerTasleemCount < MaxManualNightTasleemCount);
        SetTasleemButtonState(
            minusTasleemButton,
            canChange && nightPrayerTasleemCount > 1
        );
    }

    private void SetTasleemButtonState(Button button, bool canChange)
    {
        if (button == null)
            return;

        if (button.targetGraphic == null)
            button.targetGraphic = button.GetComponent<Image>();

        if (button.targetGraphic != null)
        {
            var colors = button.colors;
            colors.disabledColor = new Color32(150, 150, 150, 255);
            button.colors = colors;
            button.transition = Selectable.Transition.ColorTint;
        }

        button.interactable = canChange;
    }

    private static void SetFormattedArabic(TMP_Text target, string value)
    {
        if (target == null)
            return;

        value = value ?? "";

        if (target is RTLTMPro.RTLTextMeshPro rtlText)
        {
            rtlText.text = value;
            return;
        }

        target.isRightToLeftText = false;
        target.text = ArabicSupport.Fix(value, false, true);
    }
    /// <summary>
    /// Returns the fixed number of Fard rakahs
    /// for the selected prayer.
    /// </summary>
    private int GetRakahCount(string prayerName)
    {
        switch (prayerName)
        {
            case "Fajr":
                return 2;

            case "Dhuhr":
                return 4;

            case "Asr":
                return 4;

            case "Maghrib":
                return 3;

            case "Isha":
                return 4;

            default:
                return 0;
        }
    }
    private string GetNextPrayerName(
    string currentPrayerName)
    {
        if (imamSchedulePageUI == null)
            return null;

        DateTime currentDate =
            imamSchedulePageUI.GetSelectedScheduleDate();

        UmAlQuraCalendar hijri =
            new UmAlQuraCalendar();

        int hijriMonth =
            hijri.GetMonth(currentDate);

        int hijriDay =
            hijri.GetDayOfMonth(currentDate);

        bool isRamadan =
            hijriMonth == 9;

        bool hasQiyam =
            isRamadan &&
            hijriDay >= 20;

        switch (currentPrayerName)
        {
            case "Fajr":
                return "Dhuhr";

            case "Dhuhr":
                return "Asr";

            case "Asr":
                return "Maghrib";

            case "Maghrib":
                return "Isha";

            case "Isha":
                if (isRamadan)
                    return "Taraweeh";

                return "Fajr";

            case "Taraweeh":
                if (hasQiyam)
                    return "Qiyam";

                return "Fajr";

            case "Qiyam":
                return "Fajr";

            default:
                return null;
        }
    }
    private DateTime GetNextPrayerDate(
    string currentPrayerName)
    {
        if (imamSchedulePageUI == null)
            return RamadanEvaluationClock.Today;
        DateTime currentDate =
            imamSchedulePageUI
                .GetSelectedScheduleDate();

        string nextPrayerName =
            GetNextPrayerName(
                currentPrayerName
            );

        // أي انتقال إلى الفجر يعني اليوم التالي.
        if (nextPrayerName == "Fajr")
        {
            return currentDate.AddDays(1);
        }

        return currentDate;
    }
    private string GetArabicDayName(
    DayOfWeek day)
    {
        switch (day)
        {
            case DayOfWeek.Saturday:
                return "السبت";

            case DayOfWeek.Sunday:
                return "الأحد";

            case DayOfWeek.Monday:
                return "الإثنين";

            case DayOfWeek.Tuesday:
                return "الثلاثاء";

            case DayOfWeek.Wednesday:
                return "الأربعاء";

            case DayOfWeek.Thursday:
                return "الخميس";

            case DayOfWeek.Friday:
                return "الجمعة";

            default:
                return "";
        }
    }
    /// <summary>
    /// Creates the correct number of rakah cards.
    /// In Fard prayers, only rakahs 1 and 2
    /// allow an additional reading after Al-Fatihah.
    /// </summary>
    private void BuildRakahCards()
    {
        if (imamSchedulePageUI == null ||
            rakahCardsContainer == null ||
            rakahCardPrefab == null)
        {
            Debug.LogWarning(
                "PrayerPlanUI: Missing required references."
            );

            return;
        }

        string prayerName =
            imamSchedulePageUI.SelectedPrayerName;

        int rakahCount =
            GetRakahCount(prayerName);

        // Remove previously generated rakah cards.
        foreach (Transform child in rakahCardsContainer)
        {
            Destroy(child.gameObject);
        }

        // Generate the required rakahs.
        for (int i = 1; i <= rakahCount; i++)
        {
            GameObject rakahObject =
                Instantiate(
                    rakahCardPrefab,
                    rakahCardsContainer
                );

            RakahCardUI rakahCardUI =
                rakahObject.GetComponent<RakahCardUI>();

            if (rakahCardUI != null)
            {
                rakahCardUI.SetSurahPickerUI(
                    surahPickerUI
                );

                // Fard prayers:
                // Rakahs 1 and 2 can have an additional Surah.
                // Rakahs 3 and 4 are Al-Fatihah only.
                bool allowAdditionalReading =
                    i <= 2;

                rakahCardUI.Setup(
                    i,
                    allowAdditionalReading
                );
            }
        }
    }

    /// <summary>
    /// Updates the Prayer Info card
    /// based on the selected prayer.
    /// </summary>

    private void QueuePrayerSettingsRefresh()
    {
        if (prayerSettingsRefresh == null)
            prayerSettingsRefresh = StartCoroutine(RefreshPrayerSettingsDisplay());
    }

    private IEnumerator RefreshPrayerSettingsDisplay()
    {
        // The schedule page first refreshes its source labels from the same event.
        yield return null;
        prayerSettingsRefresh = null;
        if (imamSchedulePageUI == null) yield break;
        string prayer = imamSchedulePageUI.SelectedPrayerName;
        if (prayer != "Qiyam" && (prayer != "Taraweeh" || pendingTaraweehDefault))
            UpdatePrayerInfo();
    }

    private void UpdatePrayerInfo()
    {
        pendingTaraweehDefault = false;
        if (imamSchedulePageUI == null)
            return;

        string prayerName =
            imamSchedulePageUI.SelectedPrayerName;

        bool isNightPrayer =
            prayerName == "Taraweeh" ||
            prayerName == "Qiyam";

        // Prayer name.
        if (prayerNameText != null)
        {
            prayerNameText.text =
                GetArabicPrayerName(prayerName);
        }

        // Taraweeh / Qiyam.
        if (isNightPrayer)
        {
            // Default: 5 Tasleems = 10 Rakahs.
            if (rakahCountText != null)
            {
                rakahCountText.text = ToArabicDigits((nightPrayerTasleemCount * 2).ToString());
            }

            // Temporary default time.

            string defaultTime = "";

            if (prayerName == "Taraweeh")
            {
                pendingTaraweehDefault = !PrayerSettingsSync.IqamaReady;
                defaultTime = pendingTaraweehDefault ? "" : GetDefaultTaraweehTime();
            }
            else if (prayerName == "Qiyam")
            {
                defaultTime =
                    "٠١:٠٠ ص";
            }

            if (nightPrayerTimeText != null)
                nightPrayerTimeText.text = ToArabicDigits(defaultTime);

            // Reuse the old Adhan value field
            // to show the night prayer time.
            if (adhanTimeText != null)
                adhanTimeText.text = ToArabicDigits(defaultTime);
            return;
        }

        // Fard prayers.
        if (rakahCountText != null)
        {
            rakahCountText.text = ToArabicDigits(GetRakahCount(prayerName).ToString());
        }

        switch (prayerName)
        {
            case "Fajr":
                CopyPrayerTimes(
                    imamSchedulePageUI.fajrTimeText,
                    imamSchedulePageUI.fajrIqamaTimeText
                );
                break;

            case "Dhuhr":
                CopyPrayerTimes(
                    imamSchedulePageUI.dhuhrTimeText,
                    imamSchedulePageUI.dhuhrIqamaTimeText
                );
                break;

            case "Asr":
                CopyPrayerTimes(
                    imamSchedulePageUI.asrTimeText,
                    imamSchedulePageUI.asrIqamaTimeText
                );
                break;

            case "Maghrib":
                CopyPrayerTimes(
                    imamSchedulePageUI.maghribTimeText,
                    imamSchedulePageUI.maghribIqamaTimeText
                );
                break;

            case "Isha":
                CopyPrayerTimes(
                    imamSchedulePageUI.ishaTimeText,
                    imamSchedulePageUI.ishaIqamaTimeText
                );
                break;
        }
    }
    /// <summary>
    /// Copies the displayed Adhan and Iqama times
    /// while forcing English digits.
    /// </summary>
    private void CopyPrayerTimes(TMP_Text sourceAdhan, TMP_Text sourceIqama)
    {
        if (adhanTimeText != null &&
            sourceAdhan != null)
        {
            adhanTimeText.text = ToArabicDigits(ForceEnglishDigits(sourceAdhan.text));
        }

        if (iqamaTimeText != null &&
            sourceIqama != null)
        {
            iqamaTimeText.text = ToArabicDigits(ForceEnglishDigits(sourceIqama.text));
        }
    }

    /// <summary>
    /// Converts the internal English prayer name
    /// to the Arabic name shown in the UI.
    /// </summary>
    private string GetArabicPrayerName(
        string prayerName)
    {
        switch (prayerName)
        {
            case "Fajr":
                return "الفجر";

            case "Dhuhr":
                return "الظهر";

            case "Asr":
                return "العصر";

            case "Maghrib":
                return "المغرب";

            case "Isha":
                return "العشاء";
            case "Taraweeh":
                return "التراويح";

            case "Qiyam":
                return "القيام";

            default:
                return "";

        }
    }
    private void UpdatePlanContext()
    {
        if (mosqueNameText != null)
            mosqueNameText.text = "مسجد النور";

        if (mosqueLocationText != null)
            mosqueLocationText.text = "الرياض";

        if (imamSchedulePageUI == null)
            return;

        DateTime selectedDate =
            imamSchedulePageUI.GetSelectedScheduleDate();

        CultureInfo arabicGregorian = new CultureInfo("ar-EG");

        string gregorianDate = selectedDate.ToString(
            "d MMMM yyyy",
            arabicGregorian
        );

        SetFormattedArabic(
            gregorianDateText,
            ToArabicDigits(gregorianDate)
        );

        SetFormattedArabic(
            hijriDateText,
            GetHijriDateText(selectedDate)
        );
    }

    /// <summary>
    /// Converts Arabic/Persian digits
    /// to English digits.
    /// </summary>
    private string ForceEnglishDigits(
        string input)
    {
        if (string.IsNullOrEmpty(input))
            return input;

        return input
            .Replace('٠', '0')
            .Replace('١', '1')
            .Replace('٢', '2')
            .Replace('٣', '3')
            .Replace('٤', '4')
            .Replace('٥', '5')
            .Replace('٦', '6')
            .Replace('٧', '7')
            .Replace('٨', '8')
            .Replace('٩', '9')
            .Replace('۰', '0')
            .Replace('۱', '1')
            .Replace('۲', '2')
            .Replace('۳', '3')
            .Replace('۴', '4')
            .Replace('۵', '5')
            .Replace('۶', '6')
            .Replace('۷', '7')
            .Replace('۸', '8')
            .Replace('۹', '9');
    }

    public void OpenPrayerTimePicker()
    {
        if (IsReadOnly)
        {
            Debug.Log(
                "[PrayerPlan] Action blocked: Read Only."
            );
            return;
        }

        if (imamSchedulePageUI == null)
            return;

        string prayerName =
            imamSchedulePageUI.SelectedPrayerName;

        string currentTime =
            nightPrayerTimeText != null
                ? nightPrayerTimeText.text
                : "";

        string normalized = ConvertTimeToDatabaseFormat(currentTime);

        DateTime parsedTime;

        bool parsed = DateTime.TryParseExact(
            normalized,
            "HH:mm:ss",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out parsedTime
        );

        if (parsed)
        {
            string hour =
                parsedTime.ToString(
                    "hh",
                    CultureInfo.InvariantCulture
                );

            string minute =
                parsedTime.ToString(
                    "mm",
                    CultureInfo.InvariantCulture
                );

            hourInput.SetTextWithoutNotify(
                ToArabicDigits(hour)
            );

            minuteInput.SetTextWithoutNotify(
                ToArabicDigits(minute)
            );

            periodDropdown.value =
                parsedTime.Hour >= 12
                    ? 1   // PM
                    : 0;  // AM
        }
        else
        {
            // Fallback defaults only if there is no valid time yet.
            if (prayerName == "Taraweeh")
            {
                hourInput.SetTextWithoutNotify("٠٩");
                minuteInput.SetTextWithoutNotify("٠٠");
                periodDropdown.value = 1;
            }
            else if (prayerName == "Qiyam")
            {
                hourInput.SetTextWithoutNotify("٠١");
                minuteInput.SetTextWithoutNotify("٠٠");
                periodDropdown.value = 0;
            }
        }

        if (timeErrorText != null)
            timeErrorText.gameObject.SetActive(false);

        if (prayerTimePickerPopup != null)
            prayerTimePickerPopup.SetActive(true);
    }
    public void CancelPrayerTimePicker()
    {
        if (prayerTimePickerPopup != null)
            prayerTimePickerPopup.SetActive(false);

        if (timeErrorText != null)
            timeErrorText.gameObject.SetActive(false);
    }

    public void SavePrayerTime()
    {
        if (IsReadOnly)
            return;

        if (imamSchedulePageUI == null ||
            hourInput == null ||
            minuteInput == null ||
            periodDropdown == null)
        {
            ShowTimeError("تعذر قراءة بيانات وقت الصلاة");
            return;
        }

        string prayerName = imamSchedulePageUI.SelectedPrayerName;

        if (prayerName != "Taraweeh" &&
            prayerName != "Qiyam")
        {
            ShowTimeError("تعديل الوقت متاح للتراويح والقيام فقط");
            return;
        }

        string hourText =
            NormalizeToEnglishDigits(hourInput.text);

        string minuteText =
            NormalizeToEnglishDigits(minuteInput.text);

        if (!int.TryParse(hourText, out int hour) ||
            hour < 1 || hour > 12)
        {
            ShowTimeError("الساعة يجب أن تكون من ١ إلى ١٢");
            return;
        }

        if (!int.TryParse(minuteText, out int minute) ||
            minute < 0 || minute > 59)
        {
            ShowTimeError("الدقائق يجب أن تكون من ٠ إلى ٥٩");
            return;
        }

        int selectedPeriod = periodDropdown.value;

        if (selectedPeriod != 0 && selectedPeriod != 1)
        {
            ShowTimeError("اختاري صباحًا أو مساءً");
            return;
        }

        // Convert 12-hour clock to 24-hour clock.
        int hour24 = hour % 12;

        if (selectedPeriod == 1)
            hour24 += 12;

        DateTime selectedDate =
            imamSchedulePageUI.GetSelectedScheduleDate().Date;

        // AM means after midnight of the following calendar day.
        DateTime candidate =
            selectedDate.AddHours(hour24).AddMinutes(minute);

        if (selectedPeriod == 0)
            candidate = candidate.AddDays(1);

        PrayerTimesManager manager = PrayerTimesManager.Instance;

        if (manager == null)
        {
            ShowTimeError("مواقيت الصلاة غير جاهزة");
            return;
        }

        // Prevent duplicate saves while checking prayer times.
        if (nightPrayerTimeValidationRunning)
            return;

        nightPrayerTimeValidationRunning = true;

        manager.GetPrayerTimesForDate(
            selectedDate,
            (ishaSuccess, ishaTimes) =>
            {
                if (!ishaSuccess || ishaTimes == null)
                {
                    nightPrayerTimeValidationRunning = false;
                    ShowTimeError("تعذر تحميل وقت العشاء");
                    return;
                }

                DateTime isha =
                    selectedDate.Date.Add(ishaTimes.isha.TimeOfDay);

                DateTime nextDate = selectedDate.AddDays(1);

                manager.GetPrayerTimesForDate(
                    nextDate,
                    (fajrSuccess, fajrTimes) =>
                    {
                        nightPrayerTimeValidationRunning = false;

                        if (!isActiveAndEnabled ||
                            imamSchedulePageUI == null ||
                            imamSchedulePageUI.GetSelectedScheduleDate().Date
                                != selectedDate)
                            return;

                        if (!fajrSuccess || fajrTimes == null)
                        {
                            ShowTimeError("تعذر تحميل وقت الفجر");
                            return;
                        }

                        DateTime fajr =
                            nextDate.Add(fajrTimes.fajr.TimeOfDay);

                        // Both Taraweeh and Qiyam:
                        // after Isha and strictly before Fajr.
                        if (candidate <= isha || candidate >= fajr)
                        {
                            ShowTimeError(
                                "يجب أن يكون الوقت بعد أذان العشاء وقبل أذان الفجر"
                            );
                            return;
                        }

                        string period = selectedPeriod == 0 ? "ص" : "م";

                        string formattedTime = ToArabicDigits(
                            hour.ToString("00", CultureInfo.InvariantCulture) + ":" +
                            minute.ToString("00", CultureInfo.InvariantCulture)
                        ) + " " + period;

                        if (nightPrayerTimeText != null)
                        {
                            nightPrayerTimeText.isRightToLeftText = false;
                            nightPrayerTimeText.text = formattedTime;
                            pendingTaraweehDefault = false;
                            nightPrayerTimeEdited = true;
                        }

                        MarkPlanAsChanged();

                        if (prayerTimePickerPopup != null)
                            prayerTimePickerPopup.SetActive(false);

                        if (timeErrorText != null)
                            timeErrorText.gameObject.SetActive(false);
                    }
                );
            }
        );
    }

    private bool nightPrayerTimeValidationRunning = false;

    private void ShowTimeError(string message)
    {
        if (timeErrorText == null)
            return;

        var shapedText = new RTLTMPro.FastStringBuilder(
            RTLTMPro.RTLSupport.DefaultBufferSize
        );

        RTLTMPro.RTLSupport.FixRTL(
         message,
         shapedText,
         farsi: false,
         preserveNumbers: true
     );

        timeErrorText.isRightToLeftText = false;
        timeErrorText.text = shapedText.ToString();
        timeErrorText.gameObject.SetActive(true);
    }
    private void UpdatePrayerInfoLayout()
    {
        if (imamSchedulePageUI == null)
            return;

        string prayerName =
            imamSchedulePageUI.SelectedPrayerName;

        bool isNightPrayer =
            prayerName == "Taraweeh" ||
            prayerName == "Qiyam";

        // Night prayer settings cards.
        if (nightPrayerSettingsRow != null)
            nightPrayerSettingsRow.SetActive(isNightPrayer);

        // Fard only
        if (iqamaTimeRow != null)
            iqamaTimeRow.SetActive(!isNightPrayer);

        // Night prayers only
        if (rakahCountText != null)
        {
            Transform rakahCountRow =
                rakahCountText.transform.parent;

            if (rakahCountRow != null)
                rakahCountRow.gameObject.SetActive(isNightPrayer);
        }

        // Continuous reading appears for all prayers.
        if (continuousReadingRow != null)
            continuousReadingRow.SetActive(true);

        // Adhan row is used as prayer time row.
        if (adhanTimeRow != null)
            adhanTimeRow.SetActive(true);

        // Fard rakah cards are not used for Taraweeh/Qiyam.
        if (rakahCardsContainer != null)
        {
            rakahCardsContainer.gameObject.SetActive(
                !isNightPrayer
            );
        }
    }
    public void ValidateHourInput(string value)
    {
        value = NormalizeToEnglishDigits(value);

        // Remove anything that is not a digit.
        string digitsOnly = "";

        foreach (char c in value)
        {
            if (char.IsDigit(c))
                digitsOnly += c;
        }

        // Maximum 2 digits.
        if (digitsOnly.Length > 2)
            digitsOnly = digitsOnly.Substring(0, 2);

        if (hourInput != null)
        {
            hourInput.SetTextWithoutNotify(
                ToArabicDigits(digitsOnly)
            );
        }

        if (string.IsNullOrEmpty(digitsOnly))
        {
            ShowTimeError("أدخل الساعة");
            return;
        }

        if (!int.TryParse(digitsOnly, out int hour) ||
            hour < 1 ||
            hour > 12)
        {
            ShowTimeError("الساعة يجب أن تكون من ١ إلى ١٢");
            return;
        }

        HideTimeError();
    }
    public void ValidateMinuteInput(string value)
    {
        value = NormalizeToEnglishDigits(value);

        string digitsOnly = "";

        foreach (char c in value)
        {
            if (char.IsDigit(c))
                digitsOnly += c;
        }

        // Maximum 2 digits.
        if (digitsOnly.Length > 2)
            digitsOnly = digitsOnly.Substring(0, 2);

        if (minuteInput != null)
        {
            minuteInput.SetTextWithoutNotify(
                ToArabicDigits(digitsOnly)
            );
        }

        if (string.IsNullOrEmpty(digitsOnly))
        {
            ShowTimeError("أدخل الدقائق");
            return;
        }

        if (!int.TryParse(digitsOnly, out int minute) ||
            minute < 0 ||
            minute > 59)
        {
            ShowTimeError("الدقائق يجب أن تكون من ٠ إلى ٥٩");
            return;
        }

        HideTimeError();
    }
    private string NormalizeToEnglishDigits(string value)
    {
        if (string.IsNullOrEmpty(value))
            return value;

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
        if (string.IsNullOrEmpty(value))
            return value;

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
    private void HideTimeError()
    {
        if (timeErrorText != null)
            timeErrorText.gameObject.SetActive(false);
    }
    private void BuildTasleemCards()
    {
        if (imamSchedulePageUI == null ||
            tasleemCardsContainer == null ||
            tasleemCardPrefab == null)
        {
            return;
        }

        string prayerName =
            imamSchedulePageUI.SelectedPrayerName;

        bool isNightPrayer =
            prayerName == "Taraweeh" ||
            prayerName == "Qiyam";

        // Hide the whole container for the five Fard prayers.
        tasleemCardsContainer.gameObject.SetActive(
            isNightPrayer
        );

        if (!isNightPrayer)
            return;

        // Clear old generated Tasleem cards.
        foreach (Transform child in tasleemCardsContainer)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        // Default = 5 Tasleems.
        for (int i = 1; i <= nightPrayerTasleemCount; i++)
        {
            GameObject tasleemObject =
                Instantiate(
                    tasleemCardPrefab,
                    tasleemCardsContainer
                );

            TasleemCardUI tasleemCardUI =
                tasleemObject.GetComponent<TasleemCardUI>();

            if (tasleemCardUI != null)
            {
                tasleemCardUI.Setup(
                    i,
                    surahPickerUI
                );
            }
        }
    }

    public void SaveCurrentPlan()
    {
        if (IsReadOnly || isPlanLoading ||
            planLoadFailed || isPlanSaving)
        {
            Debug.LogWarning(
                "[PrayerPlan] Save blocked: not ready or already saving."
            );
            return;
        }

        StartCoroutine(SaveCurrentPlanCoroutine());
    }
    private bool isDeletingWholePlan = false;

    public bool CanRemoveWholePlan() =>
        !IsReadOnly && HasCurrentPlanContext && !isPlanSaving && !BlockUnsafeKhatmahWrite();

    public void DeleteWholePlanAndSave()
    {
        if (BlockUnsafeKhatmahWrite()) return;
        if (IsReadOnly || isPlanLoading ||
            planLoadFailed || isPlanSaving)
            return;

        isDeletingWholePlan = true;
        SaveCurrentPlan();
    }
    private IEnumerator SaveCurrentPlanCoroutine()
    {
        if (firstReadingDraft != null)
        {
            scheduleDataManager?.MarkLastOperationFailed();
            Debug.LogWarning("[PrayerPlan] Save stopped before RPC: a chain edit draft is still open.");
            ShowFeedback("أنهِ تعديل السلسلة قبل حفظ الخطة");
            yield break;
        }

        if (IsReadOnly || isPlanLoading ||
            planLoadFailed || isPlanSaving)
        {
            yield break;
        }

        isPlanSaving = true;
        GlobalUIManager.Instance.ShowLoading(
     isDeletingWholePlan
         ? "جاري حذف خطة الصلاة..."
         : "جاري حفظ خطة الصلاة..."
 );

        // Let Unity render the loading overlay.
        yield return null;

        yield return StartCoroutine(
            SaveCurrentPlanCoreCoroutine()
        );

        // Make sure saving is unlocked even after failure.
        isPlanSaving = false;

        if (GlobalUIManager.Instance != null)
        {
            GlobalUIManager.Instance.HideLoading();
        }

    }


    private IEnumerator SaveCurrentPlanCoreCoroutine()
    {
        if (isPlanLoading || planLoadFailed)
        {
            scheduleDataManager?.MarkLastOperationFailed();
            yield break;
        }

        if (imamSchedulePageUI == null)
        {
            Debug.LogError(
                "[PrayerPlan] ImamSchedulePageUI is missing."
            );

            if (scheduleDataManager != null)
                scheduleDataManager.MarkLastOperationFailed();

            yield break;
        }

        if (scheduleDataManager == null)
        {
            Debug.LogError(
                "[PrayerPlan] ScheduleDataManager is missing."
            );

            yield break;
        }

        bool allowed = false;
        yield return CheckAffectedPrayerDates(
            isDeletingWholePlan ? Array.Empty<ImamScheduleDataManager.RecitationRecord>() : remoteChainChanges.Keys,
            value => allowed = value);
        if (!allowed || !HasCurrentPlanContext)
        {
            scheduleDataManager.MarkLastOperationFailed();
            Debug.LogError($"[PrayerPlan] Save stopped before RPC | editable={allowed} | " +
                $"matchingPlanContext={HasCurrentPlanContext} | loaded schedule/day/prayer=" +
                $"{loadedScheduleId}/{loadedDayId}/{loadedPrayerId} | date={loadedPlanDate:yyyy-MM-dd}");
            ShowFeedback("تعذّر حفظ الخطة.");
            yield break;
        }

        string prayerName =
            imamSchedulePageUI.SelectedPrayerName;

        if (currentPlanHasKhatmahChain)
        {
            if (isDeletingWholePlan)
            {
                scheduleDataManager.MarkLastOperationFailed();
                ShowFeedback("حذف الختمة يتم من بطاقة الختمة فقط");
                isPlanSaving = false;
                yield break;
            }

            yield return StartCoroutine(SaveLoadedKhatmahChanges());
            if (scheduleDataManager.LastOperationSucceeded)
            {
                hasUnsavedChanges = false;
                originalPlanSnapshot = CapturePlanSnapshot();
                imamSchedulePageUI?.RefreshPrayerPlanStatusesAfterSave();
                monthlyCalendarUI?.RefreshAfterPrayerPlansChanged();
                ShowFeedback(pendingReadingDeletion ? "تم حذف القراءة وحفظ الخطة" : "تم حفظ قراءات الختمة",
                    isDeletion: pendingReadingDeletion);
                pendingReadingDeletion = false;
            }
            else
                ShowFeedback("تعذّر حفظ الخطة.");

            isPlanSaving = false;
            yield break;
        }

        if (isDeletingWholePlan)
        {
            yield return SaveClearedPrayerReadings(prayerName);
            if (!scheduleDataManager.LastOperationSucceeded)
            {
                ShowFeedback("تعذّر حفظ الخطة.");
                yield break;
            }

            isDeletingWholePlan = false;
            pendingReadingDeletion = false;
            hasUnsavedChanges = false;
            originalPlanSnapshot = CapturePlanSnapshot();
            imamSchedulePageUI.RefreshPrayerPlanStatusesAfterSave();
            monthlyCalendarUI?.RefreshAfterPrayerPlansChanged();
            ShowFeedback("تم حذف قراءات الصلاة", isDeletion: true);
            yield break;
        }

        bool isNightPrayer =
            prayerName == "Taraweeh" ||
            prayerName == "Qiyam";

        int completionPercentage =
            CalculateCompletionPercentage();

        Debug.Log(
            "[PrayerPlan] Starting full plan save...\n" +
            "ScheduleId = " + loadedScheduleId + " | DayId = " + loadedDayId +
            " | Date = " + loadedPlanDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "\n" +
            "Prayer = " + prayerName + "\n" +
            "Completion = " +
            completionPercentage + "%"
        );

        string prayerTime;
        string iqamaTime;
        var savedPrayer = scheduleDataManager.LoadedPrayer;

        if (savedPrayer != null && !nightPrayerTimeEdited)
        {
            prayerTime = savedPrayer.prayer_time;
            iqamaTime = savedPrayer.iqama_time;
        }
        else if (isNightPrayer)
        {
            prayerTime = GetPrayerTimeForDatabase();
            iqamaTime = "";
        }
        else
        {
            bool timesReady =
                imamSchedulePageUI.TryGetFardPrayerTimesForDatabase(
                    prayerName,
                    out prayerTime,
                    out iqamaTime
                );

            if (!timesReady)
            {
                Debug.LogError(
                    "[PrayerPlan] Prayer times are not ready."
                );

                ShowFeedback("مواقيت الصلاة غير جاهزة");
                scheduleDataManager.MarkLastOperationFailed();
                yield break;
            }
        }
        if (string.IsNullOrWhiteSpace(prayerTime) ||
            (savedPrayer == null && !isNightPrayer && string.IsNullOrWhiteSpace(iqamaTime)))
        {
            Debug.LogError("[PrayerPlan] Missing valid prayer time.");
            ShowFeedback("تعذر تجهيز وقت الصلاة");
            scheduleDataManager.MarkLastOperationFailed();
            yield break;
        }
        int? tasleemCount =
            isNightPrayer
                ? nightPrayerTasleemCount
                : null;


        if (!ValidateReadingCards())
        {
            Debug.LogWarning("[PrayerPlan] Save stopped before RPC: an incomplete reading card was found.");
            scheduleDataManager.MarkLastOperationFailed();
            ShowFeedback("توجد قراءة غير مكتملة في الخطة");
            yield break;
        }
        yield return StartCoroutine(SaveManualChainChanges(
            prayerName, prayerTime, iqamaTime, completionPercentage, tasleemCount));
        if (!scheduleDataManager.LastOperationSucceeded)
        {
            ShowFeedback("تعذّر حفظ الخطة.");
            yield break;
        }

        Debug.Log(
            "[PrayerPlan] FULL PLAN SAVED SUCCESSFULLY.\n" +
            "Prayer = " + prayerName
        );



        hasUnsavedChanges = false;
        nightPrayerTimeEdited = false;
        originalPlanSnapshot = CapturePlanSnapshot();

        if (imamSchedulePageUI != null &&
            imamSchedulePageUI.isActiveAndEnabled)
        {
            imamSchedulePageUI.RefreshPrayerPlanStatusesAfterSave();
        }
        monthlyCalendarUI?.RefreshAfterPrayerPlansChanged();
        ShowFeedback(
            isDeletingWholePlan
                ? "تم حذف الخطة بنجاح"
                : pendingReadingDeletion ? "تم حذف القراءة وحفظ الخطة" : "تم حفظ الخطة بنجاح",
            isDeletion: isDeletingWholePlan || pendingReadingDeletion
        );
        pendingReadingDeletion = false;
        isPlanSaving = false;
    }
    private bool ValidateReadingCards()
    {
        SurahReadingCardUI[] readings =
GetComponentsInChildren<SurahReadingCardUI>(false);
        foreach (SurahReadingCardUI reading in readings)
        {
            if (reading == null)
                continue;

            if (reading.SurahNumber < 1 ||
                reading.SurahNumber > 114 ||
                reading.StartAyah < 1 ||
                reading.EndAyah < reading.StartAyah)
            {
                Debug.LogError(
                    "[PrayerPlan] Invalid reading card: " +
                    reading.gameObject.name +
                    " | Surah = " + reading.SurahNumber +
                    " | Start = " + reading.StartAyah +
                    " | End = " + reading.EndAyah
                );

                return false;
            }
        }

        return true;
    }

    private IEnumerator SaveThenSwitchToPrayerCoroutine(
    string nextPrayerName)
    {

        if (isPlanLoading || planLoadFailed)
        {
            Debug.LogWarning(
                "[ContinuousReading] Switch blocked: plan not ready."
            );
            yield break;
        }

        if (imamSchedulePageUI == null ||
            scheduleDataManager == null)
        {
            Debug.LogError(
                "[ContinuousReading] " +
                "Cannot save and switch: missing references."
            );

            hasPendingCrossPrayerContinuation = false;
            yield break;
        }

        int version = planLoadVersion;
        bool allowed = false;
        yield return WithDelayedContinuousLoading(
            CheckContinuationDestination(pendingCrossPrayerTargetDate, value => allowed = value),
            "Check next add destination", "جاري التحقق من الصلاة التالية...");
        if (!allowed || version != planLoadVersion)
        {
            hasPendingCrossPrayerContinuation = false;
            pendingCrossPrayerSourceCard = null;
            yield break;
        }

        // نحفظ خطة الصلاة الحالية أولًا.
        scheduleDataManager.MarkLastOperationFailed();
        yield return StartCoroutine(
            SaveCurrentPlanCoroutine()
        );

        // إذا فشل الحفظ، لا ننتقل.
        if (!scheduleDataManager.LastOperationSucceeded)
        {
            Debug.LogError(
                "[ContinuousReading] " +
                "Switch cancelled because save failed."
            );

            hasPendingCrossPrayerContinuation = false;

            ShowFeedback(
                "تعذر حفظ الخطة، لم يتم الانتقال"
            );

            yield break;
        }

        // الحفظ نجح، ننتقل للصلاة التالية إذا بقيت الخطة نفسها مفتوحة.
        if (version == planLoadVersion && isActiveAndEnabled && hasPendingCrossPrayerContinuation)
        {
            pendingCrossPrayerSource = null;
            if (pendingCrossPrayerSourceCard != null &&
                !loadedReadingRows.TryGetValue(pendingCrossPrayerSourceCard, out pendingCrossPrayerSource))
            {
                hasPendingCrossPrayerContinuation = false;
                pendingCrossPrayerSourceCard = null;
                ShowFeedback("تعذر تحديد القراءة الأولى المحفوظة");
                yield break;
            }

            pendingCrossPrayerSourceCard = null;
            imamSchedulePageUI.SwitchToPrayerPlan(nextPrayerName, pendingCrossPrayerTargetDate);
        }
    }

    private string CapturePlanSnapshot()
    {
        System.Text.StringBuilder snapshot =
            new System.Text.StringBuilder();

        string prayerName =
            imamSchedulePageUI != null
                ? imamSchedulePageUI.SelectedPrayerName
                : "";

        snapshot.Append(prayerName).Append("|");

        bool isNightPrayer =
            prayerName == "Taraweeh" ||
            prayerName == "Qiyam";

        if (isNightPrayer)
        {
            snapshot.Append(nightPrayerTasleemCount).Append("|");

            if (nightPrayerTimeText != null)
                snapshot.Append(
                    ConvertTimeToDatabaseFormat(
                        nightPrayerTimeText.text
                    )
                ).Append("|");
        }

        Transform root =
            isNightPrayer
                ? tasleemCardsContainer
                : rakahCardsContainer;

        AppendReadingsToSnapshot(root, snapshot);

        if (isNightPrayer &&
            shafWitrContainer != null &&
            shafWitrContainer.gameObject.activeInHierarchy)
        {
            AppendReadingsToSnapshot(
                shafWitrContainer,
                snapshot
            );
        }

        return snapshot.ToString();
    }

    private void AppendReadingsToSnapshot(
        Transform container,
        System.Text.StringBuilder snapshot)
    {
        if (container == null)
            return;

        RakahCardUI[] rakahs =
            container.GetComponentsInChildren<RakahCardUI>(false);

        foreach (RakahCardUI rakah in rakahs)
        {
            snapshot.Append("R:")
                .Append(rakah.transform.parent != null
                    ? rakah.transform.parent.GetSiblingIndex()
                    : -1)
                .Append(":")
                .Append(rakah.RakahNumber)
                .Append("[");


            SurahReadingCardUI[] readings =
                rakah.GetReadingCards();

            foreach (SurahReadingCardUI reading in readings)
            {
                if (reading == null ||
                    !reading.gameObject.activeSelf)
                    continue;

                snapshot.Append(reading.SurahNumber)
                    .Append(":")
                    .Append(reading.StartAyah)
                    .Append("-")
                    .Append(reading.EndAyah)
                    .Append(":")
                    .Append(reading.ChainId ?? "")
                    .Append(":")
                    .Append(reading.ChainOrder)
                    .Append(";");
            }

            snapshot.Append("]");
        }
    }


    private void RefreshUnsavedChanges()
    {
        if (isPlanLoading ||
            planLoadFailed ||
            originalPlanSnapshot == null)
        {
            hasUnsavedChanges = false;
            return;
        }

        hasUnsavedChanges =
            remoteChainChanges.Count > 0 || CapturePlanSnapshot() != originalPlanSnapshot;
    }


    public void MarkPlanAsChanged()
    {
        if (isPlanLoading)
            return;

        // Allow Unity to finish Destroy() after deleting a card.
        StartCoroutine(RefreshUnsavedChangesNextFrame());
    }

    private IEnumerator RefreshUnsavedChangesNextFrame()
    {
        yield return null;
        RefreshUnsavedChanges();
    }


    public void TryClosePrayerPlan()
    {
        if (isPlanLoading || isPlanSaving)
        {
            Debug.LogWarning(
                "[PrayerPlan] Cannot close while loading or saving."
            );
            return;
        }

        StartCoroutine(TryClosePrayerPlanNextFrame());
    }

    private IEnumerator TryClosePrayerPlanNextFrame()
    {
        // Wait until Unity finishes pending Destroy() calls.
        yield return new WaitForEndOfFrame();

        if (!isActiveAndEnabled || isPlanLoading || isPlanSaving)
            yield break;

        if (planLoadFailed)
        {
            ClosePrayerPlanDirectly();
            yield break;
        }

        RefreshUnsavedChanges();

        if (hasUnsavedChanges)
        {
            if (unsavedChangesPopup != null)
                unsavedChangesPopup.SetActive(true);

            yield break;
        }

        ClosePrayerPlanDirectly();
    }

    private void ClosePrayerPlanDirectly()
    {
        if (prayerPlanBackButton != null)
            prayerPlanBackButton.SetActive(false);

        if (prayerPlanPage != null)
            prayerPlanPage.SetActive(false);

        if (imamSchedulePage != null)
            imamSchedulePage.SetActive(true);
    }

    private void BuildShafAndWitrCards()
    {
        if (imamSchedulePageUI == null ||
            shafWitrContainer == null ||
            tasleemCardPrefab == null)
        {
            return;
        }

        string prayerName =
            imamSchedulePageUI.SelectedPrayerName;

        bool isLastTenNights =
      imamSchedulePageUI.IsLastTenNightsOfRamadan;

        // Before the last ten nights:
        // Shaf and Witr belong to Taraweeh.
        //
        // During the last ten nights:
        // Shaf and Witr belong to Qiyam.
        bool shouldShowShafWitr =
            (!isLastTenNights && prayerName == "Taraweeh") ||
            (isLastTenNights && prayerName == "Qiyam");

        shafWitrContainer.gameObject.SetActive(
            shouldShowShafWitr
        );

        if (!shouldShowShafWitr)
            return;

        // Clear old Shaf/Witr cards.
        foreach (Transform child in shafWitrContainer)
        {
            Destroy(child.gameObject);
        }

        // Shaf card.
        GameObject shafObject =
            Instantiate(
                tasleemCardPrefab,
                shafWitrContainer
            );

        TasleemCardUI shafCard =
            shafObject.GetComponent<TasleemCardUI>();

        if (shafCard != null)
        {
            shafCard.SetupSpecialPrayer(
                "الشفع",
                2,
                surahPickerUI
            );
        }

        // Witr card.
        GameObject witrObject =
            Instantiate(
                tasleemCardPrefab,
                shafWitrContainer
            );

        TasleemCardUI witrCard =
            witrObject.GetComponent<TasleemCardUI>();

        if (witrCard != null)
        {
            witrCard.SetupSpecialPrayer(
                "الوتر",
                1,
                surahPickerUI
            );
        }
    }
    private int CalculateCompletionPercentage()
    {
        if (imamSchedulePageUI == null)
            return 0;

        string prayerName =
            imamSchedulePageUI.SelectedPrayerName;

        bool isNightPrayer =
            prayerName == "Taraweeh" ||
            prayerName == "Qiyam";

        int totalEligibleRakahs = 0;
        int completedRakahs = 0;

        // -------------------------
        // Five Fard prayers
        // -------------------------
        if (!isNightPrayer)
        {
            RakahCardUI[] rakahs =
                rakahCardsContainer
                    .GetComponentsInChildren<RakahCardUI>(
                        true
                    );

            foreach (RakahCardUI rakah in rakahs)
            {
                if (!rakah.AllowsAdditionalReading)
                    continue;

                totalEligibleRakahs++;

                SurahReadingCardUI[] readings =
                    rakah.GetReadingCards();

                if (readings != null &&
                    readings.Length > 0)
                {
                    completedRakahs++;
                }
            }
        }



        // -------------------------
        // Taraweeh / Qiyam
        // -------------------------
        else
        {
            TasleemCardUI[] tasleemCards =
                tasleemCardsContainer
                    .GetComponentsInChildren<TasleemCardUI>(
                        true
                    );

            foreach (TasleemCardUI tasleem in tasleemCards)
            {
                RakahCardUI[] rakahs =
                    tasleem.GetRakahCards();

                foreach (RakahCardUI rakah in rakahs)
                {
                    totalEligibleRakahs++;

                    SurahReadingCardUI[] readings =
                        rakah.GetReadingCards();

                    if (readings != null &&
                        readings.Length > 0)
                    {
                        completedRakahs++;
                    }
                }
            }
            }





        if (totalEligibleRakahs == 0)
            return 0;

        int percentage =
            Mathf.RoundToInt(
                (completedRakahs /
                (float)totalEligibleRakahs) * 100f
            );

        Debug.Log(
            "[PrayerPlan] Completion calculated.\n" +
            "Prayer = " + prayerName + "\n" +
            "Completed = " + completedRakahs + "\n" +
            "Eligible = " + totalEligibleRakahs + "\n" +
            "Percentage = " + percentage + "%"
        );

        return percentage;
    }
    private string GetPrayerTimeForDatabase()
    {
        if (imamSchedulePageUI == null)
            return "";

        string prayerName =
            imamSchedulePageUI.SelectedPrayerName;

        string displayTime;

        if (prayerName == "Taraweeh" ||
            prayerName == "Qiyam")
        {
            displayTime =
                nightPrayerTimeText != null
                    ? nightPrayerTimeText.text
                    : "";
        }
        else
        {
            displayTime =
                adhanTimeText != null
                    ? adhanTimeText.text
                    : "";
        }

        return ConvertTimeToDatabaseFormat(
            displayTime
        );
    }

    private string GetIqamaTimeForDatabase()
    {
        if (imamSchedulePageUI == null)
            return "";

        string prayerName =
            imamSchedulePageUI.SelectedPrayerName;

        // Taraweeh and Qiyam do not use Iqama here.
        if (prayerName == "Taraweeh" ||
            prayerName == "Qiyam")
        {
            return "";
        }

        string displayTime =
            iqamaTimeText != null
                ? iqamaTimeText.text
                : "";

        return ConvertTimeToDatabaseFormat(
            displayTime
        );
    }


    private string ConvertTimeToDatabaseFormat(string displayTime)
    {
        if (string.IsNullOrWhiteSpace(displayTime))
            return "";

        // Normalize Arabic/Persian digits and remove
        // hidden RTL marks and special whitespace.
        string normalized = ForceEnglishDigits(displayTime)
            .Replace("\u200E", "")
            .Replace("\u200F", "")
            .Replace("\u061C", "")
            .Replace("\u202A", "")
            .Replace("\u202B", "")
            .Replace("\u202C", "")
            .Replace("\u2066", "")
            .Replace("\u2067", "")
            .Replace("\u2068", "")
            .Replace("\u2069", "")
            .Replace("\u00A0", " ")
            .Trim();

        normalized = normalized
            .Replace("ص", " AM")
            .Replace("م", " PM");

        normalized = System.Text.RegularExpressions.Regex
            .Replace(normalized, @"\s+", " ")
            .Trim();

        string[] formats =
        {
        "hh:mm tt",
        "h:mm tt",
        "HH:mm",
        "H:mm",
        "HH:mm:ss"
    };

        if (DateTime.TryParseExact(
            normalized,
            formats,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out DateTime parsedTime))
        {
            string databaseTime = parsedTime.ToString(
                "HH:mm:ss",
                CultureInfo.InvariantCulture
            );

            Debug.Log(
                "[PrayerPlan] Time converted: " +
                displayTime + " -> " + databaseTime
            );

            return databaseTime;
        }

        Debug.LogError(
            "[PrayerPlan] Failed to convert time. " +
            "Original = " + displayTime +
            " | Normalized = " + normalized
        );

        return "";
    }

    private IEnumerator SaveFardRakahsCoroutine(
    string prayerName,
    int startingRakahId)
    {
        int nextRakahId = startingRakahId;

        RakahCardUI[] rakahs =
            rakahCardsContainer
                .GetComponentsInChildren<RakahCardUI>(
                    true
                );

        foreach (RakahCardUI rakah in rakahs)
        {
            int currentRakahId = nextRakahId;

            yield return StartCoroutine(
                scheduleDataManager
                    .SaveRakahCoroutine(
                        prayerName,
                        currentRakahId,
                        rakah.RakahNumber,
                        null,
                        "main"
                    )
            );

            if (!scheduleDataManager.LastOperationSucceeded)
            {
                Debug.LogError(
                    "[PrayerPlan] STOPPED while saving Fard Rakah.\n" +
                    "Prayer = " + prayerName + "\n" +
                    "RakahNumber = " + rakah.RakahNumber
                );

                yield break;
            }

            SurahReadingCardUI[] readings =
                rakah.GetReadingCards();

            for (int i = 0; i < readings.Length; i++)
            {
                SurahReadingCardUI reading =
                    readings[i];

                Debug.Log(
                    "[PrayerPlan SURAH DEBUG] " +
                    "SurahNumber = " + reading.SurahNumber +
                    " | StartAyah = " + reading.StartAyah +
                    " | EndAyah = " + reading.EndAyah
                );


                int recitationId = i + 1;

                yield return StartCoroutine(
           scheduleDataManager
               .SaveRecitationCoroutine(
                   prayerName,
                   currentRakahId,
                   recitationId,
                   reading.SurahNumber,
                   reading.StartAyah,
                   reading.EndAyah,
                   reading.ChainId,
                   reading.ChainOrder
               )
       );

                if (!scheduleDataManager.LastOperationSucceeded)
                {
                    Debug.LogError(
                        "[PrayerPlan] STOPPED while saving Fard Recitation.\n" +
                        "Prayer = " + prayerName + "\n" +
                        "RakahNumber = " + rakah.RakahNumber + "\n" +
                        "RecitationId = " + recitationId
                    );

                    yield break;
                }
            }

            nextRakahId++;
        }

        scheduleDataManager.MarkLastOperationSuccessful();

        Debug.Log(
            "[PrayerPlan] Fard Rakahs saved successfully.\n" +
            "Prayer = " + prayerName
        );
    }
    private IEnumerator SaveNightPrayerRakahsCoroutine(
    string prayerName,
    int startingRakahId)
    {
        int nextRakahId = startingRakahId;

        TasleemCardUI[] tasleemCards =
            tasleemCardsContainer
                .GetComponentsInChildren<TasleemCardUI>(
                    true
                );

        foreach (TasleemCardUI tasleem in tasleemCards)
        {
            RakahCardUI[] rakahs =
                tasleem.GetRakahCards();

            foreach (RakahCardUI rakah in rakahs)
            {
                int currentRakahId =
                    nextRakahId;

                yield return StartCoroutine(
                    scheduleDataManager
                        .SaveRakahCoroutine(
                            prayerName,
                            currentRakahId,
                            rakah.RakahNumber,
                            tasleem.TasleemNumber,
                            "main"
                        )
                );

                if (!scheduleDataManager.LastOperationSucceeded)
                {
                    Debug.LogError(
                        "[PrayerPlan] STOPPED while saving Night Rakah.\n" +
                        "Prayer = " + prayerName + "\n" +
                        "Tasleem = " + tasleem.TasleemNumber + "\n" +
                        "RakahNumber = " + rakah.RakahNumber
                    );

                    yield break;
                }

                yield return StartCoroutine(
                    SaveReadingsForRakahCoroutine(
                        prayerName,
                        currentRakahId,
                        rakah
                    )
                );

                if (!scheduleDataManager.LastOperationSucceeded)
                    yield break;

                nextRakahId++;
            }
        }

        if (shafWitrContainer != null &&
            shafWitrContainer.gameObject.activeInHierarchy)
        {
            TasleemCardUI[] specialCards =
                shafWitrContainer
                    .GetComponentsInChildren<TasleemCardUI>(
                        true
                    );

            foreach (TasleemCardUI special in specialCards)
            {
                RakahCardUI[] rakahs =
                    special.GetRakahCards();

                foreach (RakahCardUI rakah in rakahs)
                {
                    int currentRakahId =
                        nextRakahId;

                    yield return StartCoroutine(
                        scheduleDataManager
                            .SaveRakahCoroutine(
                                prayerName,
                                currentRakahId,
                                rakah.RakahNumber,
                                null,
                                special.Section
                            )
                    );

                    if (!scheduleDataManager.LastOperationSucceeded)
                    {
                        Debug.LogError(
                            "[PrayerPlan] STOPPED while saving " +
                            special.Section +
                            " Rakah."
                        );

                        yield break;
                    }

                    yield return StartCoroutine(
                        SaveReadingsForRakahCoroutine(
                            prayerName,
                            currentRakahId,
                            rakah
                        )
                    );

                    if (!scheduleDataManager.LastOperationSucceeded)
                        yield break;

                    nextRakahId++;
                }
            }
        }

        scheduleDataManager.MarkLastOperationSuccessful();

        Debug.Log(
            "[PrayerPlan] Night prayer Rakahs saved successfully.\n" +
            "Prayer = " + prayerName
        );
    }
    private IEnumerator SaveReadingsForRakahCoroutine(
    string prayerName,
    int rakahId,
    RakahCardUI rakah)
    {
        SurahReadingCardUI[] readings =
            rakah.GetReadingCards();

        if (readings == null ||
            readings.Length == 0)
        {
            scheduleDataManager
                .MarkLastOperationSuccessful();

            yield break;
        }

        for (int i = 0; i < readings.Length; i++)
        {
            SurahReadingCardUI reading =
                readings[i];

            int recitationId = i + 1;

            yield return StartCoroutine(
          scheduleDataManager.SaveRecitationCoroutine(
              prayerName,
              rakahId,
              recitationId,
              reading.SurahNumber,
              reading.StartAyah,
              reading.EndAyah,
              reading.ChainId,
              reading.ChainOrder
          )
      );

            if (!scheduleDataManager.LastOperationSucceeded)
            {
                Debug.LogError(
                    "[PrayerPlan] STOPPED while saving Recitation.\n" +
                    "Prayer = " + prayerName + "\n" +
                    "RakahId = " + rakahId + "\n" +
                    "RecitationId = " + recitationId
                );

                yield break;
            }
        }

        scheduleDataManager
            .MarkLastOperationSuccessful();
    }
    private void ShowFeedback(string message, bool isDeletion = false)
    {
        if (feedbackPanel == null || feedbackText == null)
            return;
        bool isSuccess = message.StartsWith("تم ", StringComparison.Ordinal);
        bool isError = message.Contains("تعذر") || message.Contains("تعذّر") ||
            message.Contains("فشل") || message.Contains("غير متاح");
        Image card = feedbackBackground != null ? feedbackBackground : feedbackPanel.GetComponent<Image>();
        if (card != null)
            card.color = new Color32(255, 249, 245, 255);

        feedbackText.enableAutoSizing = false;
        feedbackText.fontSize = 35;
        feedbackText.color = isError || isDeletion ? new Color32(153, 45, 45, 255)
            : isSuccess ? new Color32(36, 107, 69, 255)
            : new Color32(94, 47, 57, 255);
        SetFormattedArabic(feedbackText, message);

        feedbackPanel.SetActive(true);
        feedbackPanel.transform.SetAsLastSibling();

        StopCoroutine(nameof(HideFeedbackAfterDelay));
        StartCoroutine(HideFeedbackAfterDelay());
    }
    public void MarkReadingDeletionPending()
    {
        pendingReadingDeletion = true;
        MarkPlanAsChanged();
        ShowFeedback("الحذف معلّق حتى حفظ الخطة");
    }

    public void ShowPlanFeedback(string message)
    {
        ShowFeedback(message);
    }

    private IEnumerator HideFeedbackAfterDelay()
    {
        yield return new WaitForSeconds(2f);

        if (feedbackPanel != null)
            feedbackPanel.SetActive(false);
    }

    public void SaveAndExit()
    {
        if (IsReadOnly ||
            isPlanLoading ||
            planLoadFailed ||
            isPlanSaving)
        {
            Debug.LogWarning(
                "[PrayerPlan] Save and Exit blocked: not ready."
            );
            return;
        }

        StartCoroutine(SaveAndExitCoroutine());
    }


    private IEnumerator SaveAndExitCoroutine()
    {
        if (isPlanLoading || isPlanSaving || scheduleDataManager == null)
            yield break;

        bool wasDeletion = isDeletingWholePlan || pendingReadingDeletion;
        scheduleDataManager.MarkLastOperationFailed();
        yield return StartCoroutine(
            SaveCurrentPlanCoroutine()
        );

        if (!scheduleDataManager.LastOperationSucceeded)
        {
            Debug.LogError(
                "[PrayerPlan] Save and Exit cancelled: save failed."
            );
            yield break;
        }

        if (unsavedChangesPopup != null)
            unsavedChangesPopup.SetActive(false);

        ClosePrayerPlanDirectly();
        imamSchedulePageUI?.ShowPrayerPlanSavedToast(wasDeletion);
    }



    public void ExitWithoutSaving()
    {
        if (isPlanSaving)
        {
            Debug.LogWarning(
                "[PrayerPlan] Cannot exit while saving."
            );
            return;
        }

        hasUnsavedChanges = false;

        if (unsavedChangesPopup != null)
            unsavedChangesPopup.SetActive(false);

        ClosePrayerPlanDirectly();
    }


    public void CancelExit()
    {
        if (unsavedChangesPopup != null)
            unsavedChangesPopup.SetActive(false);

    }
    private IEnumerator LoadCurrentPlanWhenReady(int loadVersion)
    {
        if (scheduleDataManager == null ||
            imamSchedulePageUI == null)
        {
            Debug.LogError(
                "[PrayerPlan] Missing references."
            );

            FinishPlanLoading(false, loadVersion); 
            yield break;
        }

        float startTime = Time.realtimeSinceStartup;

        DateTime requestedDate = imamSchedulePageUI.GetSelectedScheduleDate();
        if (!scheduleDataManager.IsScheduleReadyFor(requestedDate) &&
            (!scheduleDataManager.HasSelectedDate || scheduleDataManager.SelectedGregorianDate.Date != requestedDate.Date))
        {
            scheduleDataManager.SetSelectedDate(
                requestedDate, RamadanEvaluationClock.GetYear(requestedDate),
                RamadanEvaluationClock.GetMonth(requestedDate), RamadanEvaluationClock.GetDayOfMonth(requestedDate));
        }
        else if (!scheduleDataManager.IsScheduleReadyFor(requestedDate) &&
                 !scheduleDataManager.IsScheduleLoadInProgress)
        {
            scheduleDataManager.LoadOrCreateCurrentMonthSchedule();
        }

        while (!scheduleDataManager.IsScheduleReadyFor(requestedDate))
        {
            if (loadVersion != planLoadVersion || !isActiveAndEnabled)
                yield break;
            if ((!scheduleDataManager.IsScheduleLoadInProgress &&
                 !string.IsNullOrEmpty(scheduleDataManager.ScheduleLoadFailure)) ||
                Time.realtimeSinceStartup - startTime > 15f)
            {
                planLoadFailureReason = scheduleDataManager.ScheduleLoadFailure ??
                    "انتهت مهلة تحميل الجدول واليوم المحدد";

                FinishPlanLoading(false, loadVersion);
                yield break;
            }

            yield return null;
        }

        string prayerName =
            imamSchedulePageUI.SelectedPrayerName;
        long requestedScheduleId = scheduleDataManager.CurrentScheduleId;
        decimal requestedDayId = scheduleDataManager.CurrentDayId;
        int requestedPrayerId = scheduleDataManager.GetCurrentPrayerId(prayerName);

        Debug.Log(
            "[PrayerPlan] Requesting saved plan: " +
            prayerName
        );

        yield return StartCoroutine(
            scheduleDataManager.LoadPrayerPlanCoroutine(prayerName)
        );
        if (loadVersion != planLoadVersion || !isActiveAndEnabled)
            yield break;

        var loadedPrayer = scheduleDataManager.LoadedPrayer;
        if (!scheduleDataManager.LastOperationSucceeded ||
            scheduleDataManager.CurrentScheduleId != requestedScheduleId ||
            scheduleDataManager.CurrentDayId != requestedDayId ||
            imamSchedulePageUI.SelectedPrayerName != prayerName ||
            imamSchedulePageUI.GetSelectedScheduleDate().Date != requestedDate.Date ||
            (loadedPrayer != null && (loadedPrayer.schedule_id != requestedScheduleId ||
                loadedPrayer.day_id != requestedDayId || loadedPrayer.prayer_id != requestedPrayerId)))
        {
            planLoadFailureReason = scheduleDataManager.PlanRequestFailure ??
                "تعذّر تحميل الخطة أو تغيّر اليوم والصلاة أثناء التحميل";
            Debug.LogError("[PrayerPlan] Could not load saved plan.");

            FinishPlanLoading(false, loadVersion);
            yield break;
        }

        if (loadedPrayer != null)
        {
            ApplyLoadedPlanToUI();
            ApplyReadOnlyStateToCards();

            Debug.Log(
                "[PrayerPlan] Saved plan applied to UI successfully."
            );
        }
        else
        {
            Debug.Log(
                "[PrayerPlan] No saved plan. Using empty plan."
            );
        }

        // Only khatmah-generated chains override the saved toggle preference.
        // Read after the server plan is loaded, not in OnEnable().
        loadedScheduleId = requestedScheduleId;
        loadedDayId = requestedDayId;
        loadedPrayerId = requestedPrayerId;
        loadedPlanDate = requestedDate.Date;
        manualReadingBaseline = CaptureManualReadingBaseline(scheduleDataManager.LoadedRecitations);
        bool linkedRakahs = false;
        bool hasOwnedReadings = Array.Exists(
            scheduleDataManager.LoadedRecitations ?? Array.Empty<ImamScheduleDataManager.RecitationRecord>(),
            row => row != null && row.KhatmahOwner != null);
        if (loadedPrayer != null && !IsReadOnly && !hasOwnedReadings)
            yield return scheduleDataManager.ReadKhatmahPrayerProtection(prayerName, value => linkedRakahs = value);
        if (loadVersion != planLoadVersion || !isActiveAndEnabled ||
            scheduleDataManager.CurrentScheduleId != requestedScheduleId ||
            scheduleDataManager.CurrentDayId != requestedDayId)
            yield break;

        ApplyKhatmahChainToggleAfterLoad(linkedRakahs);

        hasUnsavedChanges = false;
        originalPlanSnapshot = CapturePlanSnapshot();

        yield return StartCoroutine(
        FinishPlanLoadingAfterLayout(loadVersion)
    );
    }
    private IEnumerator FinishPlanLoadingAfterLayout(int loadVersion)
    {
        // Allow generated cards and pending Destroy calls to settle.
        yield return null;

        if (loadVersion != planLoadVersion || !isActiveAndEnabled)
            yield break;

        Canvas.ForceUpdateCanvases();

        if (prayerPlanContent != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(
                prayerPlanContent
            );
        }

        yield return new WaitForEndOfFrame();

        if (loadVersion != planLoadVersion || !isActiveAndEnabled)
            yield break;

        Canvas.ForceUpdateCanvases();

        if (prayerPlanContent != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(
                prayerPlanContent
            );
        }

        FinishPlanLoading(true, loadVersion);
    }

    // Existing save deletes and recreates all Rak'a rows.  Khatmah link FKs
    // forbid that; do not attempt a non-atomic destructive rewrite.
    private bool BlockUnsafeKhatmahWrite()
    {
        if (!currentPlanHasKhatmahChain) return false;
        isDeletingWholePlan = false;
        Debug.LogError("[PrayerPlan] Khatmah-managed prayer: legacy delete-and-recreate save blocked. Use a linked-row update RPC instead.");
        ShowFeedback("تعديل الختمة غير متاح حتى يكتمل الحفظ الآمن");
        return true;
    }

    // A khatmah chain is identified by the prefix written by khatmah_commit.
    // This changes UI state only; it does not create or modify a DB chain.
    private void ApplyKhatmahChainToggleAfterLoad(bool linkedRakahs)
    {
        currentPlanHasKhatmahChain = false;
        if (scheduleDataManager == null) return;

        bool hasKhatmahChain = linkedRakahs;
        var recitations = scheduleDataManager.LoadedRecitations;
        if (recitations != null)
        {
            foreach (var recitation in recitations)
            {
                if (recitation != null &&
                    !string.IsNullOrEmpty(recitation.chain_id) &&
                    recitation.chain_id.StartsWith(
                        "khatmah:", StringComparison.Ordinal))
                {
                    hasKhatmahChain = true;
                    break;
                }
            }
        }

        currentPlanHasKhatmahChain = hasKhatmahChain;
        if (continuousReadingToggle == null) return;

        // Leave the user's normal preference untouched for manual plans.
        bool shouldEnable = hasKhatmahChain ||
            PlayerPrefs.GetInt(ContinuousReadingKey, 0) == 1;

        continuousReadingToggle.SetIsOnWithoutNotify(shouldEnable);
        UpdateContinuousReadingVisual(shouldEnable);

        if (hasKhatmahChain)
            Debug.Log("[PrayerPlan] Khatmah chain detected; continuous reading enabled.");
    }

    private void FinishPlanLoading(bool success, int loadVersion)
    {
        if (loadVersion != planLoadVersion || !isActiveAndEnabled)
            return;

        isPlanLoading = false;
        planLoadFailed = !success;
        UpdateMutationControls();
        ApplyReadOnlyStateToCards();
        RefreshTasleemButtonState();
        currentPlanLoadCoroutine = null;

        if (!success)
        {
            Debug.LogError("[PrayerPlan] Failed to load prayer plan.");

            string reason = planLoadFailureReason ?? "تعذّر تحميل خطة الصلاة لليوم المحدد";
            ShowContinuousActionPopup("تعذّر تحميل الخطة", reason,
                "إعادة المحاولة", "رجوع", RetryPrayerPlanLoad, ClosePrayerPlanDirectly);
        }

        if (GlobalUIManager.Instance != null)
            GlobalUIManager.Instance.ReleaseLoading(this);

        if (success)
        {
            OpenPendingCrossPrayerContinuation();
        }
        else
        {
            hasPendingCrossPrayerContinuation = false;
        }
    }

    public void RetryPrayerPlanLoad()
    {
        if (!planLoadFailed || isPlanLoading || isPlanSaving || !isActiveAndEnabled)
            return;

        planLoadFailureReason = null;
        pendingReadingDeletion = false;
        planLoadFailed = false;
        isPlanLoading = true;
        UpdateMutationControls();
        ResetPrayerPlanView();
        GlobalUIManager.Instance?.AcquireLoading(this);
        GlobalUIManager.Instance?.ShowLoading("جاري تحميل خطة الصلاة...");
        currentPlanLoadCoroutine = StartCoroutine(LoadCurrentPlanWhenReady(++planLoadVersion));
    }

    internal static int ResolveNightTasleemCount(
        ImamScheduleDataManager.PrayerRecord prayer, ImamScheduleDataManager.RakahRecord[] rakahs)
    {
        int count = prayer.tasleem_count.GetValueOrDefault();
        if (rakahs != null)
        {
            foreach (var rakah in rakahs)
            {
                if (rakah != null && rakah.rakah_section == "main" &&
                    rakah.schedule_id == prayer.schedule_id && rakah.day_id == prayer.day_id &&
                    rakah.prayer_id == prayer.prayer_id)
                    count = Math.Max(count, rakah.tasleem_number);
            }
        }
        return count > 0 ? count : DefaultNightTasleemCount;
    }

    private void ApplyLoadedPlanToUI()
    {
        string prayerName =
            imamSchedulePageUI.SelectedPrayerName;

        bool isNightPrayer =
            prayerName == "Taraweeh" ||
            prayerName == "Qiyam";

        if (isNightPrayer)
        {
            var loadedPrayer = scheduleDataManager.LoadedPrayer;

            nightPrayerTasleemCount = ResolveNightTasleemCount(loadedPrayer, scheduleDataManager.LoadedRakahs);
            RefreshTasleemCountUI();

            if (!string.IsNullOrWhiteSpace(loadedPrayer.prayer_time))
            {
                string displayTime = ToArabicDigits(
                    ConvertDatabaseTimeToDisplay(loadedPrayer.prayer_time)
                );

                if (nightPrayerTimeText != null)
                    nightPrayerTimeText.text = displayTime;
                pendingTaraweehDefault = false;

                if (adhanTimeText != null)
                    adhanTimeText.text = displayTime;
            }
        }

        var loadedRakahs = scheduleDataManager.LoadedRakahs;

        if (loadedRakahs == null)
            return;

        foreach (var loadedRakah in loadedRakahs)
        {
            var loadedPrayer = scheduleDataManager.LoadedPrayer;
            if (loadedRakah == null || loadedPrayer == null ||
                loadedRakah.schedule_id != loadedPrayer.schedule_id ||
                loadedRakah.day_id != loadedPrayer.day_id ||
                loadedRakah.prayer_id != loadedPrayer.prayer_id)
                continue;

            RakahCardUI targetRakah = null;

            if (!isNightPrayer)
            {
                RakahCardUI[] cards =
                    rakahCardsContainer
                        .GetComponentsInChildren<RakahCardUI>(
                            true
                        );

                foreach (RakahCardUI card in cards)
                {
                    if (card.RakahNumber ==
                        (int)loadedRakah.rakah_number)
                    {
                        targetRakah = card;
                        break;
                    }
                }
            }
            else if (loadedRakah.rakah_section == "main")
            {
                TasleemCardUI[] tasleems =
                    tasleemCardsContainer.GetComponentsInChildren<TasleemCardUI>();

                foreach (TasleemCardUI tasleem in tasleems)
                {

                    if (loadedRakah.tasleem_number <= 0)
                        continue;

                    if (tasleem.TasleemNumber !=
                        loadedRakah.tasleem_number)
                        continue;


                    RakahCardUI[] cards =
                        tasleem.GetRakahCards();

                    foreach (RakahCardUI card in cards)
                    {
                        if (card.RakahNumber ==
                            (int)loadedRakah.rakah_number)
                        {
                            targetRakah = card;
                            break;
                        }
                    }

                    if (targetRakah != null)
                        break;
                }
            }
            else
            {
                TasleemCardUI[] specialCards =
                    shafWitrContainer
                        .GetComponentsInChildren<TasleemCardUI>(
                            true
                        );

                foreach (TasleemCardUI special in specialCards)
                {
                    if (special.Section !=
                        loadedRakah.rakah_section)
                        continue;

                    RakahCardUI[] cards =
                        special.GetRakahCards();

                    foreach (RakahCardUI card in cards)
                    {
                        if (card.RakahNumber ==
                            (int)loadedRakah.rakah_number)
                        {
                            targetRakah = card;
                            break;
                        }
                    }

                    if (targetRakah != null)
                        break;
                }
            }

            if (targetRakah != null)
            {
                if (loadedRakah.rakah_section == "main")
                    loadedKhatmahRakahIds[targetRakah] =
                        (int)loadedRakah.rakah_id;

                ApplyLoadedReadingsToRakah(
     targetRakah,
     (int)loadedRakah.rakah_id,
     replaceDefaultReadings: loadedRakah.rakah_section == "shaf" ||
                             loadedRakah.rakah_section == "witr"
 );
            }
        }

    }

    private string GetSurahNameFromDatabase(
    int surahNumber)
    {
        DatabaseManager databaseManager =
            FindFirstObjectByType<DatabaseManager>();

        if (databaseManager == null)
            return surahNumber.ToString();

        var surahs =
            databaseManager.GetAllSurahs();

        foreach (var surah in surahs)
        {
            if (surah.surahNumber ==
                surahNumber)
            {
                return surah.surahNameArabic;
            }
        }

        return surahNumber.ToString();
    }
    private void ApplyLoadedReadingsToRakah(
        RakahCardUI rakahCard,
        int loadedRakahId,
        bool replaceDefaultReadings = false)
    {
        if (rakahCard == null ||
            rakahCard.ReadingsContainer == null ||
            surahReadingCardPrefab == null)
        {
            return;
        }

        var recitations =
            scheduleDataManager.LoadedRecitations;

        if (recitations == null)
            return;

        foreach (var recitation in recitations)
        {
            if ((int)recitation.rakah_id != loadedRakahId)
                continue;
            if (recitation.surah_id <= 0)
                continue;
            if (replaceDefaultReadings)
            {
                foreach (var existingReading in rakahCard.GetReadingCards())
                {
                    if (existingReading == null)
                        continue;

                    existingReading.gameObject.SetActive(false);
                    existingReading.transform.SetParent(null, false);
                    Destroy(existingReading.gameObject);
                }

                replaceDefaultReadings = false;
            }
            
            int surahNumber = recitation.surah_id;

            string surahName =
                GetSurahNameFromDatabase(
                    surahNumber
                );
            int startAyah =
                recitation.start_ayah > 0
                    ? recitation.start_ayah
                    : 1;

            int endAyah =
                recitation.end_ayah > 0
                    ? recitation.end_ayah
                    : startAyah;

            GameObject readingObject =
                Instantiate(
                    surahReadingCardPrefab,
                    rakahCard.ReadingsContainer
                );

            SurahReadingCardUI readingCard =
                readingObject
                    .GetComponent<SurahReadingCardUI>();

            if (readingCard == null)
                continue;

            readingCard.SetSurahPickerUI(
                surahPickerUI
            );

            DatabaseManager databaseManager =
                FindFirstObjectByType<DatabaseManager>();

            int ayahCount =
                databaseManager != null
                    ? databaseManager
                        .GetAyahCount(surahNumber)
                    : -1;

            bool isFullSurah =
                startAyah == 1 &&
                ayahCount > 0 &&
                endAyah == ayahCount;

            readingCard.Setup(
                surahNumber,
                surahName,
                startAyah,
                endAyah,
                isFullSurah
            );
            loadedReadingRows[readingCard] = recitation;
            readingCard.SetContinuousChain(
         recitation.Membership,
         recitation.chain_order > 0
             ? (int?)recitation.chain_order
             : null
     );

            if (rakahCard.NoReadingText != null)
            {
                rakahCard.NoReadingText.SetActive(false);
            }
        }
    }
    private string ConvertDatabaseTimeToDisplay(
    string databaseTime)
    {
        if (string.IsNullOrWhiteSpace(databaseTime))
            return "";

        System.DateTime time;

        string[] formats =
        {
        "HH:mm:ss",
        "HH:mm"
    };

        if (!System.DateTime.TryParseExact(
            databaseTime,
            formats,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out time))
        {
            Debug.LogWarning(
                "[PrayerPlan] Could not display loaded time: " +
                databaseTime
            );

            return databaseTime;
        }

        string period =
            time.Hour < 12
                ? "ص"
                : "م";

        int hour12 =
            time.Hour % 12;

        if (hour12 == 0)
            hour12 = 12;

        return
            hour12.ToString("00") +
            ":" +
            time.Minute.ToString("00") +
            " " +
            period;
    }
    public bool IsReadOnly { get; private set; }

    public void SetReadOnly(bool readOnly)
    {
        IsReadOnly = readOnly;

        UpdateMutationControls();

        if (editNightPrayerTimeButton != null)
            editNightPrayerTimeButton.SetActive(!readOnly);

        if (minusTasleemButton != null)
            minusTasleemButton.gameObject.SetActive(!readOnly);

        if (plusTasleemButton != null)
            plusTasleemButton.gameObject.SetActive(!readOnly);

        ApplyReadOnlyStateToCards();

        Debug.Log(
            "[PrayerPlan] Read Only = " +
            IsReadOnly
        );
    }
    private void UpdateMutationControls()
    {
        bool canMutate = !IsReadOnly && HasCurrentPlanContext;
        if (saveButtonObject != null)
            saveButtonObject.SetActive(canMutate);
        if (deletePlanButtonObject != null)
            deletePlanButtonObject.SetActive(canMutate);
    }

    private void ApplyReadOnlyStateToCards()
    {
        RakahCardUI[] rakahCards =
            GetComponentsInChildren<RakahCardUI>(true);

        foreach (RakahCardUI rakah in rakahCards)
        {
            rakah.SetReadOnly(IsReadOnly || !HasCurrentPlanContext);
        }

        SurahReadingCardUI[] readingCards =
            GetComponentsInChildren<SurahReadingCardUI>(true);

        foreach (SurahReadingCardUI reading in readingCards)
        {
            reading.SetReadOnly(IsReadOnly || !HasCurrentPlanContext);
        }
    }


    private string GetDefaultTaraweehTime()
    {
        if (imamSchedulePageUI == null ||
            imamSchedulePageUI.ishaIqamaTimeText == null)
        {
            return "٠٩:٠٠ م";
        }

        string ishaIqamaText =
            imamSchedulePageUI
                .ishaIqamaTimeText
                .text;

        string normalized =
            ForceEnglishDigits(
                ishaIqamaText
            )
            .Trim()
            .Replace("ص", "AM")
            .Replace("م", "PM");

        DateTime ishaIqama;

        bool parsed =
            DateTime.TryParseExact(
                normalized,
                new[]
                {
                "hh:mm tt",
                "h:mm tt"
                },
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out ishaIqama
            );

        if (!parsed)
            return "٠٩:٠٠ م";

        DateTime taraweehTime =
            ishaIqama.AddMinutes(20);

        string displayTime =
            taraweehTime
                .ToString(
                    "hh:mm tt",
                    CultureInfo.InvariantCulture
                )
                .Replace("AM", "ص")
                .Replace("PM", "م");

        return ToArabicDigits(
            displayTime
        );
    }

    private void LoadContinuousReadingSetting()
    {
        if (continuousReadingToggle == null)
            return;

        bool isEnabled =
            PlayerPrefs.GetInt(
                ContinuousReadingKey,
                0
            ) == 1;

        continuousReadingToggle.SetIsOnWithoutNotify(
            isEnabled

        );
        UpdateContinuousReadingVisual(isEnabled);

        continuousReadingToggle.onValueChanged.RemoveListener(
            OnContinuousReadingChanged
        );

        continuousReadingToggle.onValueChanged.AddListener(
            OnContinuousReadingChanged
        );
    }

    private void OnContinuousReadingChanged(
    bool isEnabled
)
    {
        PlayerPrefs.SetInt(
            ContinuousReadingKey,
            isEnabled ? 1 : 0
        );

        PlayerPrefs.Save();

        UpdateContinuousReadingVisual(isEnabled);

        Debug.Log(
            "[ContinuousReading] Enabled = " +
            isEnabled
        );
    }

    private void UpdateContinuousReadingVisual(bool isEnabled)
    {
        if (continuousReadingHandle != null)
        {
            Vector2 position =
                continuousReadingHandle.anchoredPosition;

            position.x =
                isEnabled
                    ? continuousHandleOnX
                    : continuousHandleOffX;

            continuousReadingHandle.anchoredPosition =
                position;
        }

        if (continuousReadingBackground != null)
        {
            continuousReadingBackground.color =
                isEnabled
                    ? new Color32(117, 52, 63, 255)
                    : new Color32(190, 180, 177, 255);
        }
    }

    public void OpenContinuousReadingHelp()
    {
        if (continuousReadingHelpPopup != null)
            continuousReadingHelpPopup.SetActive(true);
    }

    public void CloseContinuousReadingHelp()
    {
        if (continuousReadingHelpPopup != null)
            continuousReadingHelpPopup.SetActive(false);
    }

    private void ShowContinuousActionPopup(
      string title,
      string description,
      string primaryText,
      string secondaryText,
      System.Action primaryAction,
      System.Action secondaryAction,
      string cancelText = null,
      System.Action cancelAction = null,
      bool showClose = false)
    {
        if (continuousReadingActionPopup == null)
            return;

        SetFormattedArabic(continuousPopupTitleText, title);
        SetContinuousPopupDescription(description);
        if (continuousPopupPrimaryButton != null)
            continuousPopupPrimaryButton.gameObject.SetActive(!string.IsNullOrEmpty(primaryText));
        SetFormattedArabic(continuousPopupPrimaryButtonText, primaryText);
        if (continuousPopupSecondaryButton != null)
            continuousPopupSecondaryButton.gameObject.SetActive(!string.IsNullOrEmpty(secondaryText));
        SetFormattedArabic(continuousPopupSecondaryButtonText, secondaryText);

        if (continuousPopupCloseButton == null)
            continuousPopupCloseButton = continuousReadingActionPopup.transform.Find("PopupCard/Button")
                ?.GetComponent<Button>();

        if (continuousPopupCloseButton != null)
            continuousPopupCloseButton.gameObject.SetActive(showClose);

        continuousPrimaryAction = primaryAction;
        continuousSecondaryAction = secondaryAction;
        continuousCancelAction = cancelAction;

        bool showCancel = !string.IsNullOrWhiteSpace(cancelText);

        if (continuousPopupCancelButton != null)
            continuousPopupCancelButton.gameObject.SetActive(showCancel);

        if (showCancel)
            SetFormattedArabic(continuousPopupCancelButtonText, cancelText);

        continuousReadingActionPopup.transform.SetAsLastSibling();
        continuousReadingActionPopup.SetActive(true);
    }

    internal void ShowNewReadingChainConfirmation(System.Action accept)
    {
        ShowContinuousActionPopup(
            "بدء سلسلة جديدة",
            "بداية القراءة لا تتصل بنهاية القراءة السابقة. يمكنك تعديل البداية أو اعتمادها بداية سلسلة مستقلة.",
            "اعتمادها كسلسلة مستقلة",
            "رجوع",
            accept,
            null);
    }
    private void SetContinuousPopupDescription(string description)
    {
        TMP_Text target = continuousPopupDescriptionText;
        if (target == null)
            return;

        // Shape each displayed line after choosing its boundaries in reading order.
        // TMP must not wrap the resulting visual-order Arabic a second time.
        if (target is RTLTMPro.RTLTextMeshPro)
        {
            SetFormattedArabic(target, description);
            return;
        }

        target.isRightToLeftText = false;
        target.textWrappingMode = TextWrappingModes.NoWrap;
        target.verticalAlignment = VerticalAlignmentOptions.Top;

        // Expand downward from the existing top edge so the title stays clear.
        RectTransform rect = target.rectTransform;
        const float descriptionHeight = 220f;
        if (rect.rect.height < descriptionHeight)
        {
            float extraHeight = descriptionHeight - rect.rect.height;
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, descriptionHeight);
            rect.anchoredPosition -= Vector2.up * (extraHeight * (1f - rect.pivot.y));
        }

        string[] paragraphs = (description ?? "").Replace("\r\n", "\n").Split('\n');
        var lines = new System.Collections.Generic.List<string>();
        float width = target.rectTransform.rect.width - target.margin.x - target.margin.z;
        foreach (string paragraph in paragraphs)
        {
            string line = "";
            foreach (string word in paragraph.Split(' '))
            {
                string candidate = line.Length == 0 ? word : line + " " + word;
                if (width > 0 && line.Length > 0 && target.GetPreferredValues(ArabicSupport.Fix(candidate, false, true), float.PositiveInfinity,
                        float.PositiveInfinity).x > width)
                {
                    lines.Add(ArabicSupport.Fix(line, false, true));
                    line = word;
                }
                else
                {
                    line = candidate;
                }
            }

            lines.Add(ArabicSupport.Fix(line, false, true));
        }

        target.text = string.Join("\n", lines);
    }

    private void CloseContinuousActionPopup()
    {
        if (continuousReadingActionPopup != null)
            continuousReadingActionPopup.SetActive(false);

        continuousPrimaryAction = null;
        continuousSecondaryAction = null;
        continuousCancelAction = null;
    }

    public void OnContinuousPrimaryPressed()
    {
        System.Action action = continuousPrimaryAction;

        CloseContinuousActionPopup();

        action?.Invoke();
    }

    public void OnContinuousSecondaryPressed()
    {
        System.Action action = continuousSecondaryAction;

        CloseContinuousActionPopup();

        action?.Invoke();
    }

    public void OnContinuousCancelPressed()
    {
        System.Action action = continuousCancelAction;

        CloseContinuousActionPopup();

        action?.Invoke();
    }

    public bool IsContinuousReadingEnabled
    {
        get
        {
            return continuousReadingToggle != null &&
                   continuousReadingToggle.isOn;
        }
    }
    public void TryShowContinuousReadingAfterAdd(
        RakahCardUI currentRakah,
        SurahReadingCardUI currentReading,
        int surahNumber,
        string surahName,
        int endAyah)
    {
        if (!IsContinuousReadingEnabled)
            return;

        if (currentRakah == null || currentReading == null ||
            !TryGetNextContinuousPosition(surahNumber, endAyah, out _, out _, out _))
            return;

        RakahCardUI nextRakah =
            GetNextEligibleRakah(currentRakah);

        // ما فيه ركعة تالية مناسبة.
        if (nextRakah == null)
        {

            string currentPrayerName =
    imamSchedulePageUI != null
        ? imamSchedulePageUI.SelectedPrayerName
        : null;

            string nextPrayerName =
                GetNextPrayerName(currentPrayerName);



            if (string.IsNullOrWhiteSpace(nextPrayerName))
                return;

            DateTime currentPrayerDate =
                imamSchedulePageUI.GetSelectedScheduleDate();

            DateTime nextPrayerDate =
                GetNextPrayerDate(
                    currentPrayerName
                );

            // لا نكمل تلقائيًا إلى شهر جديد.
            if (monthlyCalendarUI != null && !monthlyCalendarUI.CanOpenContinuationDate(currentPrayerDate, nextPrayerDate))
            {
                ShowFeedback("الشهر التالي غير متاح في جدول الإمام بعد");

                return;
            }


            ShowContinuousActionPopup(
    "متابعة القراءة",
    "هل تريد متابعة القراءة في الصلاة التالية؟" + FormatContinuousDestination(nextPrayerName, nextPrayerDate),
    "متابعة",
    "إنهاء",
      () =>
      {
          if (imamSchedulePageUI == null ||
                          currentReading == null)
          {
              return;
          }

          bool hasNextPosition =
                          TryGetNextContinuousPosition(
                              currentReading.SurahNumber,
                              currentReading.EndAyah,
                              out int nextSurahNumber,
                              out string nextSurahName,
                              out int nextStartAyah
                          );

          if (!hasNextPosition)
          {
              Debug.Log(
                              "[ContinuousReading] " +
                              "No next Quran position for cross-prayer continuation."
                          );

              return;
          }

          string chainId;
          int currentChainOrder;

          if (!string.IsNullOrWhiteSpace(
                              currentReading.ChainId) &&
                          currentReading.ChainOrder.HasValue)
          {
              chainId =
                              currentReading.ChainId;

              currentChainOrder =
                              currentReading.ChainOrder.Value;
          }
          else
          {
              chainId =
                              System.Guid.NewGuid().ToString("N");

              currentChainOrder = 1;

              pendingCrossPrayerSourceCard = currentReading;
          }

          hasPendingCrossPrayerContinuation = true;
          pendingCrossPrayerTargetDate = nextPrayerDate.Date;

          pendingCrossPrayerTargetPrayer =
                          nextPrayerName;

          pendingCrossPrayerSurahNumber =
                          nextSurahNumber;

          pendingCrossPrayerSurahName =
                          nextSurahName;

          pendingCrossPrayerStartAyah =
                          nextStartAyah;

          pendingCrossPrayerChainId =
                          chainId;

          pendingCrossPrayerChainOrder =
                          currentChainOrder + 1;

          Debug.Log(
                          "[ContinuousReading] Cross-prayer continuation prepared.\n" +
                          "Next prayer = " +
                          nextPrayerName + "\n" +
                          "Surah = " +
                          nextSurahName + "\n" +
                          "Start ayah = " +
                          nextStartAyah + "\n" +
                          "Chain order = " +
                          pendingCrossPrayerChainOrder
                      );

          StartCoroutine(
                   SaveThenSwitchToPrayerCoroutine(
                       nextPrayerName
                   )
               );
      },
() =>
{
Debug.Log(
  "[ContinuousReading] Cross-prayer continuation ended."
);
}
);

            return;
        }

        // الركعة التالية فيها قراءة أصلًا،
        // فلا نقترح إنشاء تسلسل جديد فوق الموجود.
        if (!IsRakahEmptyForContinuousReading(nextRakah))
        {
            Debug.Log(
                "[ContinuousReading] Next rakah already has reading. " +
                "No continuation popup."
            );

            return;
        }
        ShowContinuousActionPopup(
    "متابعة القراءة",
"تمت إضافة القراءة. في أي ركعة تريد إضافة القراءة التالية؟",
"الركعة التالية",
"الركعة الحالية",

            // الانتقال
            () =>
            {
                if (surahPickerUI == null)
                    return;

                bool hasNextPosition =
                            TryGetNextContinuousPosition(
                                surahNumber,
                                endAyah,
                                out int nextSurahNumber,
                                out string nextSurahName,
                                out int nextStartAyah
                            );

                if (!hasNextPosition)
                {
                    Debug.Log(
                                "[ContinuousReading] No next Quran position."
                            );

                    return;
                }
                string chainId;
                int currentChainOrder;

                if (currentReading != null &&
                            !string.IsNullOrWhiteSpace(currentReading.ChainId) &&
                            currentReading.ChainOrder.HasValue)
                {
                    chainId = currentReading.ChainId;
                    currentChainOrder =
                                currentReading.ChainOrder.Value;
                }
                else
                {
                    chainId =
                                System.Guid.NewGuid().ToString("N");

                    currentChainOrder = 1;


                }

                surahPickerUI.OpenContinuousReadingForRakah(
              nextRakah,
              nextSurahNumber,
              nextSurahName,
              nextStartAyah,
              chainId,
              currentChainOrder + 1,
              string.IsNullOrEmpty(currentReading.ChainId) ? currentReading : null
          );
            },

// البقاء في نفس الركعة
() =>
{
    if (surahPickerUI == null ||
        currentRakah == null ||
        currentReading == null)
    {
        return;
    }

    bool hasNextPosition =
        TryGetNextContinuousPosition(
            currentReading.SurahNumber,
            currentReading.EndAyah,
            out int suggestedSurahNumber,
            out string suggestedSurahName,
            out int suggestedStartAyah
        );

    if (!hasNextPosition)
        return;

    surahPickerUI.OpenStayInSameRakah(
        currentRakah,
        suggestedSurahNumber,
        suggestedStartAyah,
        currentReading
    );
},
showClose: true);
    }
    private void OpenPendingCrossPrayerContinuation()
    {
        if (!hasPendingCrossPrayerContinuation)
            return;

        hasPendingCrossPrayerContinuation = false;
        if (IsReadOnly || imamSchedulePageUI == null || surahPickerUI == null ||
            imamSchedulePageUI.SelectedPrayerName != pendingCrossPrayerTargetPrayer ||
            imamSchedulePageUI.GetSelectedScheduleDate() != pendingCrossPrayerTargetDate)
        {
            return;
        }

        RakahCardUI firstRakah = GetFirstEligibleRakahForCurrentPrayer();
        if (firstRakah == null)
            return;

        surahPickerUI.OpenContinuousReadingForRakah(
            firstRakah,
            pendingCrossPrayerSurahNumber,
            pendingCrossPrayerSurahName,
            pendingCrossPrayerStartAyah,
            pendingCrossPrayerChainId,
            pendingCrossPrayerChainOrder,
            savedSource: pendingCrossPrayerSource);
        pendingCrossPrayerSource = null;
    }

    private RakahCardUI
    GetFirstEligibleRakahForCurrentPrayer()
    {
        if (imamSchedulePageUI == null)
            return null;

        string prayerName =
            imamSchedulePageUI.SelectedPrayerName;

        bool isNightPrayer =
            prayerName == "Taraweeh" ||
            prayerName == "Qiyam";

        // -------------------------
        // Fard
        // -------------------------
        if (!isNightPrayer)
        {
            RakahCardUI[] rakahs =
                rakahCardsContainer
                    .GetComponentsInChildren<RakahCardUI>(
                        true
                    );

            foreach (RakahCardUI rakah in rakahs)
            {
                if (rakah == null)
                    continue;

                if (rakah.AllowsAdditionalReading)
                    return rakah;
            }

            return null;
        }

        // -------------------------
        // Taraweeh / Qiyam
        // -------------------------
        TasleemCardUI[] tasleems =
            tasleemCardsContainer
                .GetComponentsInChildren<TasleemCardUI>(
                    true
                );

        foreach (TasleemCardUI tasleem in tasleems)
        {
            if (tasleem == null)
                continue;

            if (tasleem.Section != "main")
                continue;

            RakahCardUI[] rakahs =
                tasleem.GetRakahCards();

            foreach (RakahCardUI rakah in rakahs)
            {
                if (rakah != null)
                    return rakah;
            }
        }

        return null;
    }

    private RakahCardUI GetNextEligibleRakah(
    RakahCardUI currentRakah)
    {
        if (currentRakah == null ||
            imamSchedulePageUI == null)
        {
            return null;
        }

        string prayerName =
            imamSchedulePageUI.SelectedPrayerName;

        bool isNightPrayer =
            prayerName == "Taraweeh" ||
            prayerName == "Qiyam";

        // -------------------------
        // Fard prayers
        // -------------------------
        if (!isNightPrayer)
        {
            RakahCardUI[] rakahs =
                rakahCardsContainer
                    .GetComponentsInChildren<RakahCardUI>(
                        true
                    );

            foreach (RakahCardUI rakah in rakahs)
            {
                if (rakah == null)
                    continue;

                bool isNextRakah =
                    rakah.RakahNumber ==
                    currentRakah.RakahNumber + 1;

                if (isNextRakah &&
                    rakah.AllowsAdditionalReading)
                {
                    return rakah;
                }
            }

            return null;
        }

        // -------------------------
        // Taraweeh / Qiyam
        // -------------------------
        // -------------------------
        // Taraweeh / Qiyam
        // -------------------------

        TasleemCardUI[] tasleems =
            tasleemCardsContainer
                .GetComponentsInChildren<TasleemCardUI>(
                    true
                );

        bool foundCurrentRakah = false;

        foreach (TasleemCardUI tasleem in tasleems)
        {
            if (tasleem == null)
                continue;

            // Continuous reading is only for
            // normal Taraweeh / Qiyam tasleems.
            if (tasleem.Section != "main")
                continue;

            RakahCardUI[] rakahs =
                tasleem.GetRakahCards();

            foreach (RakahCardUI rakah in rakahs)
            {
                if (rakah == null)
                    continue;

                // Once we find the current rakah,
                // the next rakah in UI order is the target.
                if (foundCurrentRakah)
                    return rakah;

                if (rakah == currentRakah)
                    foundCurrentRakah = true;
            }
        }

        return null;
    }




    private bool TryGetNextContinuousPosition(
    int currentSurahNumber,
    int currentEndAyah,
    out int nextSurahNumber,
    out string nextSurahName,
    out int nextStartAyah)
    {
        nextSurahNumber = currentSurahNumber;
        nextSurahName = "";
        nextStartAyah = currentEndAyah + 1;

        DatabaseManager databaseManager =
            FindFirstObjectByType<DatabaseManager>();

        if (databaseManager == null)
        {
            Debug.LogWarning(
                "[ContinuousReading] DatabaseManager not found."
            );

            return false;
        }

        int currentSurahAyahCount =
            databaseManager.GetAyahCount(
                currentSurahNumber
            );

        // ما زلنا داخل نفس السورة.
        if (currentEndAyah < currentSurahAyahCount)
        {
            nextSurahName =
                GetSurahNameFromDatabase(
                    currentSurahNumber
                );

            return true;
        }

        // انتهت السورة الحالية.
        var allSurahs =
            databaseManager.GetAllSurahs();

        for (int i = 0; i < allSurahs.Count; i++)
        {
            if (allSurahs[i].surahNumber !=
                currentSurahNumber)
            {
                continue;
            }

            // لا توجد سورة بعدها.
            if (i + 1 >= allSurahs.Count)
                return false;

            var nextSurah =
                allSurahs[i + 1];

            nextSurahNumber =
                nextSurah.surahNumber;

            nextSurahName =
                nextSurah.surahNameArabic;

            nextStartAyah = 1;

            return true;
        }

        return false;
    }
    private void ResetPrayerPlanView()
    {
        if (surahPickerPanel != null)
            surahPickerPanel.SetActive(false);

        if (ayahRangePickerPanel != null)
            ayahRangePickerPanel.SetActive(false);

        if (continuousReadingActionPopup != null)
            continuousReadingActionPopup.SetActive(false);

        if (continuousReadingHelpPopup != null)
            continuousReadingHelpPopup.SetActive(false);

        if (prayerPlanScrollView != null)
            prayerPlanScrollView.SetActive(true);

        if (prayerPlanScrollRect != null)
        {
            Canvas.ForceUpdateCanvases();
            prayerPlanScrollRect.verticalNormalizedPosition = 1f;
        }
    }

    private bool IsRakahEmptyForContinuousReading(
    RakahCardUI rakah)
    {
        if (rakah == null)
            return false;

        SurahReadingCardUI[] readings =
            rakah.GetReadingCards();

        if (readings == null ||
            readings.Length == 0)
        {
            return true;
        }

        foreach (SurahReadingCardUI reading in readings)
        {
            if (reading != null &&
                reading.SurahNumber > 0)
            {
                return false;
            }
        }

        return true;
    }

    public SurahReadingCardUI GetNextReadingInSameChain(SurahReadingCardUI currentReading)
    {
        if (currentReading == null || IsReadOnly || imamSchedulePageUI == null ||
            string.IsNullOrWhiteSpace(currentReading.ChainId) ||
            !currentReading.ChainOrder.HasValue)
        {
            return null;
        }

        string prayerName = imamSchedulePageUI.SelectedPrayerName;
        bool isNightPrayer = prayerName == "Taraweeh" || prayerName == "Qiyam";
        Transform prayerRoot = isNightPrayer ? tasleemCardsContainer : rakahCardsContainer;
        Transform witrRoot = isNightPrayer && shafWitrContainer != null &&
                             shafWitrContainer.gameObject.activeSelf
            ? shafWitrContainer.transform
            : null;

        SurahReadingCardUI nextReading = null;
        foreach (SurahReadingCardUI reading in GetComponentsInChildren<SurahReadingCardUI>(true))
        {
            if (!reading.gameObject.activeSelf ||
                reading.ChainId != currentReading.ChainId ||
                !reading.ChainOrder.HasValue ||
                reading.ChainOrder.Value <= currentReading.ChainOrder.Value)
            {
                continue;
            }

            bool inCurrentPrayer =
                (prayerRoot != null && reading.transform.IsChildOf(prayerRoot)) ||
                (witrRoot != null && reading.transform.IsChildOf(witrRoot));

            if (inCurrentPrayer &&
                (nextReading == null || reading.ChainOrder.Value < nextReading.ChainOrder.Value))
            {
                nextReading = reading;
            }
        }

        return nextReading;
    }

    private string FormatContinuousDestination(string prayer, DateTime date) =>
        "\nالصلاة " + GetArabicPrayerName(prayer) +
        " • " + GetArabicDayName(date.DayOfWeek) +
        "\nالتاريخ " + date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public SurahReadingCardUI[] GetCurrentPrayerReadingsInSameChain(
    SurahReadingCardUI currentReading)
    {
        if (currentReading == null)
            return new SurahReadingCardUI[0];

        if (string.IsNullOrWhiteSpace(
                currentReading.ChainId))
        {
            return new SurahReadingCardUI[0];
        }

        if (!currentReading.ChainOrder.HasValue)
            return new SurahReadingCardUI[0];

        SurahReadingCardUI[] allReadings = GetVisiblePlanReadings();

        System.Collections.Generic.List<SurahReadingCardUI>
            matchedReadings =
                new System.Collections.Generic.List<SurahReadingCardUI>();


        foreach (SurahReadingCardUI reading in allReadings)
        {
            if (reading == null)
                continue;

            if (reading.ChainId !=
                currentReading.ChainId)
            {
                continue;
            }

            if (!reading.ChainOrder.HasValue)
                continue;

            matchedReadings.Add(reading);
        }

        matchedReadings.Sort(
            (a, b) =>
                a.ChainOrder.Value.CompareTo(
                    b.ChainOrder.Value
                )
        );

        return matchedReadings.ToArray();
    }




    private string GetHijriDateText(
    DateTime date)
    {
        UmAlQuraCalendar hijri =
            new UmAlQuraCalendar();

        int hijriDay =
            hijri.GetDayOfMonth(date);

        int hijriMonth =
            hijri.GetMonth(date);

        string hijriMonthName = "";

        switch (hijriMonth)
        {
            case 1:
                hijriMonthName = "محرم";
                break;

            case 2:
                hijriMonthName = "صفر";
                break;

            case 3:
                hijriMonthName = "ربيع الأول";
                break;

            case 4:
                hijriMonthName = "ربيع الآخر";
                break;

            case 5:
                hijriMonthName = "جمادى الأولى";
                break;

            case 6:
                hijriMonthName = "جمادى الآخرة";
                break;

            case 7:
                hijriMonthName = "رجب";
                break;

            case 8:
                hijriMonthName = "شعبان";
                break;

            case 9:
                hijriMonthName = "رمضان";
                break;

            case 10:
                hijriMonthName = "شوال";
                break;

            case 11:
                hijriMonthName = "ذو القعدة";
                break;

            case 12:
                hijriMonthName = "ذو الحجة";
                break;
        }

        return
      ToArabicDigits(hijriDay.ToString()) +
      " " +
      hijriMonthName +
      " " +
      ToArabicDigits(hijri.GetYear(date).ToString());
    }
}
