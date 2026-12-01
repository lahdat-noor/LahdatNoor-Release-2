using RTLTMPro;
using System;
using System.Collections;
using System.Globalization;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class ImamSchedulePageUI : MonoBehaviour
{
    [Header("Footer Navigation")]
    [SerializeField] private SimpleBottomNavigation bottomNavigation;

    [Serializable]
    public class IqamaRowUI
    {
        public TMP_Text minutesText;
        public Button decreaseButton;
        public Button increaseButton;
    }

    [Header("Prayer Plan Status Colors")]
    [SerializeField]
    private Color notStartedPlanColor =
        new Color32(0xBA, 0xAA, 0xA4, 0xFF);

    [SerializeField]
    private Color partialPlanColor =
        new Color32(0xD9, 0xA4, 0x61, 0xFF);

    [SerializeField]
    private Color completePlanColor =
        new Color32(0x6F, 0xA8, 0x6B, 0xFF);

    [Header("Gregorian Date")]
    public RTLTextMeshPro gregorianDayText;
    public TMP_Text gregorianDateText;

    [Header("Hijri Date")]
    public RTLTextMeshPro hijriMonthText;
    public TMP_Text hijriDateText;

    [Header("Iqama Settings Card")]
    [SerializeField] private GameObject iqamaSettingsCard;

    public Button editIqamaButton;

    [Header("Iqama Settings Popup")]
    public GameObject iqamaSettingsPopupOverlay;
    public GameObject iqamaSettingsPopup;
    public Button saveIqamaButton;
    public Button cancelIqamaButton;

    [Header("Iqama Rows")]
    public IqamaRowUI fajrIqamaRow;
    public IqamaRowUI dhuhrIqamaRow;
    public IqamaRowUI asrIqamaRow;
    public IqamaRowUI maghribIqamaRow;
    public IqamaRowUI ishaIqamaRow;

    [Header("Adhan Time Texts")]
    public TMP_Text fajrTimeText;
    public TMP_Text dhuhrTimeText;
    public TMP_Text asrTimeText;
    public TMP_Text maghribTimeText;
    public TMP_Text ishaTimeText;

    [Header("Iqama Time Texts On Prayer Cards")]
    public TMP_Text fajrIqamaTimeText;
    public TMP_Text dhuhrIqamaTimeText;
    public TMP_Text asrIqamaTimeText;
    public TMP_Text maghribIqamaTimeText;
    public TMP_Text ishaIqamaTimeText;

    [Header("Prayer Plan Navigation")]
    [SerializeField] private GameObject imamSchedulePanel;
    [SerializeField] private GameObject prayerPlanPanel;

    // Back button shown in the shared HeaderPanel
    // only while the Prayer Plan page is open.
    [SerializeField] private GameObject prayerPlanBackButton;

    [Header("Ramadan Prayer Rows")]
    [SerializeField] private GameObject ramadanSectionTitle;
    [SerializeField] private GameObject taraweehDetailsRow;
    [SerializeField] private GameObject qiyamDetailsRow;

    [Header("Ramadan Testing")]
    [SerializeField] private bool useRamadanTestDate = false;

    [Header("Official Ramadan Announcement Test")]
    [SerializeField] private bool simulateRamadanAnnouncement = false;

    [SerializeField] private bool simulatedRamadanConfirmed = false;

    [SerializeField] private string simulatedRamadanStartDate = "2027-02-08";

    [Header("Shawwal Announcement Simulation")]
    [SerializeField] private bool simulateShawwalAnnouncement = false;

    [SerializeField, Range(29, 30)]
    private int simulatedRamadanLength = 29;

    [Range(1, 30)]
    [SerializeField] private int testRamadanDay = 1;

    [Header("Update Toast")]
    [SerializeField] private GameObject updateStatusToast;
    [SerializeField] private Image updateStatusToastImage;
    [SerializeField] private RTLTextMeshPro updateStatusText;

    [Header("Schedule Database")]
    [SerializeField] private ImamScheduleDataManager scheduleDataManager;

    [Header("Prayer Plan Status - Fajr")]
    [SerializeField] private RTLTextMeshPro fajrPlanActionText;
    [SerializeField] private TMP_Text fajrPlanCompletionText;
    [SerializeField] private Image fajrPlanButtonImage;

    [Header("Prayer Plan Status - Dhuhr")]
    [SerializeField] private RTLTextMeshPro dhuhrPlanActionText;
    [SerializeField] private TMP_Text dhuhrPlanCompletionText;
    [SerializeField] private Image dhuhrPlanButtonImage;

    [Header("Prayer Plan Status - Asr")]
    [SerializeField] private RTLTextMeshPro asrPlanActionText;
    [SerializeField] private TMP_Text asrPlanCompletionText;
    [SerializeField] private Image asrPlanButtonImage;

    [Header("Prayer Plan Status - Maghrib")]
    [SerializeField] private RTLTextMeshPro maghribPlanActionText;
    [SerializeField] private TMP_Text maghribPlanCompletionText;
    [SerializeField] private Image maghribPlanButtonImage;

    [Header("Prayer Plan Status - Isha")]
    [SerializeField] private RTLTextMeshPro ishaPlanActionText;
    [SerializeField] private TMP_Text ishaPlanCompletionText;
    [SerializeField] private Image ishaPlanButtonImage;

    [Header("Prayer Plan Status - Taraweeh")]
    [SerializeField] private RTLTextMeshPro taraweehPlanActionText;
    [SerializeField] private TMP_Text taraweehPlanCompletionText;
    [SerializeField] private Image taraweehPlanButtonImage;

    [Header("Prayer Plan Status - Qiyam")]
    [SerializeField] private RTLTextMeshPro qiyamPlanActionText;
    [SerializeField] private TMP_Text qiyamPlanCompletionText;
    [SerializeField] private Image qiyamPlanButtonImage;

    [Header("Ramadan Prayer Times")]
    [SerializeField] private TMP_Text taraweehTimeText;
    [SerializeField] private TMP_Text qiyamTimeText;

    [Header("Ramadan Rakah Counts")]
    [SerializeField] private TMP_Text taraweehRakahCountText;
    [SerializeField] private TMP_Text qiyamRakahCountText;

    [Header("Ramadan Confirmation")]
    [SerializeField] private bool ramadanConfirmedTomorrow = false;


    // Colors used to show refresh success or failure.
    private readonly Color refreshSuccessColor =
        new Color32(0x6F, 0xA8, 0x6B, 0xFF);

    private readonly Color refreshErrorColor =
        new Color32(0xD9, 0x4A, 0x4A, 0xFF);

    // Keeps track of the current toast coroutine
    // so an old toast can be stopped before showing a new one.
    private Coroutine updateToastCoroutine;
    [Header("Auto Broadcast Setup")]
    [SerializeField] private ImamAutoBroadcastToggleUI autoBroadcastToggleUI;


    [Header("Schedule Back Navigation")]
    [SerializeField] private GameObject homePanel;
    [SerializeField] private GameObject monthlySchedulePanel;
    [SerializeField] private GameObject imamScheduleBackButton;

    private string selectedPrayerName;
    private DateTime selectedScheduleDate;
    private bool hasSelectedScheduleDate = false;
    private DateTime selectedDateEditCutoff;
    private bool selectedDateEditCutoffLoaded = false;

    private int scheduleStatusLoadVersion = 0;
    private GlobalUIManager scheduleLoadingOwner;

    private PrayerTimesManager.PrayerTimesForDate
    selectedDatePrayerTimes;

    private bool selectedDatePrayerTimesLoaded = false;


    [UnityEngine.ContextMenu("TEST - Open Last Shaaban Day")]
    private void TestLastShaabanDay()
    {
        DateTime testDate = new DateTime(2027, 2, 7);

        SetSelectedDate(testDate);

        Debug.Log(
            "[Ramadan Test] Selected date = " +
            testDate.ToString("yyyy-MM-dd")
        );
    }

    public void SetRamadanAnnouncementDemo(bool enabled)
    {
        simulateRamadanAnnouncement = enabled;
        simulatedRamadanConfirmed = enabled;
        simulatedRamadanStartDate = "2027-02-08";

        // Disable the old Ramadan test mode.
        useRamadanTestDate = false;

        // Refresh the schedule UI.
        if (isActiveAndEnabled)
        {
            RefreshPageUI();
        }

        Debug.Log(
            "[Ramadan Demo] Announcement simulation = " + enabled
        );
    }

    public void SetRamadanLengthDemo(int days)
    {
        SetRamadanAnnouncementDemo(true);

        simulateShawwalAnnouncement = true;
        simulatedRamadanLength = Mathf.Clamp(days, 29, 30);

        if (isActiveAndEnabled)
        {
            RefreshPageUI();
        }
    }


    public void BackFromImamSchedule()
    {
        if (imamSchedulePanel != null)
            imamSchedulePanel.SetActive(false);

        if (imamScheduleBackButton != null)
            imamScheduleBackButton.SetActive(false);

        if (entrySource == ScheduleEntrySource.Month)
        {
            if (monthlySchedulePanel != null)
                monthlySchedulePanel.SetActive(true);
        }
        else
        {
            if (homePanel != null)
                homePanel.SetActive(true);
        }

        bottomNavigation?.ShowFooter();
    }

    public void SetSelectedDate(DateTime date)
    {
        selectedScheduleDate = date.Date;
        hasSelectedScheduleDate = true;


        selectedDatePrayerTimesLoaded = false;
        selectedDatePrayerTimes = null;

        LoadSelectedDatePrayerTimes();
        selectedDateEditCutoffLoaded = false;
        LoadSelectedDateEditCutoff();

        Debug.Log(
            "[ImamSchedule] Selected date = " +
            selectedScheduleDate.ToString("yyyy-MM-dd")
        );


        if (isActiveAndEnabled)
        {
            RefreshPageUI();
        }
    }

    private DateTime GetScheduleDate()
    {
        if (hasSelectedScheduleDate)
            return selectedScheduleDate;

        return RamadanEvaluationClock.Now;
    }

    public DateTime GetSelectedScheduleDate()
    {
        return GetScheduleDate().Date;
    }
    public bool IsLastTenNightsOfRamadan
    {
        get
        {
            DateTime now = GetScheduleDate();
            UmAlQuraCalendar hijri =
                new UmAlQuraCalendar();

            int hijriMonth = hijri.GetMonth(now);
            int hijriDay = hijri.GetDayOfMonth(now);

            // Use the Ramadan test date when testing is enabled.
            if (useRamadanTestDate)
            {
                hijriMonth = 9;
                hijriDay = testRamadanDay;
            }

            // Day 20 leads into night 21.
            return hijriMonth == 9 &&
                   hijriDay >= 20;
        }
    }
    public string SelectedPrayerName
    {
        get { return selectedPrayerName; }
    }

    [Header("Iqama Settings")]
    public int iqamaStepMinutes = 0;
    public int minimumIqamaMinutes = 1;
    public int maximumIqamaMinutes = 30;

    private string iqamaDraftUser;
    private long iqamaDraftMosque;

    private bool CaptureIqamaDraftContext()
    {
        if (!PrayerSettingsSync.IqamaReady || PrayerSettingsSync.IqamaState == PrayerSettingsSync.State.Saving)
        {
            ShowUpdateToast("إعدادات الإقامة غير متاحة حاليًا", false);
            return false;
        }
        iqamaDraftUser = PrayerSettingsSync.CurrentUser;
        iqamaDraftMosque = PrayerSettingsSync.MosqueId;
        return true;
    }

    private void RefreshIqamaSettings()
    {
        if (iqamaDraftUser != PrayerSettingsSync.CurrentUser || iqamaDraftMosque != PrayerSettingsSync.MosqueId)
            CancelIqamaSettings();
        UpdateIqamaTimesOnPrayerCards();
    }

    private int draftFajr;
    private int draftDhuhr;
    private int draftAsr;
    private int draftMaghrib;
    private int draftIsha;
    private bool openedFromAutoBroadcastSetup = false;
    private float updateStatusFontSize;
    private bool updateStatusAutoSizing;

    private void Awake()
    {
        if (updateStatusText != null)
        {
            updateStatusFontSize = updateStatusText.fontSize;
            updateStatusAutoSizing = updateStatusText.enableAutoSizing;
        }
        ConfigureEnglishNumberTexts();
        ConfigureButtons();
        CloseIqamaSettingsPopup();
    }

    private void Start()
    {
        RefreshPageUI();
    }

    private void OnEnable()
    {
        PrayerSettingsSync.Changed += RefreshIqamaSettings;
        bottomNavigation?.HideFooter();

        if (imamScheduleBackButton != null)
        {
            imamScheduleBackButton.SetActive(true);
        }
        RefreshPageUI();

        StartCoroutine(
            LoadRamadanConfirmation()
        );

        StartCoroutine(
            RefreshWhenPrayerTimesAreReady()
        );
    }

    private void ConfigureButtons()
    {
        ConfigureButton(
            editIqamaButton,
            OpenIqamaSettingsPopup
        );

        ConfigureButton(
            saveIqamaButton,
            SaveIqamaSettings
        );

        ConfigureButton(
            cancelIqamaButton,
            CancelIqamaSettings
        );

        ConfigureIqamaRow(
            fajrIqamaRow,
            () => ChangeFajr(-iqamaStepMinutes),
            () => ChangeFajr(iqamaStepMinutes)
        );

        ConfigureIqamaRow(
            dhuhrIqamaRow,
            () => ChangeDhuhr(-iqamaStepMinutes),
            () => ChangeDhuhr(iqamaStepMinutes)
        );

        ConfigureIqamaRow(
            asrIqamaRow,
            () => ChangeAsr(-iqamaStepMinutes),
            () => ChangeAsr(iqamaStepMinutes)
        );

        ConfigureIqamaRow(
            maghribIqamaRow,
            () => ChangeMaghrib(-iqamaStepMinutes),
            () => ChangeMaghrib(iqamaStepMinutes)
        );

        ConfigureIqamaRow(
            ishaIqamaRow,
            () => ChangeIsha(-iqamaStepMinutes),
            () => ChangeIsha(iqamaStepMinutes)
        );
    }

    private void ConfigureIqamaRow(
        IqamaRowUI row,
        UnityAction decreaseAction,
        UnityAction increaseAction)
    {
        if (row == null)
            return;

        ConfigureButton(
            row.decreaseButton,
            decreaseAction
        );

        ConfigureButton(
            row.increaseButton,
            increaseAction
        );
    }

    private void ConfigureButton(
        Button button,
        UnityAction action)
    {
        if (button == null)
            return;

        EnsureSelectableCanReceiveClicks(button);

        button.onClick =
            new Button.ButtonClickedEvent();

        button.onClick.AddListener(action);
    }

    private void EnsureSelectableCanReceiveClicks(
        Selectable selectable)
    {
        if (selectable == null)
            return;

        selectable.interactable = true;

        Graphic clickGraphic =
            selectable.targetGraphic;

        if (clickGraphic == null)
        {
            Image clickImage =
                selectable.GetComponent<Image>();

            if (clickImage == null)
            {
                clickImage =
                    selectable.gameObject
                        .AddComponent<Image>();

                clickImage.color =
                    new Color(
                        1f,
                        1f,
                        1f,
                        0.001f
                    );
            }

            clickGraphic = clickImage;
            selectable.targetGraphic =
                clickGraphic;
        }

        clickGraphic.raycastTarget = true;

        foreach (
            CanvasGroup group
            in selectable.GetComponentsInParent
                <CanvasGroup>(true))
        {
            group.interactable = true;
            group.blocksRaycasts = true;
        }
    }

    public void RefreshPageUI()
    {
        UpdateDates();
        UpdateAdhanTimes();
        UpdateIqamaTimesOnPrayerCards();

        UpdateDefaultRamadanPrayerDetails();

        UpdateIqamaEditButtonState();
        UpdateRamadanPrayerRows();
        UpdateSelectedDayMode();
        UpdateAllPrayerPlanStatuses();
    }
    public void OnRefreshButtonClicked()
    {
        if (PrayerTimesManager.Instance == null)
        {
            ShowUpdateToast(
                "تعذر التحديث، لم يتم العثور على أوقات الصلاة",
                false
            );

            return;
        }

        // إذا الصفحة مفتوحة على يوم مختار من التقويم
        if (hasSelectedScheduleDate)
        {
            DateTime requestedDate =
                selectedScheduleDate;

            selectedDatePrayerTimesLoaded = false;
            selectedDatePrayerTimes = null;

            PrayerTimesManager.Instance
                .GetPrayerTimesForDate(
                    requestedDate,
                    (success, times) =>
                    {
                        // تجاهل النتيجة إذا المستخدم انتقل ليوم آخر
                        if (selectedScheduleDate.Date !=
                            requestedDate.Date)
                        {
                            return;
                        }

                        if (success && times != null)
                        {
                            selectedDatePrayerTimes =
                                times;

                            selectedDatePrayerTimesLoaded =
                                true;

                            RefreshPageUI();
                        }

                        ShowUpdateToast(
                            success
                                ? "تم تحديث أوقات الصلاة لمنطقة الرياض بنجاح"
                                : "تعذر التحديث، تحقق من اتصال الإنترنت",
                            success
                        );
                    }
                );

            return;
        }

        // إذا ما فيه يوم مختار، نحدّث أوقات اليوم الحالي
        PrayerTimesManager.Instance
            .RefreshPrayerTimes(
                success =>
                {
                    RefreshPageUI();

                    ShowUpdateToast(
                        success
                            ? "تم تحديث أوقات الصلاة بنجاح"
                            : "تعذر التحديث، تحقق من اتصال الإنترنت",
                        success
                    );
                }
            );
    }
    public void ShowPrayerPlanSavedToast(bool wasDeletion = false)
    {
        ShowUpdateToast(wasDeletion ? "تم الحذف وحفظ الخطة" : "تم حفظ الخطة بنجاح",
            !wasDeletion, usePrayerPlanCard: true);
    }

    private void ShowUpdateToast(string message, bool isSuccess, bool usePrayerPlanCard = false)
    {
        if (updateStatusToast == null || updateStatusText == null)
            return;

        if (updateToastCoroutine != null)
        {
            StopCoroutine(updateToastCoroutine);
            updateToastCoroutine = null;
        }

        updateStatusText.text = message;
        updateStatusText.enableAutoSizing = !usePrayerPlanCard && updateStatusAutoSizing;
        updateStatusText.fontSize = usePrayerPlanCard ? 35 : updateStatusFontSize;

        if (updateStatusToastImage != null)
            updateStatusToastImage.color = usePrayerPlanCard ? new Color32(255, 249, 245, 255) : isSuccess
                ? new Color32(232, 243, 234, 255)
                : new Color32(255, 232, 232, 255);

        updateStatusText.color = isSuccess
            ? new Color32(36, 107, 69, 255)
            : new Color32(153, 45, 45, 255);

        updateStatusToast.SetActive(true);
        updateStatusToast.transform.SetAsLastSibling();

        updateToastCoroutine =
            StartCoroutine(HideUpdateToastAfterDelay());
    }

    private IEnumerator HideUpdateToastAfterDelay()
    {
        // Keep the status message visible briefly.
        yield return new WaitForSeconds(2.5f);

        HideUpdateToast();
    }

    private void HideUpdateToast()
    {
        // Hide the refresh status message.
        if (updateStatusToast != null)
        {
            updateStatusToast.SetActive(false);
        }

        updateToastCoroutine = null;
    }



    private void UpdateRamadanPrayerRows()
    {
        DateTime selectedDate = GetScheduleDate().Date;

        UmAlQuraCalendar hijri = new UmAlQuraCalendar();

        int hijriMonth = hijri.GetMonth(selectedDate);
        int hijriDay = hijri.GetDayOfMonth(selectedDate);

        bool isRamadan = hijriMonth == 9;
        bool isConfirmedFirstRamadanNight = false;
        bool isLastRamadanDay = false;
        bool night30Available = false;

        if (scheduleDataManager != null)
        {
            DateTime? officialStart =
                scheduleDataManager.RamadanStartConfirmed
                    ? scheduleDataManager.ConfirmedRamadanStartDate
                    : null;

            DateTime? officialShawwal =
                scheduleDataManager.ShawwalStartConfirmed
                    ? scheduleDataManager.ConfirmedShawwalStartDate
                    : null;

            // Local UI simulation only.
            // Does not update Supabase or saved prayer plans.
            if (simulateRamadanAnnouncement)
            {
                DateTime simulatedStart;

                if (
                    simulatedRamadanConfirmed &&
                    DateTime.TryParseExact(
                        simulatedRamadanStartDate,
                        "yyyy-MM-dd",
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None,
                        out simulatedStart
                    )
                )
                {
                    officialStart = simulatedStart.Date;
                }
                else
                {
                    officialStart = null;
                }

                officialShawwal = null;

                if (simulatedRamadanConfirmed &&
                    simulateShawwalAnnouncement &&
                    officialStart.HasValue)
                {
                    officialShawwal =
                        officialStart.Value.Date.AddDays(simulatedRamadanLength);
                }

            }



            // Official Ramadan start takes priority.
            if (officialStart.HasValue)
            {
                DateTime start = officialStart.Value.Date;
                night30Available = officialShawwal.HasValue &&
                    (officialShawwal.Value.Date - start).Days == 30;

                isConfirmedFirstRamadanNight =
                    selectedDate == start.AddDays(-1);

                isRamadan = selectedDate >= start &&
                    (!officialShawwal.HasValue ||
                     selectedDate < officialShawwal.Value.Date);

                if (isRamadan)
                    hijriDay = (selectedDate - start).Days + 1;
            }
            else if (officialShawwal.HasValue)
            {
                // Do not show Ramadan prayers on Shawwal dates.
                if (selectedDate >= officialShawwal.Value.Date)
                    isRamadan = false;
            }

            if (officialShawwal.HasValue)
            {
                isLastRamadanDay =
                    selectedDate ==
                    officialShawwal.Value.Date.AddDays(-1);
            }
        }

        // Preserve the existing Ramadan testing mode.
        if (useRamadanTestDate)
        {
            isRamadan = true;
            hijriDay = testRamadanDay;
            night30Available = simulatedRamadanLength == 30;
            isConfirmedFirstRamadanNight = false;
            isLastRamadanDay = false;
        }

        bool nightStartsAfterDay = isRamadan && !isLastRamadanDay &&
            (hijriDay < 29 || (hijriDay == 29 && night30Available));

        // Ramadan night 21 begins after Maghrib on day 20.
        bool showQiyam =
            nightStartsAfterDay && hijriDay >= 20;

        bool showTaraweeh =
            nightStartsAfterDay ||
            isConfirmedFirstRamadanNight;

        bool showRamadanSection =
            showTaraweeh || showQiyam;

        if (ramadanSectionTitle != null)
            ramadanSectionTitle.SetActive(showRamadanSection);

        if (taraweehDetailsRow != null)
            taraweehDetailsRow.SetActive(showTaraweeh);

        if (qiyamDetailsRow != null)
            qiyamDetailsRow.SetActive(showQiyam);
    }
    /// <summary>
    /// Enables Iqama editing only when
    /// automatic broadcast setup is active.
    /// </summary>
    private void UpdateIqamaEditButtonState()
    {
        if (editIqamaButton == null)
            return;

        bool autoBroadcastEnabled =
            ImamAutoBroadcastToggleUI
                .GetSavedAutoBroadcastSetting();

        editIqamaButton.interactable =
            autoBroadcastEnabled;
    }
    private IEnumerator RefreshWhenPrayerTimesAreReady()
    {
        float waitTime = 0f;

        while (
            (PrayerTimesManager.Instance == null ||
             !PrayerTimesManager.Instance.timesLoaded)
            &&
            waitTime < 5f)
        {
            waitTime += Time.deltaTime;
            yield return null;
        }

        UpdateAdhanTimes();
        UpdateIqamaTimesOnPrayerCards();
    }

    public void OpenIqamaSettingsPopup()
    {
        if (!CaptureIqamaDraftContext()) return;
        openedFromAutoBroadcastSetup = false;

        ConfigureButtons();

        LoadSavedIqamaValues();
        UpdateIqamaPopupUI();

        if (iqamaSettingsPopupOverlay != null)
        {
            iqamaSettingsPopupOverlay.transform.SetAsLastSibling();
            iqamaSettingsPopupOverlay.SetActive(true);
        }

        if (iqamaSettingsPopup != null)
        {
            iqamaSettingsPopup.SetActive(true);
        }
    }
    public void OpenIqamaSettingsPopupFromAutoBroadcastSetup()
    {
        if (!CaptureIqamaDraftContext()) return;
        openedFromAutoBroadcastSetup = true;

        ConfigureButtons();

        LoadSavedIqamaValues();
        UpdateIqamaPopupUI();

        if (iqamaSettingsPopupOverlay != null)
        {
            iqamaSettingsPopupOverlay.transform.SetAsLastSibling();
            iqamaSettingsPopupOverlay.SetActive(true);
        }

        if (iqamaSettingsPopup != null)
        {
            iqamaSettingsPopup.SetActive(true);
        }
    }

    public void CloseIqamaSettingsPopup()
    {
        if (iqamaSettingsPopup != null)
        {
            iqamaSettingsPopup.SetActive(false);
        }

        if (iqamaSettingsPopupOverlay != null)
        {
            iqamaSettingsPopupOverlay.SetActive(false);
        }
    }

    public void CancelIqamaSettings()
    {
        openedFromAutoBroadcastSetup = false;
        CloseIqamaSettingsPopup();
    }

    public void SaveIqamaSettings()
    {
        if (iqamaDraftUser != PrayerSettingsSync.CurrentUser || iqamaDraftMosque != PrayerSettingsSync.MosqueId)
            return;

        var values = new PrayerSettingsSync.Values
        {
            fajr_minutes = draftFajr, dhuhr_minutes = draftDhuhr, asr_minutes = draftAsr,
            maghrib_minutes = draftMaghrib, isha_minutes = draftIsha
        };
        bool completeAutoSetup = openedFromAutoBroadcastSetup;
        PrayerSettingsSync.SaveIqama(values, success =>
        {
            if (this == null || iqamaDraftUser != PrayerSettingsSync.CurrentUser ||
                iqamaDraftMosque != PrayerSettingsSync.MosqueId)
                return;
            if (isActiveAndEnabled)
                ShowUpdateToast(success ? "تم حفظ إعدادات الإقامة" : "تعذر حفظ إعدادات الإقامة", success);
            if (!success) return;
            openedFromAutoBroadcastSetup = false;
            CloseIqamaSettingsPopup();
            UpdateIqamaTimesOnPrayerCards();
            if (completeAutoSetup && autoBroadcastToggleUI != null)
                autoBroadcastToggleUI.CompleteCustomIqamaSetup();
            UpdateIqamaEditButtonState();
        });
    }

    private void LoadSavedIqamaValues()
    {
        var values = PrayerSettingsSync.Iqama;
        draftFajr = values.fajr_minutes;
        draftDhuhr = values.dhuhr_minutes;
        draftAsr = values.asr_minutes;
        draftMaghrib = values.maghrib_minutes;
        draftIsha = values.isha_minutes;
    }

    private void ChangeFajr(int amount)
    {
        draftFajr =
            ClampIqamaMinutes(
                draftFajr + amount
            );

        UpdateIqamaPopupUI();
    }

    private void ChangeDhuhr(int amount)
    {
        draftDhuhr =
            ClampIqamaMinutes(
                draftDhuhr + amount
            );

        UpdateIqamaPopupUI();
    }

    private void ChangeAsr(int amount)
    {
        draftAsr =
            ClampIqamaMinutes(
                draftAsr + amount
            );

        UpdateIqamaPopupUI();
    }

    private void ChangeMaghrib(int amount)
    {
        draftMaghrib =
            ClampIqamaMinutes(
                draftMaghrib + amount
            );

        UpdateIqamaPopupUI();
    }

    private void ChangeIsha(int amount)
    {
        draftIsha =
            ClampIqamaMinutes(
                draftIsha + amount
            );

        UpdateIqamaPopupUI();
    }

    private int ClampIqamaMinutes(int minutes)
    {
        return Mathf.Clamp(
            minutes,
            minimumIqamaMinutes,
            maximumIqamaMinutes
        );
    }

    private void UpdateIqamaPopupUI()
    {
        UpdateIqamaRow(
            fajrIqamaRow,
            draftFajr
        );

        UpdateIqamaRow(
            dhuhrIqamaRow,
            draftDhuhr
        );

        UpdateIqamaRow(
            asrIqamaRow,
            draftAsr
        );

        UpdateIqamaRow(
            maghribIqamaRow,
            draftMaghrib
        );

        UpdateIqamaRow(
            ishaIqamaRow,
            draftIsha
        );
    }

    private void UpdateIqamaRow(
        IqamaRowUI row,
        int minutes)
    {
        if (row == null)
            return;

        SetTextWithEnglishDigits(
            row.minutesText,
            minutes.ToString(
                CultureInfo.InvariantCulture
            )
        );

        if (row.decreaseButton != null)
        {
            row.decreaseButton.interactable =
                minutes > minimumIqamaMinutes;
        }

        if (row.increaseButton != null)
        {
            row.increaseButton.interactable =
                minutes < maximumIqamaMinutes;
        }
    }


    public bool TryGetFardPrayerTimesForDatabase(
        string prayerName,
        out string prayerTime,
        out string iqamaTime)
    {
        prayerTime = "";
        iqamaTime = "";

        PrayerTimesManager manager = PrayerTimesManager.Instance;

        if (manager == null)
            return false;

        DateTime adhan;

        if (hasSelectedScheduleDate)
        {
            if (!selectedDatePrayerTimesLoaded ||
                selectedDatePrayerTimes == null)
                return false;

            switch (prayerName)
            {
                case "Fajr": adhan = selectedDatePrayerTimes.fajr; break;
                case "Dhuhr": adhan = selectedDatePrayerTimes.dhuhr; break;
                case "Asr": adhan = selectedDatePrayerTimes.asr; break;
                case "Maghrib": adhan = selectedDatePrayerTimes.maghrib; break;
                case "Isha": adhan = selectedDatePrayerTimes.isha; break;
                default: return false;
            }
        }
        else
        {
            if (!manager.timesLoaded)
                return false;

            switch (prayerName)
            {
                case "Fajr": adhan = manager.fajrTime; break;
                case "Dhuhr": adhan = manager.dhuhrTime; break;
                case "Asr": adhan = manager.asrTime; break;
                case "Maghrib": adhan = manager.maghribTime; break;
                case "Isha": adhan = manager.ishaTime; break;
                default: return false;
            }
        }

        if (!PrayerSettingsSync.IqamaReady) return false;
        var values = PrayerSettingsSync.Iqama;
        int delay = prayerName switch
        {
            "Fajr" => values.fajr_minutes,
            "Dhuhr" => values.dhuhr_minutes,
            "Asr" => values.asr_minutes,
            "Maghrib" => values.maghrib_minutes,
            "Isha" => values.isha_minutes,
            _ => -1
        };
        if (delay < 0) return false;

        prayerTime = adhan.ToString(
            "HH:mm:ss", CultureInfo.InvariantCulture);

        iqamaTime = adhan.AddMinutes(delay).ToString(
            "HH:mm:ss", CultureInfo.InvariantCulture);

        return true;
    }

    private void UpdateAdhanTimes()
    {
        if (PrayerTimesManager.Instance == null)
            return;

        DateTime fajr;
        DateTime dhuhr;
        DateTime asr;
        DateTime maghrib;
        DateTime isha;

        // If a calendar day was selected,
        // use prayer times loaded specifically for that date.
        if (hasSelectedScheduleDate)
        {
            if (!selectedDatePrayerTimesLoaded ||
                selectedDatePrayerTimes == null)
            {
                return;
            }

            fajr = selectedDatePrayerTimes.fajr;
            dhuhr = selectedDatePrayerTimes.dhuhr;
            asr = selectedDatePrayerTimes.asr;
            maghrib = selectedDatePrayerTimes.maghrib;
            isha = selectedDatePrayerTimes.isha;
        }
        else
        {
            PrayerTimesManager manager =
                PrayerTimesManager.Instance;

            if (!manager.timesLoaded)
                return;

            fajr = manager.fajrTime;
            dhuhr = manager.dhuhrTime;
            asr = manager.asrTime;
            maghrib = manager.maghribTime;
            isha = manager.ishaTime;
        }

        SetTextWithEnglishDigits(
            fajrTimeText,
            FormatPrayerTime(fajr)
        );

        SetTextWithEnglishDigits(
            dhuhrTimeText,
            FormatPrayerTime(dhuhr)
        );

        SetTextWithEnglishDigits(
            asrTimeText,
            FormatPrayerTime(asr)
        );

        SetTextWithEnglishDigits(
            maghribTimeText,
            FormatPrayerTime(maghrib)
        );

        SetTextWithEnglishDigits(
            ishaTimeText,
            FormatPrayerTime(isha)
        );
    }

    private void UpdateIqamaTimesOnPrayerCards()
    {
        var values = PrayerSettingsSync.Iqama;
        if (values == null)
        {
            foreach (var label in new[] { fajrIqamaTimeText, dhuhrIqamaTimeText, asrIqamaTimeText, maghribIqamaTimeText, ishaIqamaTimeText })
                if (label != null) label.text = "—";
            return;
        }
        if (PrayerTimesManager.Instance == null)
            return;

        DateTime fajr;
        DateTime dhuhr;
        DateTime asr;
        DateTime maghrib;
        DateTime isha;

        // إذا اخترنا يوم من التقويم،
        // نحسب الإقامة من أذان نفس اليوم.
        if (hasSelectedScheduleDate)
        {
            if (!selectedDatePrayerTimesLoaded ||
                selectedDatePrayerTimes == null)
            {
                return;
            }

            fajr = selectedDatePrayerTimes.fajr;
            dhuhr = selectedDatePrayerTimes.dhuhr;
            asr = selectedDatePrayerTimes.asr;
            maghrib = selectedDatePrayerTimes.maghrib;
            isha = selectedDatePrayerTimes.isha;
        }
        else
        {
            PrayerTimesManager manager =
                PrayerTimesManager.Instance;

            if (!manager.timesLoaded)
                return;

            fajr = manager.fajrTime;
            dhuhr = manager.dhuhrTime;
            asr = manager.asrTime;
            maghrib = manager.maghribTime;
            isha = manager.ishaTime;
        }

        int fajrDelay = values.fajr_minutes;
        int dhuhrDelay = values.dhuhr_minutes;
        int asrDelay = values.asr_minutes;
        int maghribDelay = values.maghrib_minutes;
        int ishaDelay = values.isha_minutes;

        SetTextWithEnglishDigits(
            fajrIqamaTimeText,
            FormatPrayerTime(
                fajr.AddMinutes(fajrDelay)
            )
        );

        SetTextWithEnglishDigits(
            dhuhrIqamaTimeText,
            FormatPrayerTime(
                dhuhr.AddMinutes(dhuhrDelay)
            )
        );

        SetTextWithEnglishDigits(
            asrIqamaTimeText,
            FormatPrayerTime(
                asr.AddMinutes(asrDelay)
            )
        );

        SetTextWithEnglishDigits(
            maghribIqamaTimeText,
            FormatPrayerTime(
                maghrib.AddMinutes(maghribDelay)
            )
        );

        SetTextWithEnglishDigits(
            ishaIqamaTimeText,
            FormatPrayerTime(
                isha.AddMinutes(ishaDelay)
            )
        );
    }

    private void UpdateDates()
    {
        DateTime now = GetScheduleDate();

        if (gregorianDayText != null)
        {
            gregorianDayText.text =
                GetArabicDayName(
                    now.DayOfWeek
                );
        }

        SetTextWithEnglishDigits(
            gregorianDateText,
            now.ToString(
                "dd-MM-yyyy",
                CultureInfo.InvariantCulture
            )
        );

        UmAlQuraCalendar hijri =
       new UmAlQuraCalendar();

        int hijriDay =
            hijri.GetDayOfMonth(now);

        int hijriMonth =
            hijri.GetMonth(now);

        int hijriYear =
            hijri.GetYear(now);

        if (hijriMonthText != null)
        {
            hijriMonthText.text =
                GetHijriMonthName(
                    hijriMonth
                );
        }

        if (simulateRamadanAnnouncement &&
            simulatedRamadanConfirmed)
        {
            DateTime demoStart;

            if (DateTime.TryParseExact(
                simulatedRamadanStartDate,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out demoStart))
            {
                int dayOffset = (now.Date - demoStart.Date).Days;
                int demoLength = simulateShawwalAnnouncement
                    ? simulatedRamadanLength
                    : 30;

                if (dayOffset >= 0 && dayOffset < demoLength)
                {
                    hijriYear = 1448;
                    hijriMonth = 9;
                    hijriDay = dayOffset + 1;
                }
                else if (dayOffset >= demoLength &&
                         dayOffset < demoLength + 30)
                {
                    hijriYear = 1448;
                    hijriMonth = 10;
                    hijriDay = dayOffset - demoLength + 1;
                }
            }
        }

        string hijriDate =
            hijriDay.ToString(
                "00",
                CultureInfo.InvariantCulture
            )
            + "-"
            + hijriMonth.ToString(
                "00",
                CultureInfo.InvariantCulture
            )
            + "-"
            + hijriYear.ToString(
                CultureInfo.InvariantCulture
            );

        SetTextWithEnglishDigits(
            hijriDateText,
            hijriDate
        );
    }

    private string FormatPrayerTime(DateTime time)
    {
        return time
            .ToString(
                "hh:mm tt",
                CultureInfo.InvariantCulture
            )
            .Replace("AM", "ص")
            .Replace("PM", "م");
    }

    private void ConfigureEnglishNumberTexts()
    {
        TMP_Text[] texts =
        {
        gregorianDateText,
        hijriDateText,

        fajrTimeText,
        dhuhrTimeText,
        asrTimeText,
        maghribTimeText,
        ishaTimeText,

        fajrIqamaTimeText,
        dhuhrIqamaTimeText,
        asrIqamaTimeText,
        maghribIqamaTimeText,
        ishaIqamaTimeText,

        fajrIqamaRow != null ? fajrIqamaRow.minutesText : null,
        dhuhrIqamaRow != null ? dhuhrIqamaRow.minutesText : null,
        asrIqamaRow != null ? asrIqamaRow.minutesText : null,
        maghribIqamaRow != null ? maghribIqamaRow.minutesText : null,
        ishaIqamaRow != null ? ishaIqamaRow.minutesText : null
    };

        foreach (TMP_Text text in texts)
        {
            if (text is RTLTextMeshPro rtlText)
                EnablePreserveNumbers(rtlText);
        }
    }
    private void SetTextWithEnglishDigits(TMP_Text target, string value)
    {
        if (target == null)
            return;

        if (target is RTLTextMeshPro rtlText)
        {
            EnablePreserveNumbers(rtlText);
            rtlText.text = ForceEnglishDigits(value);
            return;
        }
        target.isRightToLeftText = false;

        string displayValue = ConvertToArabicDigits(ForceEnglishDigits(value));

        target.text = System.Text.RegularExpressions.Regex.Replace(
            displayValue ?? "",
            @"^\s*([٠-٩]{1,2}:[٠-٩]{2})\s*([صم])\s*$",
            "$2 $1"
        );
    }
    private void EnablePreserveNumbers(
        RTLTextMeshPro target)
    {
        if (target == null)
            return;

        Type currentType =
            target.GetType();

        while (currentType != null)
        {
            PropertyInfo property =
                currentType.GetProperty(
                    "PreserveNumbers",
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic |
                    BindingFlags.DeclaredOnly
                );

            if (property != null &&
                property.CanWrite &&
                property.PropertyType ==
                typeof(bool))
            {
                try
                {
                    property.SetValue(
                        target,
                        true
                    );

                    return;
                }
                catch
                {
                }
            }

            FieldInfo field =
                currentType.GetField(
                    "preserveNumbers",
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic |
                    BindingFlags.DeclaredOnly
                );

            if (field != null &&
                field.FieldType ==
                typeof(bool))
            {
                field.SetValue(
                    target,
                    true
                );

                return;
            }

            currentType =
                currentType.BaseType;
        }
    }

    private string ForceEnglishDigits(
        string input)
    {
        if (string.IsNullOrEmpty(input))
            return input;

        char[] chars =
            input.ToCharArray();

        for (int i = 0;
             i < chars.Length;
             i++)
        {
            switch (chars[i])
            {
                case '٠':
                case '۰':
                    chars[i] = '0';
                    break;

                case '١':
                case '۱':
                    chars[i] = '1';
                    break;

                case '٢':
                case '۲':
                    chars[i] = '2';
                    break;

                case '٣':
                case '۳':
                    chars[i] = '3';
                    break;

                case '٤':
                case '۴':
                    chars[i] = '4';
                    break;

                case '٥':
                case '۵':
                    chars[i] = '5';
                    break;

                case '٦':
                case '۶':
                    chars[i] = '6';
                    break;

                case '٧':
                case '۷':
                    chars[i] = '7';
                    break;

                case '٨':
                case '۸':
                    chars[i] = '8';
                    break;

                case '٩':
                case '۹':
                    chars[i] = '9';
                    break;
            }
        }

        return new string(chars);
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
                return string.Empty;
        }
    }

    private string GetHijriMonthName(
        int month)
    {
        string[] months =
        {
            "محرم",
            "صفر",
            "ربيع الأول",
            "ربيع الآخر",
            "جمادى الأولى",
            "جمادى الآخرة",
            "رجب",
            "شعبان",
            "رمضان",
            "شوال",
            "ذو القعدة",
            "ذو الحجة"
        };

        if (month < 1 ||
            month > months.Length)
        {
            return string.Empty;
        }

        return months[month - 1];
    }


    public void OpenPrayerPlan(string prayerName)
    {
        // Store the selected prayer so the reusable
        // PrayerPlanPanel knows which prayer it is editing.
        selectedPrayerName = prayerName;

        PrayerPlanUI prayerPlanUI =
    prayerPlanPanel != null
        ? prayerPlanPanel.GetComponent<PrayerPlanUI>()
        : null;

        if (prayerPlanUI != null)
        {
            prayerPlanUI.SetReadOnly(
                IsSelectedDayPast
            );
        }

        if (imamScheduleBackButton != null)
        {
            imamScheduleBackButton.SetActive(false);
        }

        // Open the Prayer Plan page.
        if (prayerPlanPanel != null)
        {
            prayerPlanPanel.SetActive(true);
        }

        // Hide the Imam Schedule page.
        if (imamSchedulePanel != null)
        {
            imamSchedulePanel.SetActive(false);
        }

        // Show the shared Header back button
        // while the Prayer Plan page is open.
        if (prayerPlanBackButton != null)
        {
            prayerPlanBackButton.SetActive(true);
        }

        Debug.Log(
            "Prayer plan opened for: " +
            selectedPrayerName
        );
    }

    public void SwitchToPrayerPlan(string prayerName)
    {
        SwitchToPrayerPlan(prayerName, GetSelectedScheduleDate());
    }

    public void SwitchToPrayerPlan(string prayerName, DateTime targetDate)
    {
        if (string.IsNullOrWhiteSpace(prayerName))
        {
            Debug.LogWarning(
                "[ContinuousReading] " +
                "Cannot switch prayer: name is empty."
            );

            return;
        }

        Debug.Log(
            "[ContinuousReading] Switching prayer plan.\n" +
            "From = " + selectedPrayerName + "\n" +
            "To = " + prayerName
        );

        if (targetDate.Date != GetSelectedScheduleDate())
        {
            if (scheduleDataManager == null)
                return;

            scheduleDataManager.SetSelectedDate(
                targetDate,
                RamadanEvaluationClock.GetYear(targetDate),
                RamadanEvaluationClock.GetMonth(targetDate),
                RamadanEvaluationClock.GetDayOfMonth(targetDate));
            SetSelectedDate(targetDate);
        }

        selectedPrayerName = prayerName;

        PrayerPlanUI prayerPlanUI =
            prayerPlanPanel != null
                ? prayerPlanPanel.GetComponent<PrayerPlanUI>()
                : null;

        if (prayerPlanUI != null)
        {
            prayerPlanUI.SetReadOnly(
                IsSelectedDayPast
            );
        }

        if (imamScheduleBackButton != null)
        {
            imamScheduleBackButton.SetActive(false);
        }
        if (prayerPlanPanel != null)
        {
            prayerPlanPanel.SetActive(false);
            prayerPlanPanel.SetActive(true);
        }

        if (imamSchedulePanel != null)
        {
            imamSchedulePanel.SetActive(false);
        }

        if (prayerPlanBackButton != null)
        {
            prayerPlanBackButton.SetActive(true);
        }

        Debug.Log(
            "[ContinuousReading] Prayer switch completed.\n" +
            "SelectedPrayerName = " +
            selectedPrayerName
        );
    }
    public void ClosePrayerPlan()
    {
        // Close the reusable Prayer Plan page.
        if (prayerPlanPanel != null)
        {
            prayerPlanPanel.SetActive(false);
        }

        // Return to the Imam Schedule page.
        if (imamSchedulePanel != null)
        {
            imamSchedulePanel.SetActive(true);
        }

        // Hide the shared Header back button
        // after returning to the Schedule page.
        if (prayerPlanBackButton != null)
        {
            prayerPlanBackButton.SetActive(false);
        }
    }
    [UnityEngine.ContextMenu("Test Save Fajr To Database")]
    public void TestSaveFajrToDatabase()
    {
        if (scheduleDataManager == null)
        {
            Debug.LogError(
                "ImamScheduleDataManager is not assigned."
            );

            return;
        }

        string prayerTime =
            fajrTimeText != null
                ? fajrTimeText.text
                : "";

        string iqamaTime =
            fajrIqamaTimeText != null
                ? fajrIqamaTimeText.text
                : "";

        scheduleDataManager.SavePrayer(
            "Fajr",
            prayerTime,
            iqamaTime,
            0,
            null,
            false
        );
    }
    public bool IsSelectedDayPast
    {
        get
        {
            DateTime scheduleDate =
                GetScheduleDate().Date;

            // إذا حملنا وقت الإغلاق الحقيقي لليوم
            if (hasSelectedScheduleDate &&
                selectedDateEditCutoffLoaded)
            {
                return RamadanEvaluationClock.Now >=
                       selectedDateEditCutoff;
            }

            // Fallback أثناء تحميل وقت الفجر
            return scheduleDate < RamadanEvaluationClock.Today;
        }
    }

    public bool IsSelectedDayToday
    {
        get
        {
            return GetScheduleDate().Date == RamadanEvaluationClock.Today;
        }
    }

    public bool IsSelectedDayFuture
    {
        get
        {
            return GetScheduleDate().Date > RamadanEvaluationClock.Today;
        }
    }
    private void UpdateSelectedDayMode()
    {
        bool isToday = IsSelectedDayToday;

        if (iqamaSettingsCard != null)
        {
            iqamaSettingsCard.SetActive(isToday);
        }

        Debug.Log(
            "[ImamSchedule] Day mode = " +
            (IsSelectedDayPast
                ? "Past"
                : IsSelectedDayFuture
                    ? "Future"
                    : "Today")
        );
    }
    private void UpdatePrayerPlanStatus(
    int percentage,
    RTLTextMeshPro actionText,
    TMP_Text completionText,
    Image buttonImage
)
    {

        Debug.Log(
    $"[PLAN STATUS DEBUG] Percentage={percentage}, " +
    $"Action={actionText?.name}, Completion={completionText?.name}, " +
    $"Button={buttonImage?.name}"
);
        percentage = Mathf.Clamp(
            percentage,
            0,
            100
        );

        if (completionText != null)
        {
            completionText.text =
    ConvertToArabicDigits(
        percentage.ToString()
    ) + "٪";
        }

        if (percentage == 0)
        {
            if (actionText != null)
                actionText.text = "بدء الخطة";

            if (buttonImage != null)
                buttonImage.color =
                    notStartedPlanColor;
        }
        else if (percentage < 100)
        {
            if (actionText != null)
                actionText.text = "إكمال الخطة";

            if (buttonImage != null)
                buttonImage.color =
                    partialPlanColor;
        }
        else
        {
            if (actionText != null)
                actionText.text = "تعديل الخطة";

            if (buttonImage != null)
                buttonImage.color =
                    completePlanColor;
        }
    }

    public void RefreshPrayerPlanStatusesAfterSave()
    {
        if (!isActiveAndEnabled)
            return;

        UpdateAllPrayerPlanStatuses();
    }



    private void UpdateAllPrayerPlanStatuses()
    {

        scheduleStatusLoadVersion++;
        ApplyDefaultPrayerPlanStatuses();

        if (scheduleDataManager == null)
            return;

        StartCoroutine(ShowScheduleLoadingAfterDelay(scheduleStatusLoadVersion));
        StartCoroutine(
            LoadAndApplyPrayerPlanStatuses(
                scheduleStatusLoadVersion
            )
        );
    }
    private IEnumerator ShowScheduleLoadingAfterDelay(int loadVersion)
    {
        yield return new WaitForSecondsRealtime(0.15f);

        if (loadVersion != scheduleStatusLoadVersion ||
            !isActiveAndEnabled ||
            scheduleLoadingOwner != null ||
            GlobalUIManager.Instance == null)
        {
            yield break;
        }

        scheduleLoadingOwner = GlobalUIManager.Instance;
        scheduleLoadingOwner.AcquireLoading(this);
        scheduleLoadingOwner.ShowLoading("جاري تحميل جدول الصلاة...");
    }

    private IEnumerator LoadAndApplyPrayerPlanStatuses(
        int loadVersion)
    {
        yield return StartCoroutine(
            LoadAndApplyPrayerPlanStatusesCore(loadVersion)
        );

        // Only the latest request can hide the LoadingPanel.
        if (loadVersion != scheduleStatusLoadVersion)
            yield break;
        ++scheduleStatusLoadVersion;
        ReleaseScheduleLoading();

    }
    private void ReleaseScheduleLoading()
    {
        if (scheduleLoadingOwner != null)
            scheduleLoadingOwner.ReleaseLoading(this);

        scheduleLoadingOwner = null;
    }
    private IEnumerator LoadAndApplyPrayerPlanStatusesCore(
        int loadVersion)
    {
        DateTime requestedDate = GetScheduleDate().Date;

        float waitTime = 0f;

        // The selected day may still be loading from Supabase.

        while (waitTime < 15f)
        {
            if (loadVersion != scheduleStatusLoadVersion)
                yield break;

            bool correctDayReady =
                scheduleDataManager.IsSelectedDateReady &&
                scheduleDataManager.CurrentScheduleId > 0 &&
                scheduleDataManager.CurrentDayId > 0 &&
                scheduleDataManager.HasSelectedDate &&
                scheduleDataManager.SelectedGregorianDate.Date ==
                    requestedDate;

            if (correctDayReady)
                break;

            waitTime += Time.unscaledDeltaTime;
            yield return null;
        }

        if (loadVersion != scheduleStatusLoadVersion)
            yield break;

        if (!scheduleDataManager.IsSelectedDateReady ||
            scheduleDataManager.SelectedGregorianDate.Date != requestedDate ||
            scheduleDataManager.CurrentScheduleId <= 0 ||
            scheduleDataManager.CurrentDayId <= 0)
        {
            Debug.LogError(
                "[ImamSchedule] Failed to prepare selected date: " +
                requestedDate.ToString("yyyy-MM-dd")
            );

            ShowUpdateToast(
                "تعذر تحميل جدول الصلاة، حاولي مرة أخرى",
                false
            );

            yield break;
        }


        if (scheduleDataManager.CurrentScheduleId <= 0 ||
            scheduleDataManager.CurrentDayId <= 0)
        {
            Debug.Log(
                "[ImamSchedule] Prayer percentages unavailable: " +
                "Schedule/Day is not ready."
            );

            yield break;
        }

        yield return StartCoroutine(
            scheduleDataManager
                .LoadDayPrayerStatusesCoroutine()
        );

        // Ignore results from an outdated loading request.
        if (loadVersion != scheduleStatusLoadVersion ||
            requestedDate != GetScheduleDate().Date)
        {
            yield break;
        }

        ImamScheduleDataManager.PrayerRecord[] prayers =
            scheduleDataManager.LoadedDayPrayers;
        Debug.Log(
    $"[SAVED STATUS DEBUG] Count={prayers?.Length ?? -1}, " +
    $"Schedule={scheduleDataManager.CurrentScheduleId}, " +
    $"Day={scheduleDataManager.CurrentDayId}"
);
        if (prayers == null)
        {
            ShowUpdateToast("تعذر تحميل جدول الصلاة، حاولي مرة أخرى", false);
            yield break;
        }
        ApplySavedRamadanPrayerDetails(prayers);



        foreach (
            ImamScheduleDataManager.PrayerRecord prayer
            in prayers
        )
        {
            int percentage =
                prayer.completion_percentage;
            Debug.Log(
    $"[LOADED PRAYER DEBUG] PrayerId={prayer.prayer_id}, " +
    $"Percentage={percentage}"
);
            switch ((int)prayer.prayer_id)
            {
                case 1:
                    UpdatePrayerPlanStatus(
                        percentage,
                        fajrPlanActionText,
                        fajrPlanCompletionText,
                        fajrPlanButtonImage
                    );
                    break;

                case 2:
                    UpdatePrayerPlanStatus(
                        percentage,
                        dhuhrPlanActionText,
                        dhuhrPlanCompletionText,
                        dhuhrPlanButtonImage
                    );
                    break;

                case 3:
                    UpdatePrayerPlanStatus(
                        percentage,
                        asrPlanActionText,
                        asrPlanCompletionText,
                        asrPlanButtonImage
                    );
                    break;

                case 4:
                    UpdatePrayerPlanStatus(
                        percentage,
                        maghribPlanActionText,
                        maghribPlanCompletionText,
                        maghribPlanButtonImage
                    );
                    break;

                case 5:
                    UpdatePrayerPlanStatus(
                        percentage,
                        ishaPlanActionText,
                        ishaPlanCompletionText,
                        ishaPlanButtonImage
                    );
                    break;

                case 6:
                    UpdatePrayerPlanStatus(
                        percentage,
                        taraweehPlanActionText,
                        taraweehPlanCompletionText,
                        taraweehPlanButtonImage
                    );
                    break;

                case 7:
                    UpdatePrayerPlanStatus(
                        percentage,
                        qiyamPlanActionText,
                        qiyamPlanCompletionText,
                        qiyamPlanButtonImage
                    );
                    break;
            }
        }
    }

    private void ApplyDefaultPrayerPlanStatuses()
    {
        UpdatePrayerPlanStatus(
            0,
            fajrPlanActionText,
            fajrPlanCompletionText,
            fajrPlanButtonImage
        );

        UpdatePrayerPlanStatus(
            0,
            dhuhrPlanActionText,
            dhuhrPlanCompletionText,
            dhuhrPlanButtonImage
        );

        UpdatePrayerPlanStatus(
            0,
            asrPlanActionText,
            asrPlanCompletionText,
            asrPlanButtonImage
        );

        UpdatePrayerPlanStatus(
            0,
            maghribPlanActionText,
            maghribPlanCompletionText,
            maghribPlanButtonImage
        );

        UpdatePrayerPlanStatus(
            0,
            ishaPlanActionText,
            ishaPlanCompletionText,
            ishaPlanButtonImage
        );

        UpdatePrayerPlanStatus(
            0,
            taraweehPlanActionText,
            taraweehPlanCompletionText,
            taraweehPlanButtonImage
        );

        UpdatePrayerPlanStatus(
            0,
            qiyamPlanActionText,
            qiyamPlanCompletionText,
            qiyamPlanButtonImage
        );
    }

    private void LoadSelectedDatePrayerTimes()
    {
        if (PrayerTimesManager.Instance == null)
        {
            Debug.LogWarning(
                "[ImamSchedule] PrayerTimesManager not ready."
            );

            return;
        }

        PrayerTimesManager.Instance
            .GetPrayerTimesForDate(
                selectedScheduleDate,
                (success, times) =>
                {
                    if (!success ||
                        times == null)
                    {
                        selectedDatePrayerTimesLoaded =
                            false;

                        return;
                    }

                    selectedDatePrayerTimes =
                        times;

                    selectedDatePrayerTimesLoaded =
                        true;

                    UpdateAdhanTimes();
                    UpdateIqamaTimesOnPrayerCards();
                }
            );
    }
    private string ConvertToArabicDigits(string input)
    {
        if (string.IsNullOrEmpty(input))
            return input;

        return input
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

    private void UpdateDefaultRamadanPrayerDetails()
    {
        // Default number of Tasleems = 5
        // 5 Tasleems = 10 Rakahs.
        if (taraweehRakahCountText != null)
        {
            taraweehRakahCountText.text =
                ConvertToArabicDigits("10");
        }

        if (qiyamRakahCountText != null)
        {
            qiyamRakahCountText.text =
                ConvertToArabicDigits("10");
        }

        // Default Qiyam time = 1:00 AM.
        if (qiyamTimeText != null)
        {
            SetTextWithEnglishDigits(qiyamTimeText, "01:00 ص");
        }

        // Default Taraweeh time =
        // Isha Iqama + 20 minutes.
        if (taraweehTimeText != null &&
            ishaIqamaTimeText != null)
        {
            string normalized =
                ForceEnglishDigits(
                    ishaIqamaTimeText.text
                )
                .Replace("ص", "AM")
                .Replace("م", "PM")
                .Trim();

            DateTime ishaIqama;

            if (DateTime.TryParseExact(
                normalized,
              new[]
{
    "hh:mm tt",
    "h:mm tt",
    "tt hh:mm",
    "tt h:mm"
},
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out ishaIqama))
            {
                DateTime taraweeh =
                    ishaIqama.AddMinutes(20);

                string timeText =
                    taraweeh.ToString(
                        "hh:mm tt",
                        CultureInfo.InvariantCulture
                    )
                    .Replace("AM", "ص")
                    .Replace("PM", "م");

                SetTextWithEnglishDigits(taraweehTimeText, timeText);
            }
        }
    }
    private string ConvertDatabasePrayerTimeForDisplay(
    string databaseTime
)
    {
        if (string.IsNullOrWhiteSpace(databaseTime))
            return "";

        DateTime parsed;

        string[] formats =
        {
        "HH:mm:ss",
        "HH:mm"
    };

        if (!DateTime.TryParseExact(
            databaseTime,
            formats,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out parsed))
        {
            return databaseTime;
        }

        string display =
            parsed.ToString(
                "hh:mm tt",
                CultureInfo.InvariantCulture
            )
            .Replace("AM", "ص")
            .Replace("PM", "م");

        return ConvertToArabicDigits(display);
    }
    private void ApplySavedRamadanPrayerDetails(
    ImamScheduleDataManager.PrayerRecord[] prayers
)
    {
        if (prayers == null)
            return;

        foreach (
            ImamScheduleDataManager.PrayerRecord prayer
            in prayers
        )
        {
            int prayerId =
                (int)prayer.prayer_id;

            // Taraweeh = 6
            if (prayerId == 6)
            {
                if (!string.IsNullOrWhiteSpace(
                    prayer.prayer_time))
                {
                    if (taraweehTimeText != null)
                    {
                        SetTextWithEnglishDigits(
    taraweehTimeText,
    ConvertDatabasePrayerTimeForDisplay(prayer.prayer_time)
);
                    }
                }

                if (prayer.tasleem_count.HasValue &&
                    prayer.tasleem_count.Value > 0)
                {
                    int rakahs =
                        prayer.tasleem_count.Value * 2;

                    if (taraweehRakahCountText != null)
                    {
                        taraweehRakahCountText.text =
                            ConvertToArabicDigits(
                                rakahs.ToString()
                            );
                    }
                }
            }

            // Qiyam = 7
            else if (prayerId == 7)
            {
                if (!string.IsNullOrWhiteSpace(
                    prayer.prayer_time))
                {
                    if (qiyamTimeText != null)
                    {
                        SetTextWithEnglishDigits(
      qiyamTimeText,
      ConvertDatabasePrayerTimeForDisplay(prayer.prayer_time)
  );
                    }
                }

                if (prayer.tasleem_count.HasValue &&
                    prayer.tasleem_count.Value > 0)
                {
                    int rakahs =
                        prayer.tasleem_count.Value * 2;

                    if (qiyamRakahCountText != null)
                    {
                        qiyamRakahCountText.text =
                            ConvertToArabicDigits(
                                rakahs.ToString()
                            );
                    }
                }
            }
        }
    }


    public void CheckPrayerPlanEditable(DateTime date, Action<bool> completed)
    {
        DateTime today = RamadanEvaluationClock.Today;
        if (date.Date >= today)
        {
            completed(true);
            return;
        }

        GetEditCutoffTime(date, (success, cutoff) =>
            completed(success && RamadanEvaluationClock.Now < cutoff));
    }

    private void GetEditCutoffTime(
    DateTime selectedDate,
    Action<bool, DateTime> onFinished
)
    {
        if (PrayerTimesManager.Instance == null)
        {
            onFinished?.Invoke(
                false,
                selectedDate.Date.AddDays(1)
            );

            return;
        }

        DateTime nextDay =
            selectedDate.Date.AddDays(1);

        PrayerTimesManager.Instance
            .GetPrayerTimesForDate(
                nextDay,
                (success, times) =>
                {
                    if (!success ||
                        times == null)
                    {
                        onFinished?.Invoke(
                            false,
                            nextDay
                        );

                        return;
                    }
                    DateTime cutoffTime = times.fajr;

                    onFinished?.Invoke(
                        true,
                        cutoffTime
                    );
                }
            );
    }



    private void LoadSelectedDateEditCutoff()
    {
        DateTime requestedDate =
            selectedScheduleDate;

        GetEditCutoffTime(
            requestedDate,
            (success, cutoffTime) =>
            {
                // إذا المستخدم انتقل ليوم آخر أثناء التحميل
                if (selectedScheduleDate.Date !=
                    requestedDate.Date)
                {
                    return;
                }

                if (!success)
                {
                    selectedDateEditCutoffLoaded = false;
                    return;
                }

                selectedDateEditCutoff =
                    cutoffTime;

                selectedDateEditCutoffLoaded =
                    true;

                Debug.Log(
                    "[ImamSchedule] Edit cutoff = " +
                    selectedDateEditCutoff
                        .ToString("yyyy-MM-dd HH:mm")
                );

                UpdateSelectedDayMode();
            }
        );
    }
    private IEnumerator LoadRamadanConfirmation()
    {
        if (scheduleDataManager == null)
            yield break;

        // Load official Ramadan confirmation.
        yield return StartCoroutine(
            scheduleDataManager.LoadRamadanConfirmationCoroutine()
        );

        // Load official Shawwal confirmation.
        yield return StartCoroutine(
            scheduleDataManager.LoadShawwalConfirmationCoroutine()
        );

        ramadanConfirmedTomorrow = false;

        if (scheduleDataManager.RamadanStartConfirmed &&
            scheduleDataManager.ConfirmedRamadanStartDate.HasValue)
        {
            DateTime tomorrow =
                GetScheduleDate().Date.AddDays(1);

            ramadanConfirmedTomorrow =
                scheduleDataManager
                    .ConfirmedRamadanStartDate
                    .Value.Date == tomorrow;
        }

        Debug.Log(
            "[Ramadan] Official dates loaded. " +
            "Ramadan confirmed = " +
            scheduleDataManager.RamadanStartConfirmed +
            " | Shawwal confirmed = " +
            scheduleDataManager.ShawwalStartConfirmed
        );


        UpdateRamadanPrayerRows();
    }


    [UnityEngine.ContextMenu("TEST - Ramadan 29 Days")]
    private void TestRamadan29Days()
    {
        SetRamadanAnnouncementDemo(true);

        simulateShawwalAnnouncement = true;
        simulatedRamadanLength = 29;

        DateTime lastDay =
            new DateTime(2027, 2, 8).AddDays(28);

        SetSelectedDate(lastDay);

        Debug.Log("[Ramadan Test] 29 days - Last day = " +
                  lastDay.ToString("yyyy-MM-dd"));
    }

    [UnityEngine.ContextMenu("TEST - Ramadan 30 Days")]
    private void TestRamadan30Days()
    {
        SetRamadanAnnouncementDemo(true);

        simulateShawwalAnnouncement = true;
        simulatedRamadanLength = 30;

        DateTime lastDay =
            new DateTime(2027, 2, 8).AddDays(29);

        SetSelectedDate(lastDay);

        Debug.Log("[Ramadan Test] 30 days - Last day = " +
                  lastDay.ToString("yyyy-MM-dd"));
    }

    public enum ScheduleEntrySource
    {
        Home,
        Month
    }

    private ScheduleEntrySource entrySource =
        ScheduleEntrySource.Home;


    public void SetEntrySourceFromHome()
    {
        entrySource = ScheduleEntrySource.Home;

        DateTime today = RamadanEvaluationClock.Today;

        if (scheduleDataManager != null)
        {
            scheduleDataManager.SetSelectedDate(
                today,
                RamadanEvaluationClock.GetYear(today),
                RamadanEvaluationClock.GetMonth(today),
                RamadanEvaluationClock.GetDayOfMonth(today)
            );
        }

        SetSelectedDate(today);
    }

    public void SetEntrySourceFromMonth()
    {
        entrySource = ScheduleEntrySource.Month;
    }

    private void OnDisable()
    {
        PrayerSettingsSync.Changed -= RefreshIqamaSettings;
        ++scheduleStatusLoadVersion;
        ReleaseScheduleLoading();
        if (updateToastCoroutine != null)
        {
            StopCoroutine(updateToastCoroutine);
            updateToastCoroutine = null;
        }

        HideUpdateToast();
    }
    public void ApplyRamadanEvaluation()
    {
        bool testing = RamadanEvaluationClock.IsEnabled;
        DateTime date = RamadanEvaluationClock.Today;

        // تعطيل الاختبار القديم حتى ما يتعارض مع الزر.
        useRamadanTestDate = false;

        simulateRamadanAnnouncement = testing;

        simulatedRamadanConfirmed =
            testing &&
            RamadanEvaluationClock.AnnouncementConfirmed;

        simulatedRamadanStartDate =
            RamadanEvaluationClock.RamadanStart.ToString(
                "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture
            );

        simulateShawwalAnnouncement = testing;

        simulatedRamadanLength =
            RamadanEvaluationClock.RamadanDays;

        // نحدّث سياق قاعدة البيانات بالتاريخ نفسه.
        if (scheduleDataManager != null)
        {
            scheduleDataManager.SetSelectedDate(
                date,
                RamadanEvaluationClock.GetYear(date),
                RamadanEvaluationClock.GetMonth(date),
                RamadanEvaluationClock.GetDayOfMonth(date)
            );
        }

        // نحدّث التاريخ المعروض في صفحة الإمام.
        SetSelectedDate(date);
    }
}

