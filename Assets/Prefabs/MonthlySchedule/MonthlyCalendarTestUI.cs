using RTLTMPro;
using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;
public class MonthlyCalendarTestUI : MonoBehaviour
{
    [Header("Month Navigation")]
    [SerializeField] private GameObject monthNavigationButton;
    [SerializeField] private RTLTextMeshPro navigationText;
    [SerializeField] private Image arrowImage;
    private Button monthNavigationUnityButton;

    [Header("Day Colors")]
    [SerializeField]
    private Color pastDayColor =
    new Color32(0xE0, 0xD2, 0xD0, 0xFF);

    [SerializeField]
    private Color todayDayColor =
        new Color32(0xFB, 0xF5, 0xF2, 0xFF);

    [SerializeField]
    private Color futureDayColor =
        new Color32(0xFF, 0xFD, 0xFC, 0xFF);
    [Header("Header")]
    [SerializeField] private RTLTextMeshPro monthTitleText;
    [SerializeField] private TMP_Text yearText;
    [Header("Navigation")]
    [SerializeField] private MonthlyScheduleUI monthlyScheduleUI;
    [Header("Calendar")]
    [SerializeField] private Transform calendarGrid;
    [SerializeField] private GameObject dayCellPrefab;

    [Header("Schedule Status")]
    [SerializeField]
    private ImamScheduleDataManager scheduleDataManager;

    [SerializeField]
    private Color partialStatusColor =
        new Color32(0xD9, 0xA4, 0x61, 0xFF);

    [SerializeField]
    private Color completeStatusColor =
        new Color32(0x6F, 0xA8, 0x6B, 0xFF);

    private Dictionary<int, Image> dayStatusDots =
        new Dictionary<int, Image>();

    private UmAlQuraCalendar hijriCalendar =
      new UmAlQuraCalendar();

    private int currentHijriYear;
    private int currentHijriMonth;
    private Vector3 originalArrowScale;
    private bool forceLastFiveDaysForTest = false;
    private int ramadanDemoDays = 30;
    [Header("Ramadan Announcement Simulation")]
    [SerializeField] private bool useSimulatedToday = false;

    [SerializeField] private string simulatedTodayDate = "2027-02-07";

    private DateTime GetCalendarToday()
    {
        return RamadanEvaluationClock.Today;
    }

    [UnityEngine.ContextMenu("TEST - Ramadan Announcement")]
    private void TestRamadanAnnouncement()
    {
        // Simulate the last day of Shaaban.
        useSimulatedToday = true;
        simulatedTodayDate = "2027-02-07";
        forceLastFiveDaysForTest = true;
        ramadanDemoDays = 30;

        // Enable Ramadan announcement in the other UI pages.
        if (monthlyScheduleUI != null)
        {
            monthlyScheduleUI.SetRamadanDemoMode(true);
        }

        // Regenerate Shaaban calendar.
        LoadCurrentHijriMonth();

        Debug.Log(
            "[Ramadan Demo] Today = 2027-02-07" +
            " | Ramadan Confirmed = True" +
            " | Ramadan Starts = 2027-02-08"
        );
    }



    [UnityEngine.ContextMenu("STOP - Ramadan Announcement Test")]
    private void StopRamadanAnnouncementTest()
    {
        useSimulatedToday = false;
        forceLastFiveDaysForTest = false;
        if (monthlyScheduleUI != null)
        {
            monthlyScheduleUI.SetRamadanDemoMode(false);
        }
        LoadCurrentHijriMonth();

        Debug.Log("[Ramadan Demo] Simulation OFF");
    }
    private void UpdateCalendarScrollHeight()
    {
        RectTransform gridRect = calendarGrid as RectTransform;
        if (gridRect == null) return;

        GridLayoutGroup grid = gridRect.GetComponent<GridLayoutGroup>();
        if (grid == null) return;

        RectTransform content = gridRect.parent as RectTransform;
        if (content == null) return;

        int columns = 7;
        int rows = Mathf.CeilToInt(
            gridRect.childCount / (float)columns
        );

        float gridHeight =
            grid.padding.top +
            grid.padding.bottom +
            rows * grid.cellSize.y +
            Mathf.Max(0, rows - 1) * grid.spacing.y;

        gridRect.SetSizeWithCurrentAnchors(
            RectTransform.Axis.Vertical, gridHeight
        );

        // CalendarGrid starts 200 units below Content's top.
        float topOffset = -gridRect.anchoredPosition.y;

        content.SetSizeWithCurrentAnchors(
            RectTransform.Axis.Vertical,
            topOffset + gridHeight + 10f
        );
    }

    private void OnEnable()
    {
        if (arrowImage != null)
        {
            originalArrowScale =
                arrowImage.rectTransform.localScale;
        }

        if (monthNavigationButton != null)
        {
            monthNavigationUnityButton =
                monthNavigationButton.GetComponent<Button>();

            if (monthNavigationUnityButton != null)
            {
                monthNavigationUnityButton.onClick.RemoveListener(
                    OnMonthNavigationButtonClicked
                );

                monthNavigationUnityButton.onClick.AddListener(
                    OnMonthNavigationButtonClicked
                );
            }
        }

        if (returnToViewedMonth)
        {
            returnToViewedMonth = false;
            RequestCalendarRefresh();
            UpdateHeader();
        }
        else
        {
            LoadCurrentHijriMonth();
        }
    }

    private bool returnToViewedMonth;
    private float? dayReturnScrollPosition;

    internal void RememberMonthForDayReturn()
    {
        returnToViewedMonth = true;
        var scroll = calendarGrid != null ? calendarGrid.GetComponentInParent<ScrollRect>() : null;
        dayReturnScrollPosition = scroll != null ? scroll.verticalNormalizedPosition : 1f;
    }

    private void OnDisable()
    {
        if (calendarRefresh != null)
            StopCoroutine(calendarRefresh);
        calendarRefresh = null;
        calendarRefreshRunning = false;
        calendarRefreshPending = false;
        displayedCalendarMonth = null;
        monthStatusRequestVersion++;

        if (monthNavigationUnityButton != null)
        {
            monthNavigationUnityButton.onClick.RemoveListener(
                OnMonthNavigationButtonClicked
            );
        }
    }


    private void LoadCurrentHijriMonth()
    {
        DateTime today = GetCalendarToday();
        currentHijriYear =
            hijriCalendar.GetYear(today);

        currentHijriMonth =
            hijriCalendar.GetMonth(today);

        int daysInMonth =
            hijriCalendar.GetDaysInMonth(
                currentHijriYear,
                currentHijriMonth
            );

        Debug.Log(
            "[Hijri Calendar] Year = " +
            currentHijriYear +
            ", Month = " +
            currentHijriMonth +
            ", Days = " +
            daysInMonth
        );

        RequestCalendarRefresh();
        UpdateHeader();

    }


    private void GenerateHijriMonth()
    {
        if (calendarGrid == null ||
            dayCellPrefab == null)
        {
            Debug.LogError(
                "[MonthlyCalendar] Missing references."
            );

            return;
        }


      
        dayStatusDots.Clear();
        int daysInMonth =
            hijriCalendar.GetDaysInMonth(
                currentHijriYear,
                currentHijriMonth
            );

        if (useSimulatedToday &&
    currentHijriYear == 1448 &&
    currentHijriMonth == 9)
        {
            daysInMonth = ramadanDemoDays;
        }
        DateTime firstGregorianDay =
            hijriCalendar.ToDateTime(
                currentHijriYear,
                currentHijriMonth,
                1,
                0,
                0,
                0,
                0
            );

        if (useSimulatedToday &&
    currentHijriYear == 1448 &&
    currentHijriMonth == 9)
        {
            firstGregorianDay = new DateTime(2027, 2, 8);
        }

        if (!useSimulatedToday && currentHijriMonth == 9 &&
            scheduleDataManager != null && scheduleDataManager.RamadanStartConfirmed &&
            scheduleDataManager.ConfirmedRamadanStartDate is DateTime confirmedStart &&
            hijriCalendar.GetYear(confirmedStart) == currentHijriYear)
        {
            // Use the same dates as the saved Ramadan schedule rows.
            firstGregorianDay = confirmedStart.Date;
            daysInMonth = ImamScheduleDataManager.GetRamadanGridDayCount(currentHijriYear,
                firstGregorianDay, scheduleDataManager.ShawwalStartConfirmed
                    ? scheduleDataManager.ConfirmedShawwalStartDate : null);
        }

        int emptyCells =
            (int)firstGregorianDay.DayOfWeek;


        Debug.Log(
    "[UmAlQura Test] First day = " +
    firstGregorianDay.ToString("yyyy-MM-dd") +
    " | Weekday = " +
    firstGregorianDay.DayOfWeek +
    " | emptyCells = " +
    emptyCells
);


        // Empty cells before day 1
        for (int i = 0; i < emptyCells; i++)
        {
            GameObject emptyCell =
                Instantiate(
                    dayCellPrefab,
                    calendarGrid
                );
            Transform emptyStatusDot =
    emptyCell.transform.Find("StatusDot");

            if (emptyStatusDot != null)
            {
                emptyStatusDot.gameObject.SetActive(false);
            }
            TMP_Text emptyText =
                emptyCell.GetComponentInChildren<TMP_Text>();

            if (emptyText != null)
            {
                emptyText.text = "";
            }

            Button emptyButton =
                emptyCell.GetComponent<Button>();

            if (emptyButton != null)
            {
                emptyButton.interactable = false;
            }
        }


        // Actual Hijri days
        for (int day = 1; day <= daysInMonth; day++)
        {
            int capturedDay = day;

            GameObject cell =
                Instantiate(
                    dayCellPrefab,
                    calendarGrid
                );
            Transform statusDotTransform =
    cell.transform.Find("StatusDot");

            if (statusDotTransform != null)
            {
                Image statusDot =
                    statusDotTransform.GetComponent<Image>();

                if (statusDot != null)
                {
                    statusDot.gameObject.SetActive(false);

                    dayStatusDots[capturedDay] =
                        statusDot;
                }
            }
            // Use the same calculated first day for all demo dates.
            DateTime cellGregorianDate = firstGregorianDay.AddDays(capturedDay - 1);
            Image cellImage =
    cell.GetComponent<Image>();

            if (cellImage != null)
            {
                if (cellGregorianDate.Date < GetCalendarToday())
                {
                    cellImage.color = pastDayColor;
                }
                else if (cellGregorianDate.Date == GetCalendarToday())
                {
                    cellImage.color = todayDayColor;
                }
                else
                {
                    cellImage.color = futureDayColor;
                }
            }

            TMP_Text dayText =
                cell.GetComponentInChildren<TMP_Text>();

            if (dayText != null)
            {
                dayText.text =
      ConvertToArabicDigits(
          capturedDay.ToString()
      );
            }

            Button button =
                cell.GetComponent<Button>();

            if (button != null)
            {
                button.onClick.AddListener(() =>
                {
                    DateTime selectedGregorianDate = cellGregorianDate;

                    Debug.Log(
                        "[Selected Day] Hijri = " +
                        capturedDay + "/" +
                        currentHijriMonth + "/" +
                        currentHijriYear +
                        " | Gregorian = " +
                        selectedGregorianDate.ToString("yyyy-MM-dd") +
                        " | Weekday = " +
                        selectedGregorianDate.DayOfWeek
                    );
                    if (monthlyScheduleUI != null)
                    {
                        monthlyScheduleUI.OpenSelectedDay(
                            selectedGregorianDate,
                            currentHijriYear,
                            currentHijriMonth,
                            capturedDay
                        );
                    }
                });
            }
        }
        StartCoroutine(
    RefreshMonthStatusDots()
);
    }


    private void UpdateHeader()
    {
        string[] hijriMonthNames =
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

        if (currentHijriMonth >= 1 &&
            currentHijriMonth <= 12)
        {
            if (monthTitleText != null)
            {
                monthTitleText.text =
                    hijriMonthNames[currentHijriMonth - 1];
            }

            if (yearText != null)
            {
                yearText.text =
        ConvertToArabicDigits(
            currentHijriYear.ToString()
        );
            }

            Debug.Log(
                "[Monthly Header] " +
                hijriMonthNames[currentHijriMonth - 1] +
                " - " +
                currentHijriYear
            );

        }
        UpdateMonthNavigationButton();
    }


    // =========================
    // TEST MONTHS FROM INSPECTOR
    // =========================

    [UnityEngine.ContextMenu("Test Muharram")]
    private void TestMuharram()
    {
        TestHijriMonth(1);
    }

    [UnityEngine.ContextMenu("Test Safar")]
    private void TestSafar()
    {
        TestHijriMonth(2);
    }

    [UnityEngine.ContextMenu("Test Rabi Al-Awwal")]
    private void TestRabiAlAwwal()
    {
        TestHijriMonth(3);
    }

    [UnityEngine.ContextMenu("Test Rabi Al-Thani")]
    private void TestRabiAlThani()
    {
        TestHijriMonth(4);
    }

    [UnityEngine.ContextMenu("Test Jumada Al-Awwal")]
    private void TestJumadaAlAwwal()
    {
        TestHijriMonth(5);
    }

    [UnityEngine.ContextMenu("Test Jumada Al-Thani")]
    private void TestJumadaAlThani()
    {
        TestHijriMonth(6);
    }

    [UnityEngine.ContextMenu("Test Rajab")]
    private void TestRajab()
    {
        TestHijriMonth(7);
    }

    [UnityEngine.ContextMenu("Test Shaaban")]
    private void TestShaaban()
    {
        TestHijriMonth(8);
    }

    [UnityEngine.ContextMenu("Test Ramadan")]
    private void TestRamadan()
    {
        TestHijriMonth(9);
    }

    [UnityEngine.ContextMenu("Test Shawwal")]
    private void TestShawwal()
    {
        TestHijriMonth(10);
    }

    [UnityEngine.ContextMenu("Test Dhul Qadah")]
    private void TestDhulQadah()
    {
        TestHijriMonth(11);
    }

    [UnityEngine.ContextMenu("Test Dhul Hijjah")]
    private void TestDhulHijjah()
    {
        TestHijriMonth(12);
    }


    private void TestHijriMonth(int month)
    {
        DateTime today =
            DateTime.Now;

        currentHijriYear =
            hijriCalendar.GetYear(today);

        currentHijriMonth =
            month;

     RequestCalendarRefresh();
        UpdateHeader();

        Debug.Log(
            "[Hijri Test Month] " +
            currentHijriMonth +
            "/" +
            currentHijriYear
        );

    }
    public void OnMonthNavigationButtonClicked()
    {
        DateTime today = GetCalendarToday();
        int realHijriYear =
            hijriCalendar.GetYear(today);

        int realHijriMonth =
            hijriCalendar.GetMonth(today);

        bool isViewingCurrentMonth =
            currentHijriYear == realHijriYear &&
            currentHijriMonth == realHijriMonth;

        if (isViewingCurrentMonth)
        {
            MoveToNextMonth();
        }
        else
        {
            MoveToPreviousMonth();
        }
    }

    private void MoveToNextMonth()
    {
        currentHijriMonth++;

        if (currentHijriMonth > 12)
        {
            currentHijriMonth = 1;
            currentHijriYear++;
        }
        RequestCalendarRefresh();
        UpdateHeader();
    }

    private void MoveToPreviousMonth()
    {
        currentHijriMonth--;

        if (currentHijriMonth < 1)
        {
            currentHijriMonth = 12;
            currentHijriYear--;
        }

        RequestCalendarRefresh();
        UpdateHeader();
    }

    public bool CanOpenContinuationDate(DateTime source, DateTime destination)
    {
        if (hijriCalendar.GetYear(source) == hijriCalendar.GetYear(destination) &&
            hijriCalendar.GetMonth(source) == hijriCalendar.GetMonth(destination))
            return true;

        DateTime today = GetCalendarToday().Date;
        int year = hijriCalendar.GetYear(today);
        int month = hijriCalendar.GetMonth(today);
        int days = hijriCalendar.GetDaysInMonth(year, month) - hijriCalendar.GetDayOfMonth(today) + 1;
        DateTime next = today.AddDays(days);
        bool simulated = forceLastFiveDaysForTest || (RamadanEvaluationClock.IsEnabled &&
            today == RamadanEvaluationClock.RamadanStart.AddDays(-1).Date);
        return hijriCalendar.GetYear(destination) == hijriCalendar.GetYear(next) &&
            hijriCalendar.GetMonth(destination) == hijriCalendar.GetMonth(next) &&
            ContinuousReadingRules.IsNextMonthVisible(days, simulated);
    }

    private void UpdateMonthNavigationButton()
    {
        if (monthNavigationButton == null)
            return;

        DateTime today = GetCalendarToday();
        int realHijriYear =
            hijriCalendar.GetYear(today);

        int realHijriMonth =
            hijriCalendar.GetMonth(today);

        int realHijriDay =
            hijriCalendar.GetDayOfMonth(today);

        int daysInCurrentMonth =
            hijriCalendar.GetDaysInMonth(
                realHijriYear,
                realHijriMonth
            );

        bool isSimulatedLastShaabanDay =
     RamadanEvaluationClock.IsEnabled &&
     today.Date == RamadanEvaluationClock.RamadanStart.AddDays(-1).Date;

        bool isLastFiveDays =
            forceLastFiveDaysForTest ||
            isSimulatedLastShaabanDay ||
            ContinuousReadingRules.IsNextMonthVisible(daysInCurrentMonth - realHijriDay + 1);

        bool isViewingCurrentMonth =
            currentHijriYear == realHijriYear &&
            currentHijriMonth == realHijriMonth;

        int nextMonth = realHijriMonth + 1;
        int nextYear = realHijriYear;

        if (nextMonth > 12)
        {
            nextMonth = 1;
            nextYear++;
        }

        bool isViewingNextMonth =
            currentHijriYear == nextYear &&
            currentHijriMonth == nextMonth;

        bool shouldShow =
            isLastFiveDays &&
            (isViewingCurrentMonth ||
             isViewingNextMonth);

        monthNavigationButton.SetActive(shouldShow);

        if (!shouldShow)
            return;

        if (isViewingCurrentMonth)
        {
            if (navigationText != null)
            {
                navigationText.text =
                    GetHijriMonthName(nextMonth);
            }

            if (arrowImage != null)
            {
                arrowImage.rectTransform.localScale =
                    new Vector3(
                        Mathf.Abs(originalArrowScale.x),
                        originalArrowScale.y,
                        originalArrowScale.z
                    );
            }
        }
        else
        {
            if (navigationText != null)
            {
                navigationText.text =
                    GetHijriMonthName(realHijriMonth);
            }

            if (arrowImage != null)
            {
                arrowImage.rectTransform.localScale =
                    new Vector3(
                        -Mathf.Abs(originalArrowScale.x),
                        originalArrowScale.y,
                        originalArrowScale.z
                    );
            }
        }
    }

    private string GetHijriMonthName(int month)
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

        if (month < 1 || month > 12)
            return "";

        return months[month - 1];
    }

    [UnityEngine.ContextMenu("Test Month Navigation")]
    private void TestMonthNavigation()
    {
        forceLastFiveDaysForTest = true;

        LoadCurrentHijriMonth();

        Debug.Log(
            "[MonthlyCalendar Test] Last 5 days simulation ON"
        );
    }

    [UnityEngine.ContextMenu("Stop Month Navigation Test")]
    private void StopMonthNavigationTest()
    {
        forceLastFiveDaysForTest = false;

        LoadCurrentHijriMonth();

        Debug.Log(
            "[MonthlyCalendar Test] Last 5 days simulation OFF"
        );
    }


    private int monthStatusRequestVersion;

    private IEnumerator RefreshMonthStatusDots()
    {
        int requestVersion = ++monthStatusRequestVersion;
        int year = currentHijriYear;
        int month = currentHijriMonth;

        // Hide everything first.
        foreach (Image dot in dayStatusDots.Values)
        {
            if (dot != null)
                dot.gameObject.SetActive(false);
        }

        if (scheduleDataManager == null)
            yield break;

        yield return StartCoroutine(
            scheduleDataManager
                .LoadMonthPrayerStatusesForMonthCoroutine(
                    year,
                    month
                )
        );

        if (requestVersion != monthStatusRequestVersion ||
            year != currentHijriYear || month != currentHijriMonth)
            yield break;

        ImamScheduleDataManager.PrayerRecord[] prayers =
            scheduleDataManager.LoadedMonthPrayers;

        if (prayers == null ||
            prayers.Length == 0)
        {
            yield break;
        }

        foreach (KeyValuePair<int, Image> entry
                 in dayStatusDots)
        {
            int day = entry.Key;
            Image dot = entry.Value;

            UpdateStatusDotForDay(
                day,
                dot,
                prayers
            );
        }
    }


    private void UpdateStatusDotForDay(
    int hijriDay,
    Image statusDot,
    ImamScheduleDataManager.PrayerRecord[] prayers
)
    {
        if (statusDot == null)
            return;

        int requiredPrayerCount =
            GetRequiredPrayerCount(hijriDay);

        int startedCount = 0;
        int completedCount = 0;

        foreach (
            ImamScheduleDataManager.PrayerRecord prayer
            in prayers
        )
        {
            if ((int)prayer.day_id != hijriDay)
                continue;

            int prayerId =
                (int)prayer.prayer_id;

            if (!IsPrayerRequiredForDay(
                    prayerId,
                    hijriDay))
            {
                continue;
            }
            if (prayer.completion_percentage > 0)
                startedCount++;

            if (prayer.completion_percentage >= 100)
            {
                completedCount++;
            }
        }

        // Nothing planned yet.
        if (startedCount == 0)
        {
            statusDot.gameObject.SetActive(false);
            return;
        }

        statusDot.gameObject.SetActive(true);

        if (completedCount >= requiredPrayerCount)
        {
            statusDot.color =
                completeStatusColor;
        }
        else
        {
            statusDot.color =
                partialStatusColor;
        }
    }
    private int GetRequiredPrayerCount(
    int hijriDay
)
    {
        // Five obligatory prayers.
        int count = 5;

        if (IsTaraweehCalendarDay(hijriDay))
            count++;
        if (currentHijriMonth == 9 && hijriDay >= 20 && IsTaraweehCalendarDay(hijriDay))
            count++;

        return count;
    }
    private bool IsPrayerRequiredForDay(
    int prayerId,
    int hijriDay
)
    {
        // Fajr → Isha.
        if (prayerId >= 1 &&
            prayerId <= 5)
        {
            return true;
        }

        // Taraweeh.
        if (prayerId == 6)
        {
            return IsTaraweehCalendarDay(hijriDay);
        }

        // Qiyam.
        if (prayerId == 7)
        {
            return currentHijriMonth == 9 &&
                   hijriDay >= 20 && IsTaraweehCalendarDay(hijriDay);
        }

        return false;
    }

    private bool IsTaraweehCalendarDay(int hijriDay)
    {
        DateTime? start = useSimulatedToday && currentHijriYear == 1448
            ? new DateTime(2027, 2, 8)
            : scheduleDataManager != null && scheduleDataManager.RamadanStartConfirmed
                ? scheduleDataManager.ConfirmedRamadanStartDate : null;

        if (currentHijriMonth == 9)
            return hijriDay < 29 || (hijriDay == 29 &&
                (monthlyScheduleUI != null && monthlyScheduleUI.IsNight30Available()));

        if (currentHijriMonth != 8 ||
            !KhatmahDistributionEngine.IsFirstTaraweehDateSupported(start))
            return false;

        DateTime eve = start.Value.Date.AddDays(-1);
        return hijriCalendar.GetYear(eve) == currentHijriYear &&
            hijriCalendar.GetDayOfMonth(eve) == hijriDay;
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

    [UnityEngine.ContextMenu("TEST - Ramadan 29 Days Calendar")]
    private void TestRamadan29Calendar()
    {
        BeginRamadanCalendarDemo(29);
    }

    [UnityEngine.ContextMenu("TEST - Ramadan 30 Days Calendar")]
    private void TestRamadan30Calendar()
    {
        BeginRamadanCalendarDemo(30);
    }

    private void BeginRamadanCalendarDemo(int days)
    {
        useSimulatedToday = true;
        simulatedTodayDate = "2027-02-07";
        forceLastFiveDaysForTest = true;
        ramadanDemoDays = days;

        if (monthlyScheduleUI != null)
            monthlyScheduleUI.SetRamadanDemoMode(true, days);

        LoadCurrentHijriMonth();

        Debug.Log(
            "[Ramadan Calendar Demo] Days = " + days
        );
    }

    private (int year, int month)? displayedCalendarMonth;
    private Coroutine calendarRefresh;
    private bool calendarRefreshRunning = false;
    private bool calendarRefreshPending = false;
    public void RefreshAfterPrayerPlansChanged()
    {
        RequestCalendarRefresh();
    }
    private void RequestCalendarRefresh()
    {
        if (!isActiveAndEnabled)
            return;

        calendarRefreshPending = true;

        if (calendarRefreshRunning)
            return;

        calendarRefresh = StartCoroutine(ProcessCalendarRefreshQueue());
    }

    private IEnumerator ProcessCalendarRefreshQueue()
    {
        calendarRefreshRunning = true;

        while (calendarRefreshPending)
        {
            calendarRefreshPending = false;

            yield return StartCoroutine(
                RefreshCalendarSafely()
            );
        }

        calendarRefreshRunning = false;
        calendarRefresh = null;
    }



    private IEnumerator RefreshCalendarSafely()
    {
        if (calendarGrid == null)
            yield break;

        GridLayoutGroup grid =
            calendarGrid.GetComponent<GridLayoutGroup>();
        var scroll = calendarGrid.GetComponentInParent<ScrollRect>();
        float? returningPosition = dayReturnScrollPosition;
        dayReturnScrollPosition = null;
        float oldPosition = returningPosition ?? (scroll != null ? scroll.verticalNormalizedPosition : 1f);

        if (grid != null)
            grid.enabled = false;

        foreach (Transform child in calendarGrid)
        {
            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        // Wait for Unity to remove the destroyed objects.
        yield return null;

        GenerateHijriMonth();

        if (grid != null)
            grid.enabled = true;

        UpdateCalendarScrollHeight();
        Canvas.ForceUpdateCanvases();
        if (scroll != null)
        {
            scroll.StopMovement();
            bool sameMonth = returningPosition.HasValue || displayedCalendarMonth == (currentHijriYear, currentHijriMonth);
            scroll.verticalNormalizedPosition = sameMonth && !float.IsNaN(oldPosition)
                ? Mathf.Clamp01(oldPosition) : 1f;
        }
        displayedCalendarMonth = (currentHijriYear, currentHijriMonth);
    }


    public void ApplyRamadanEvaluation()
    {
        bool testing = RamadanEvaluationClock.IsEnabled;

        useSimulatedToday = testing;
        forceLastFiveDaysForTest = testing;

        ramadanDemoDays = RamadanEvaluationClock.RamadanDays;

        simulatedTodayDate = RamadanEvaluationClock.Today.ToString(
            "yyyy-MM-dd",
            CultureInfo.InvariantCulture
        );

        LoadCurrentHijriMonth();
    }
}
