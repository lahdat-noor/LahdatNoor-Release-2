using System;
using System.Collections;
using System.Globalization;
using System.Reflection;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using RTLTMPro;

public class PrayerTimesDetailsPageUI : MonoBehaviour
{
    [Serializable]
    public class PrayerReminderRowUI
    {
        [Header("Bell")]
        public Button bellButton;
        public Image bellIcon;

        [Header("Controls")]
        public GameObject controlsGroup;
        public RTLTextMeshPro minutesText;
        public Button decreaseButton;
        public Button increaseButton;
    }
    [Header("Toggle Appearance")]
    public RectTransform reminderToggleHandle;
    public Image reminderToggleBackground;

    public float handleOffX = -12f;
    public float handleOnX = 12f;

    public Color toggleOnColor = new Color32(115, 58, 69, 255); // #733A45
    public Color toggleOffColor = new Color32(186, 170, 164, 255);

    private class PrayerState
    {
        public string key;
        public PrayerReminderRowUI row;
        public RTLTextMeshPro cardText;

        public bool draftEnabled;
        public int draftMinutes;

        public PrayerState(
            string key,
            PrayerReminderRowUI row,
            RTLTextMeshPro cardText
        )
        {
            this.key = key;
            this.row = row;
            this.cardText = cardText;
        }
    }

    [Header("Gregorian Date")]
    public RTLTextMeshPro gregorianDayText;
    public RTLTextMeshPro gregorianDateText;

    [Header("Hijri Date")]
    public RTLTextMeshPro hijriMonthText;
    public RTLTextMeshPro hijriDateText;

    [Header("Main Reminder Card")]
    public Toggle allPrayerRemindersToggle;
    public Button editRemindersButton;

    [Header("Prayer Reminders Popup")]
    public GameObject prayerRemindersPopupOverlay;
    public GameObject prayerRemindersPopup;
    public Button saveRemindersButton;
    public Button cancelRemindersButton;

    [Header("Bell Sprites")]
    public Sprite bellOutlineSprite;
    public Sprite bellFilledSprite;

    [Header("Fajr Reminder Row")]
    public PrayerReminderRowUI fajrReminderRow;

    [Header("Dhuhr Reminder Row")]
    public PrayerReminderRowUI dhuhrReminderRow;

    [Header("Asr Reminder Row")]
    public PrayerReminderRowUI asrReminderRow;

    [Header("Maghrib Reminder Row")]
    public PrayerReminderRowUI maghribReminderRow;

    [Header("Isha Reminder Row")]
    public PrayerReminderRowUI ishaReminderRow;

    [Header("Prayer Time Texts")]
    public RTLTextMeshPro fajrTimeText;
    public RTLTextMeshPro dhuhrTimeText;
    public RTLTextMeshPro asrTimeText;
    public RTLTextMeshPro maghribTimeText;
    public RTLTextMeshPro ishaTimeText;

    [Header("Reminder Texts On Prayer Cards")]
    public RTLTextMeshPro fajrReminderText;
    public RTLTextMeshPro dhuhrReminderText;
    public RTLTextMeshPro asrReminderText;
    public RTLTextMeshPro maghribReminderText;
    public RTLTextMeshPro ishaReminderText;

    [Header("Update Toast")]
    public GameObject updateStatusToast;
    public Image updateStatusToastImage;
    public RTLTextMeshPro updateStatusText;

    [Header("Reminder Settings")]
    public int defaultReminderMinutes = 5;
    public int reminderStep = 5;
    public int minimumReminderMinutes = 5;
    public int maximumReminderMinutes = 20;

    private string reminderDraftOwner;
    private void RefreshReminderSettings()
    {
        if (reminderDraftOwner != PrayerSettingsSync.CurrentUser)
            CloseAllPrayerRemindersPopup();
        UpdateMainReminderUI();
        UpdateReminderTexts();
    }

    private int SavedReminderMinutes(string key)
    {
        int index = Array.FindIndex(prayers, prayer => prayer.key == key);
        return PrayerSettingsSync.Reminders?.Minutes(index) ?? 0;
    }

    private const string FajrReminderKey =
        "Reminder_Fajr";

    private const string DhuhrReminderKey =
        "Reminder_Dhuhr";

    private const string AsrReminderKey =
        "Reminder_Asr";

    private const string MaghribReminderKey =
        "Reminder_Maghrib";

    private const string IshaReminderKey =
        "Reminder_Isha";

    private readonly Color successColor =
        new Color32(
            0x6F,
            0xA8,
            0x6B,
            0xFF
        );

    private readonly Color errorColor =
        new Color32(
            0xD9,
            0x4A,
            0x4A,
            0xFF
        );

    private PrayerState[] prayers;

    private Coroutine toastCoroutine;

    private bool controlsBound = false;

    // =========================================================
    // Unity Lifecycle
    // =========================================================

    private void Awake()
    {
        BuildPrayerStates();

        ConfigureEnglishNumberTexts();

        ConfigureAndBindInteractiveControls();

        HideToast();

        CloseAllPrayerRemindersPopup();
    }

    private void Start()
    {
        CloseAllPrayerRemindersPopup();
    }

    private void OnEnable()
    {
        PrayerSettingsSync.Changed += RefreshReminderSettings;
        if (
            prayers == null ||
            prayers.Length == 0
        )
        {
            BuildPrayerStates();
        }

        ConfigureEnglishNumberTexts();

        ConfigureAndBindInteractiveControls();

        UpdateMainReminderUI();

        UpdateReminderTexts();

        StartCoroutine(
            RefreshWhenPrayerTimesAreReady()
        );
    }

    // =========================================================
    // Build Prayer States
    // =========================================================

    private void BuildPrayerStates()
    {
        prayers = new[]
        {
            new PrayerState(
                FajrReminderKey,
                fajrReminderRow,
                fajrReminderText
            ),

            new PrayerState(
                DhuhrReminderKey,
                dhuhrReminderRow,
                dhuhrReminderText
            ),

            new PrayerState(
                AsrReminderKey,
                asrReminderRow,
                asrReminderText
            ),

            new PrayerState(
                MaghribReminderKey,
                maghribReminderRow,
                maghribReminderText
            ),

            new PrayerState(
                IshaReminderKey,
                ishaReminderRow,
                ishaReminderText
            )
        };
    }

    // =========================================================
    // Bind Controls
    // =========================================================

    private void ConfigureAndBindInteractiveControls()
    {
        if (controlsBound)
            return;

        controlsBound = true;

        ConfigureToggle(
            allPrayerRemindersToggle,
            OnPrayerRemindersToggleClicked
        );

        ConfigureButton(
            editRemindersButton,
            OpenEditRemindersPopup
        );

        ConfigureButton(
            saveRemindersButton,
            SavePrayerReminderSettings
        );

        ConfigureButton(
            cancelRemindersButton,
            CancelPrayerReminderChanges
        );

        if (prayers == null)
            return;

        for (
            int i = 0;
            i < prayers.Length;
            i++
        )
        {
            PrayerReminderRowUI row =
                prayers[i].row;

            if (row == null)
                continue;

            int index = i;

            ConfigureButton(
                row.bellButton,
                () =>
                    ToggleDraftPrayer(
                        index
                    )
            );

            ConfigureButton(
                row.decreaseButton,
                () =>
                    ChangeDraftMinutes(
                        index,
                        -reminderStep
                    )
            );

            ConfigureButton(
                row.increaseButton,
                () =>
                    ChangeDraftMinutes(
                        index,
                        reminderStep
                    )
            );
        }
    }

    private void ConfigureToggle(
        Toggle toggle,
        UnityAction<bool> action
    )
    {
        if (toggle == null)
            return;

        EnsureSelectableCanReceiveClicks(
            toggle
        );

        toggle.onValueChanged.AddListener(
            action
        );
    }

    private void ConfigureButton(
        Button button,
        UnityAction action
    )
    {
        if (button == null)
            return;

        EnsureSelectableCanReceiveClicks(
            button
        );

        button.onClick.AddListener(
            action
        );
    }

    private void EnsureSelectableCanReceiveClicks(
        Selectable selectable
    )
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

            clickGraphic =
                clickImage;

            selectable.targetGraphic =
                clickGraphic;
        }

        clickGraphic.raycastTarget =
            true;

        foreach (
            CanvasGroup group in
            selectable.GetComponentsInParent<
                CanvasGroup
            >(true)
        )
        {
            group.interactable =
                true;

            group.blocksRaycasts =
                true;
        }
    }

    // =========================================================
    // Page Refresh
    // =========================================================

    private IEnumerator RefreshWhenPrayerTimesAreReady()
    {
        UpdateDates();

        UpdateMainReminderUI();

        UpdateReminderTexts();

        float waitTime = 0f;

        while (
            (
                PrayerTimesManager.Instance == null ||
                !PrayerTimesManager
                    .Instance
                    .timesLoaded
            )
            &&
            waitTime < 5f
        )
        {
            waitTime +=
                Time.deltaTime;

            yield return null;
        }

        UpdatePrayerTimesText();
    }

    public void RefreshPageUI()
    {
        UpdateDates();

        UpdatePrayerTimesText();

        UpdateMainReminderUI();

        UpdateReminderTexts();
    }

    // =========================================================
    // Manual Refresh
    // =========================================================

    public void OnRefreshButtonClicked()
    {
        if (
            PrayerTimesManager.Instance == null
        )
        {
            ShowToast(
                "تعذر التحديث، لم يتم العثور على أوقات الصلاة",
                false
            );

            return;
        }

        PrayerTimesManager.Instance
            .RefreshPrayerTimes(
                success =>
                {
                    RefreshPageUI();

                    if (success)
                    {
                        PrayerLocalNotificationManager manager =
                            PrayerLocalNotificationManager
                                .Instance;

                        if (manager == null)
                        {
                            manager =
                                FindFirstObjectByType<
                                    PrayerLocalNotificationManager
                                >();
                        }

                        if (manager != null)
                        {
                            manager.MarkPrayerTimesRefreshedToday();

                        }

                        // Only reschedule if master switch is ON.
                        if (
                            IsPrayerRemindersEnabled()
                        )
                        {
                            RescheduleAllPrayerReminders();
                        }
                    }

                    ShowToast(
                        success
                            ? "تم تحديث أوقات الصلاة بنجاح"
                            : "تعذر التحديث، تحقق من اتصال الإنترنت",
                        success
                    );
                }
            );
    }

    // =========================================================
    // Main Toggle
    // =========================================================

    public void OnPrayerRemindersToggleClicked(
        bool isOn
    )
    {
        // =====================================================
        // ON -> OFF
        //
        // Stop notifications but KEEP saved minutes.
        // =====================================================

        if (!PrayerSettingsSync.CanSaveReminders)
        {
            UpdateMainReminderUI();
            ShowToast("إعدادات التنبيهات غير متاحة حاليًا", false);
            return;
        }
        reminderDraftOwner = PrayerSettingsSync.CurrentUser;
        if (!isOn)
        {
            var current = PrayerSettingsSync.Reminders;
            current = new PrayerSettingsSync.Values
            {
                fajr_minutes = current.fajr_minutes, dhuhr_minutes = current.dhuhr_minutes,
                asr_minutes = current.asr_minutes, maghrib_minutes = current.maghrib_minutes,
                isha_minutes = current.isha_minutes
            };
            SaveReminderValues(current);
            return;
        }

        // OFF -> ON
        //
        // If previous settings exist:
        // load the same values.
        //
        // First time:
        // default = 5 minutes.
        // =====================================================

        if (
            HasAnySavedReminderSettings()
        )
        {
            LoadDraftFromSavedSettings();
        }
        else
        {
            PrepareDefaultDraftSettings();
        }

        OpenPopupObjects();

        UpdatePopupUI();

        /*
         IMPORTANT:

         We do NOT save ReminderEnabledKey = 1 here.

         The switch appears ON while popup is open,
         but Save is what actually activates reminders.

         If Cancel is pressed,
         the switch returns to its previous state.
        */
    }

    // =========================================================
    // Edit Popup
    // =========================================================

    public void OpenEditRemindersPopup()
    {
        if (!PrayerSettingsSync.CanSaveReminders)
        {
            ShowToast("إعدادات التنبيهات غير متاحة حاليًا", false);
            return;
        }
        reminderDraftOwner = PrayerSettingsSync.CurrentUser;
        if (
            HasAnySavedReminderSettings()
        )
        {
            LoadDraftFromSavedSettings();
        }
        else
        {
            PrepareDefaultDraftSettings();
        }

        OpenPopupObjects();

        UpdatePopupUI();
    }

    public void OpenAllPrayerRemindersPopup()
    {
        OpenEditRemindersPopup();
    }

    private void OpenPopupObjects()
    {
        if (
            prayerRemindersPopupOverlay != null
        )
        {
            prayerRemindersPopupOverlay
                .SetActive(true);
        }

        if (
            prayerRemindersPopup != null
        )
        {
            prayerRemindersPopup
                .SetActive(true);
        }
    }

    public void CloseAllPrayerRemindersPopup()
    {
        if (
            prayerRemindersPopup != null
        )
        {
            prayerRemindersPopup
                .SetActive(false);
        }

        if (
            prayerRemindersPopupOverlay != null
        )
        {
            prayerRemindersPopupOverlay
                .SetActive(false);
        }
    }

    // =========================================================
    // Cancel
    // =========================================================

    public void CancelPrayerReminderChanges()
    {
        CloseAllPrayerRemindersPopup();

        bool isEnabled =
            IsPrayerRemindersEnabled();

        if (
            allPrayerRemindersToggle != null
        )
        {
            allPrayerRemindersToggle
                .SetIsOnWithoutNotify(
                    isEnabled
                );
        }

        UpdateMainReminderUI();

        UpdateReminderTexts();
    }

    // =========================================================
    // Save
    // =========================================================

    public void SavePrayerReminderSettings()
    {
        if (prayers == null || reminderDraftOwner != PrayerSettingsSync.CurrentUser) return;
        int Minutes(string key)
        {
            var prayer = Array.Find(prayers, item => item.key == key);
            return prayer != null && prayer.draftEnabled ? ClampReminderMinutes(prayer.draftMinutes) : 0;
        }

        var values = new PrayerSettingsSync.Values
        {
            fajr_minutes = Minutes(FajrReminderKey), dhuhr_minutes = Minutes(DhuhrReminderKey),
            asr_minutes = Minutes(AsrReminderKey), maghrib_minutes = Minutes(MaghribReminderKey),
            isha_minutes = Minutes(IshaReminderKey)
        };
        values.enabled = values.fajr_minutes + values.dhuhr_minutes + values.asr_minutes +
            values.maghrib_minutes + values.isha_minutes > 0;
        SaveReminderValues(values);
    }

    private void SaveReminderValues(PrayerSettingsSync.Values values)
    {
        PrayerSettingsSync.SaveReminders(values, success =>
        {
            if (this == null || !isActiveAndEnabled) return;
            UpdateMainReminderUI();
            UpdateReminderTexts();
            if (success) CloseAllPrayerRemindersPopup();
            ShowToast(success ? "تم حفظ إعدادات تنبيهات الصلاة" : "تعذر حفظ إعدادات تنبيهات الصلاة", success);
        });
    }

    // Master Enabled State
    // =========================================================

    private bool IsPrayerRemindersEnabled()
    {
        return PrayerSettingsSync.Reminders?.enabled == true;
    }

    // =========================================================
    // Check if user has previous values
    // =========================================================

    private bool HasAnySavedReminderSettings() => PrayerSettingsSync.RemindersExist;

    // =========================================================
    // First-Time Defaults
    // =========================================================

    private void PrepareDefaultDraftSettings()
    {
        if (prayers == null)
            return;

        int minutes =
            ClampReminderMinutes(
                defaultReminderMinutes
            );

        foreach (
            PrayerState prayer in prayers
        )
        {
            prayer.draftEnabled =
                true;

            prayer.draftMinutes =
                minutes;
        }
    }

    // =========================================================
    // Load Previous Saved Settings
    // =========================================================

    private void LoadDraftFromSavedSettings()
    {
        if (prayers == null)
            return;

        foreach (
            PrayerState prayer in prayers
        )
        {
            int savedMinutes =
                SavedReminderMinutes(prayer.key);

            prayer.draftEnabled =
                savedMinutes > 0;

            prayer.draftMinutes =
                savedMinutes > 0
                    ? ClampReminderMinutes(
                        savedMinutes
                    )
                    : ClampReminderMinutes(
                        defaultReminderMinutes
                    );
        }
    }

    // =========================================================
    // Bell
    // =========================================================

    private void ToggleDraftPrayer(
        int index
    )
    {
        if (
            !IsValidPrayerIndex(
                index
            )
        )
        {
            return;
        }

        PrayerState prayer =
            prayers[index];

        prayer.draftEnabled =
            !prayer.draftEnabled;

        if (
            prayer.draftMinutes <= 0
        )
        {
            prayer.draftMinutes =
                ClampReminderMinutes(
                    defaultReminderMinutes
                );
        }

        UpdatePopupUI();
    }

    // =========================================================
    // Plus / Minus
    // =========================================================

    private void ChangeDraftMinutes(
        int index,
        int amount
    )
    {
        if (
            !IsValidPrayerIndex(
                index
            )
        )
        {
            return;
        }

        PrayerState prayer =
            prayers[index];

        if (!prayer.draftEnabled)
            return;

        prayer.draftMinutes =
            ClampReminderMinutes(
                prayer.draftMinutes +
                amount
            );

        UpdatePopupUI();
    }

    private bool IsValidPrayerIndex(
        int index
    )
    {
        return
            prayers != null &&
            index >= 0 &&
            index < prayers.Length;
    }

    // =========================================================
    // Clamp Minutes
    // =========================================================

    private int ClampReminderMinutes(
        int minutes
    )
    {
        int safeStep =
            Mathf.Max(
                1,
                reminderStep
            );

        int safeMinimum =
            Mathf.Max(
                1,
                minimumReminderMinutes
            );

        int safeMaximum =
            Mathf.Max(
                safeMinimum,
                maximumReminderMinutes
            );

        int clamped =
            Mathf.Clamp(
                minutes,
                safeMinimum,
                safeMaximum
            );

        int steps =
            Mathf.RoundToInt(
                (
                    clamped -
                    safeMinimum
                )
                /
                (float)safeStep
            );

        int stepped =
            safeMinimum +
            steps * safeStep;

        return Mathf.Clamp(
            stepped,
            safeMinimum,
            safeMaximum
        );
    }

    // =========================================================
    // Popup UI
    // =========================================================

    private void UpdatePopupUI()
    {
        if (prayers == null)
            return;

        foreach (
            PrayerState prayer in prayers
        )
        {
            UpdatePrayerRowUI(
                prayer
            );
        }
    }

    private void UpdatePrayerRowUI(
        PrayerState prayer
    )
    {
        PrayerReminderRowUI row =
            prayer.row;

        if (row == null)
            return;

        /*
         IMPORTANT FIX:

         MinutesText was covering the + button
         and receiving the raycast.

         Keep this false.
        */
        if (row.minutesText != null)
        {
            SetTextWithEnglishDigits(
    row.minutesText,
    prayer.draftMinutes.ToString(
        CultureInfo.InvariantCulture
    ) + " د"
);
        }

        if (
            row.bellIcon != null
        )
        {
            Sprite targetSprite =
                prayer.draftEnabled
                    ? bellFilledSprite
                    : bellOutlineSprite;

            if (
                targetSprite != null
            )
            {
                row.bellIcon.sprite =
                    targetSprite;
            }

            row.bellIcon.raycastTarget =
                false;
        }

        if (
            row.controlsGroup != null
        )
        {
            row.controlsGroup.SetActive(
                prayer.draftEnabled
            );
        }

       

        if (
            row.decreaseButton != null
        )
        {
            row.decreaseButton
                .gameObject
                .SetActive(true);

            row.decreaseButton.interactable =
                prayer.draftEnabled &&
                prayer.draftMinutes >
                minimumReminderMinutes;
        }

        if (
            row.increaseButton != null
        )
        {
            row.increaseButton
                .gameObject
                .SetActive(true);

            row.increaseButton.interactable =
                prayer.draftEnabled &&
                prayer.draftMinutes <
                maximumReminderMinutes;
        }
    }

    // =========================================================
    // Main Switch UI
    // =========================================================

    private void UpdateMainReminderUI()
    {
        bool isEnabled = IsPrayerRemindersEnabled();

        if (allPrayerRemindersToggle != null)
        {
            // إبقاء الدائرة ظاهرة في الحالتين
            allPrayerRemindersToggle.graphic = null;
            allPrayerRemindersToggle.transition = Selectable.Transition.None;
            allPrayerRemindersToggle.SetIsOnWithoutNotify(isEnabled);
        }

        if (reminderToggleHandle != null)
        {
            reminderToggleHandle.gameObject.SetActive(true);

            Image handleImage = reminderToggleHandle.GetComponent<Image>();
            if (handleImage != null)
            {
                handleImage.enabled = true;
                handleImage.canvasRenderer.SetAlpha(1f);
            }

            Vector2 position = reminderToggleHandle.anchoredPosition;
            position.x = isEnabled ? handleOnX : handleOffX;
            reminderToggleHandle.anchoredPosition = position;
        }

        if (reminderToggleBackground != null)
        {
            reminderToggleBackground.color =
                isEnabled ? toggleOnColor : toggleOffColor;
        }

        if (editRemindersButton != null)
        {
            editRemindersButton.gameObject.SetActive(isEnabled);
        }
    }

    // =========================================================
    // Reminder Texts On Cards
    // =========================================================

    private void UpdateReminderTexts()
    {
        if (prayers == null)
            return;

        /*
         Master switch OFF:
         saved minutes remain internally,
         but UI correctly shows stopped.
        */

        if (
            !IsPrayerRemindersEnabled()
        )
        {
            foreach (
                PrayerState prayer in prayers
            )
            {
                SetReminderText(
                    prayer.cardText,
                    0
                );
            }

            return;
        }

        foreach (
            PrayerState prayer in prayers
        )
        {
            int minutes =
                SavedReminderMinutes(prayer.key);

            SetReminderText(
                prayer.cardText,
                minutes
            );
        }
    }

    private void SetReminderText(
        RTLTextMeshPro target,
        int minutes
    )
    {
        if (target == null)
            return;

        if (minutes <= 0)
        {
            SetTextWithEnglishDigits(
                target,
                "التنبيه متوقف"
            );

            return;
        }

        SetTextWithEnglishDigits(
            target,

            minutes.ToString(
                CultureInfo.InvariantCulture
            )
            +
            " دقائق قبل الأذان"
        );
    }

    // =========================================================
    // Re-Schedule Notifications
    // =========================================================

    private void RescheduleAllPrayerReminders()
    {
        PrayerLocalNotificationManager manager =
            PrayerLocalNotificationManager
                .Instance;

        if (manager == null)
        {
            manager =
                FindFirstObjectByType<
                    PrayerLocalNotificationManager
                >();
        }

        if (manager != null)
        {
            manager
                .ScheduleAllPrayerReminders();
        }
        else
        {
            Debug.LogWarning(
                "PrayerLocalNotificationManager was not found."
            );
        }
    }

    // =========================================================
    // Dates
    // =========================================================

    private void UpdateDates()
    {
        DateTime now =
            DateTime.Now;

        if (
            gregorianDayText != null
        )
        {
            gregorianDayText.text =
                GetArabicDayName(
                    now.DayOfWeek
                );
        }

        if (gregorianDateText != null)
        {
            SetTextWithEnglishDigits(
                gregorianDateText,
                now.ToString(
                    "dd-MM-yyyy",
                    CultureInfo.InvariantCulture
                )
            );
        }

        HijriCalendar hijri =
            new HijriCalendar();

        int hijriDay =
            hijri.GetDayOfMonth(
                now
            );

        int hijriMonth =
            hijri.GetMonth(
                now
            );

        int hijriYear =
            hijri.GetYear(
                now
            );

        if (
            hijriMonthText != null
        )
        {
            hijriMonthText.text =
                GetHijriMonthName(
                    hijriMonth
                );
        }

        string hijriDate =
            hijriDay.ToString(
                "00",
                CultureInfo.InvariantCulture
            )
            +
            "-"
            +
            hijriMonth.ToString(
                "00",
                CultureInfo.InvariantCulture
            )
            +
            "-"
            +
            hijriYear.ToString(
                CultureInfo.InvariantCulture
            );

        if (hijriDateText != null)
        {
            SetTextWithEnglishDigits(
                hijriDateText,
                hijriDate
            );
        }
    }

    // =========================================================
    // Prayer Times
    // =========================================================

    private void UpdatePrayerTimesText()
    {
        if (
            PrayerTimesManager.Instance == null ||
            !PrayerTimesManager
                .Instance
                .timesLoaded
        )
        {
            return;
        }

        PrayerTimesManager manager =
            PrayerTimesManager.Instance;

        SetTextWithEnglishDigits(
            fajrTimeText,
            FormatPrayerTime(
                manager.fajrTime
            )
        );

        SetTextWithEnglishDigits(
            dhuhrTimeText,
            FormatPrayerTime(
                manager.dhuhrTime
            )
        );

        SetTextWithEnglishDigits(
            asrTimeText,
            FormatPrayerTime(
                manager.asrTime
            )
        );

        SetTextWithEnglishDigits(
            maghribTimeText,
            FormatPrayerTime(
                manager.maghribTime
            )
        );

        SetTextWithEnglishDigits(
            ishaTimeText,
            FormatPrayerTime(
                manager.ishaTime
            )
        );
    }

    private string FormatPrayerTime(
        DateTime time
    )
    {
        return time
            .ToString(
                // RTLTMPro swaps the two numeric runs around the colon.
                "mm:hh tt",
                CultureInfo.InvariantCulture
            )
            .Replace(
                "AM",
                "ص"
            )
            .Replace(
                "PM",
                "م"
            );
    }

    // =========================================================
    // English Numbers
    // =========================================================

    private void ConfigureEnglishNumberTexts()
    {
        RTLTextMeshPro[] texts =
        {
            gregorianDateText,
            hijriDateText,

            fajrTimeText,
            dhuhrTimeText,
            asrTimeText,
            maghribTimeText,
            ishaTimeText,

            fajrReminderText,
            dhuhrReminderText,
            asrReminderText,
            maghribReminderText,
            ishaReminderText,

            fajrReminderRow != null
                ? fajrReminderRow.minutesText
                : null,

            dhuhrReminderRow != null
                ? dhuhrReminderRow.minutesText
                : null,

            asrReminderRow != null
                ? asrReminderRow.minutesText
                : null,

            maghribReminderRow != null
                ? maghribReminderRow.minutesText
                : null,

            ishaReminderRow != null
                ? ishaReminderRow.minutesText
                : null
        };

        foreach (
            RTLTextMeshPro text in texts
        )
        {
            ConfigureArabicNumbers(
                text
            );
        }
    }

    private void SetTextWithEnglishDigits(
     RTLTextMeshPro target,
     string value
 )
    {
        if (target == null)
            return;

        ConfigureArabicNumbers(target);

        target.text = value;
    }

    private void ConfigureArabicNumbers(
    RTLTextMeshPro target
)
    {
        if (target == null)
            return;

        // حوّل الأرقام الإنجليزية إلى أرقام عربية
        SetBoolMember(
            target,
            "PreserveNumbers",
            "preserveNumbers",
            false
        );

        // نبي أرقام عربية ٠١٢٣ وليس فارسية
        SetBoolMember(
            target,
            "Farsi",
            "farsi",
            false
        );

        // مهم للنصوص التي تبدأ برقم مثل التاريخ والوقت
        SetBoolMember(
            target,
            "ForceFix",
            "forceFix",
            true
        );
    }

    private void SetBoolMember(
        object target,
        string propertyName,
        string fieldName,
        bool value
    )
    {
        Type currentType = target.GetType();

        while (currentType != null)
        {
            PropertyInfo property =
                currentType.GetProperty(
                    propertyName,
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic |
                    BindingFlags.DeclaredOnly
                );

            if (
                property != null &&
                property.CanWrite &&
                property.PropertyType == typeof(bool)
            )
            {
                try
                {
                    property.SetValue(
                        target,
                        value
                    );

                    return;
                }
                catch
                {
                }
            }

            FieldInfo field =
                currentType.GetField(
                    fieldName,
                    BindingFlags.Instance |
                    BindingFlags.Public |
                    BindingFlags.NonPublic |
                    BindingFlags.DeclaredOnly
                );

            if (
                field != null &&
                field.FieldType == typeof(bool)
            )
            {
                field.SetValue(
                    target,
                    value
                );

                return;
            }

            currentType =
                currentType.BaseType;
        }
    }

    private string ForceEnglishDigits(
        string input
    )
    {
        if (
            string.IsNullOrEmpty(
                input
            )
        )
        {
            return input;
        }

        char[] chars =
            input.ToCharArray();

        for (
            int i = 0;
            i < chars.Length;
            i++
        )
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

    // =========================================================
    // Arabic Day
    // =========================================================

    private string GetArabicDayName(
        DayOfWeek day
    )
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

    // =========================================================
    // Hijri Month
    // =========================================================

    private string GetHijriMonthName(
        int month
    )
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

        if (
            month < 1 ||
            month > months.Length
        )
        {
            return string.Empty;
        }

        return months[
            month - 1
        ];
    }

    // =========================================================
    // Toast
    // =========================================================

    private void ShowToast(
        string message,
        bool isSuccess
    )
    {
        if (
            updateStatusToast == null ||
            updateStatusText == null
        )
        {
            return;
        }

        if (
            toastCoroutine != null
        )
        {
            StopCoroutine(
                toastCoroutine
            );
        }

        updateStatusToast
            .SetActive(true);

        updateStatusText.text =
            message;

        if (
            updateStatusToastImage != null
        )
        {
            updateStatusToastImage.color =
                isSuccess
                    ? successColor
                    : errorColor;
        }

        toastCoroutine =
            StartCoroutine(
                HideToastAfterDelay()
            );
    }

    private IEnumerator HideToastAfterDelay()
    {
        yield return new WaitForSecondsRealtime(2.5f);

        HideToast();

        toastCoroutine = null;
    }
    private void OnDisable()
    {
        PrayerSettingsSync.Changed -= RefreshReminderSettings;
        if (toastCoroutine != null)
        {
            StopCoroutine(toastCoroutine);
            toastCoroutine = null;
        }

        HideToast();
    }
    private void HideToast()
    {
        if (
            updateStatusToast != null
        )
        {
            updateStatusToast
                .SetActive(false);
        }
    }
  
}