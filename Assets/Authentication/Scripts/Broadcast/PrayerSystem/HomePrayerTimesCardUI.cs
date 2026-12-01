using RTLTMPro;
using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Displays the five daily prayers and their times on the Home screen.
public class HomePrayerTimesCardUI : MonoBehaviour
{
    [Header("Fajr")]
    public Image fajrCardImage;
    public Image fajrIconImage;
    public RTLTextMeshPro fajrNameText;
    public TMP_Text fajrTimeText;

    [Header("Dhuhr")]
    public Image dhuhrCardImage;
    public Image dhuhrIconImage;
    public RTLTextMeshPro dhuhrNameText;
    public TMP_Text dhuhrTimeText;

    [Header("Asr")]
    public Image asrCardImage;
    public Image asrIconImage;
    public RTLTextMeshPro asrNameText;
    public TMP_Text asrTimeText;

    [Header("Maghrib")]
    public Image maghribCardImage;
    public Image maghribIconImage;
    public RTLTextMeshPro maghribNameText;
    public TMP_Text maghribTimeText;

    [Header("Isha")]
    public Image ishaCardImage;
    public Image ishaIconImage;
    public RTLTextMeshPro ishaNameText;
    public TMP_Text ishaTimeText;
    [Header("Countdown")]
    public TMP_Text countdownText;

    [Header("Imam's prayer test")]
    [SerializeField] private ImamBroadcastSessionManager broadcastSessionManager;

    [Header("Active Prayer Duration")]
    [Tooltip("How many minutes the prayer card stays highlighted after its time begins.")]
    public int activePrayerDurationMinutes = 20;

    [Header("Colors")]
    public Color activeBackgroundColor =
        new Color32(0x73, 0x3A, 0x45, 0xFF);

    public Color inactiveBackgroundColor =
        new Color32(0xFF, 0xF9, 0xF5, 0xFF);

    public Color activeForegroundColor =
        new Color32(0xFB, 0xF5, 0xF2, 0xFF);

    public Color inactiveForegroundColor =
        new Color32(0x5E, 0x2F, 0x39, 0xFF);

    private void Update()
    {
        var tm = PrayerTimesManager.Instance;
        if (tm == null)
            return;

        if (broadcastSessionManager != null &&
            (RamadanEvaluationClock.IsEnabled || RamadanEvaluationClock.HasTestTime))
        {
            if (!broadcastSessionManager.TryGetSimulatedPrayerPreview(
                out DateTime simulatedNow, out var times, out string current,
                out string next, out DateTime nextTime))
            {
                RenderCards(null, null, null, null, null, "");
                if (countdownText != null)
                    countdownText.text = "";
                return;
            }

            RenderCards(times.fajr, times.dhuhr, times.asr, times.maghrib, times.isha, current);
            if (countdownText != null)
                countdownText.text = !string.IsNullOrEmpty(current)
                    ? FormatCountdownArabic("حان وقت صلاة " + current)
                    : BuildCountdownText(next, nextTime, simulatedNow);
            return;
        }

        if (!tm.timesLoaded)
            return;

        DateTime now = DateTime.Now;
        string active = GetActivePrayer(tm, now);
        string nextPrayer = GetNextPrayer(tm, now, out DateTime nextPrayerTime);

        RenderCards(tm.fajrTime, tm.dhuhrTime, tm.asrTime, tm.maghribTime, tm.ishaTime, active);
        if (countdownText != null)
            countdownText.text = BuildCountdownText(nextPrayer, nextPrayerTime, now);
    }

    private void RenderCards(
        DateTime? fajr, DateTime? dhuhr, DateTime? asr, DateTime? maghrib, DateTime? isha,
        string activePrayer)
    {
        SetPrayer(fajrCardImage, fajrIconImage, fajrNameText, fajrTimeText,
            "الفجر", fajr, activePrayer);
        SetPrayer(dhuhrCardImage, dhuhrIconImage, dhuhrNameText, dhuhrTimeText,
            "الظهر", dhuhr, activePrayer);
        SetPrayer(asrCardImage, asrIconImage, asrNameText, asrTimeText,
            "العصر", asr, activePrayer);
        SetPrayer(maghribCardImage, maghribIconImage, maghribNameText, maghribTimeText,
            "المغرب", maghrib, activePrayer);
        SetPrayer(ishaCardImage, ishaIconImage, ishaNameText, ishaTimeText,
            "العشاء", isha, activePrayer);
    }

    private void SetPrayer(
        Image cardImage,
        Image iconImage,
        RTLTextMeshPro nameText,
        TMP_Text timeText,
        string prayerName,
        DateTime? prayerTime,
        string activePrayerName)
    {
        if (cardImage == null || nameText == null || timeText == null)
            return;

        nameText.text = prayerName;
        timeText.text = prayerTime.HasValue ? FormatPrayerTimeDisplay(prayerTime.Value) : "--";

        bool isActivePrayer = activePrayerName == prayerName;
        cardImage.color = isActivePrayer ? activeBackgroundColor : inactiveBackgroundColor;

        Color foregroundColor = isActivePrayer ? activeForegroundColor : inactiveForegroundColor;
        nameText.color = foregroundColor;
        timeText.color = foregroundColor;
        if (iconImage != null)
            iconImage.color = foregroundColor;
    }

    private string GetActivePrayer(PrayerTimesManager tm, DateTime now)
    {
        if (IsInsideActiveWindow(now, tm.fajrTime))
            return "الفجر";

        if (IsInsideActiveWindow(now, tm.dhuhrTime))
            return "الظهر";

        if (IsInsideActiveWindow(now, tm.asrTime))
            return "العصر";

        if (IsInsideActiveWindow(now, tm.maghribTime))
            return "المغرب";

        if (IsInsideActiveWindow(now, tm.ishaTime))
            return "العشاء";

        return string.Empty;
    }

    private bool IsInsideActiveWindow(DateTime now, DateTime prayerTime)
    {
        return now >= prayerTime &&
               now < prayerTime.AddMinutes(activePrayerDurationMinutes);
    }

    private string GetNextPrayer(PrayerTimesManager tm, DateTime now, out DateTime nextPrayerTime)
    {
        if (now < tm.fajrTime)
        {
            nextPrayerTime = tm.fajrTime;
            return "الفجر";
        }

        if (now < tm.dhuhrTime)
        {
            nextPrayerTime = tm.dhuhrTime;
            return "الظهر";
        }

        if (now < tm.asrTime)
        {
            nextPrayerTime = tm.asrTime;
            return "العصر";
        }

        if (now < tm.maghribTime)
        {
            nextPrayerTime = tm.maghribTime;
            return "المغرب";
        }

        if (now < tm.ishaTime)
        {
            nextPrayerTime = tm.ishaTime;
            return "العشاء";
        }

        nextPrayerTime = tm.fajrTime.AddDays(1);
        return "الفجر";
    }

    private string BuildCountdownText(
      string prayerName,
      DateTime prayerTime,
      DateTime now)
    {
        TimeSpan remaining = prayerTime - now;

        if (remaining.TotalSeconds <= 0 ||
            string.IsNullOrEmpty(prayerName))
            return string.Empty;

        int totalMinutes =
            (int)Math.Ceiling(remaining.TotalMinutes);

        int hours = totalMinutes / 60;
        int minutes = totalMinutes % 60;

        string arabicPart =
            FormatCountdownArabic(
                $"صلاة {prayerName} بعد"
            );

        string timePart =
            ToArabicDigits(
                $"{hours}:{minutes:00}"
            );

        return timePart + " " + arabicPart;
    }
    private string ToArabicDigits(string text)
    {
        const string arabicDigits = "٠١٢٣٤٥٦٧٨٩";

        for (int i = 0; i < 10; i++)
        {
            text = text.Replace(
                (char)('0' + i),
                arabicDigits[i]
            );
        }

        return text;
    }
    private string FormatCountdownArabic(string message)
    {
        var result =
            new FastStringBuilder(
                RTLSupport.DefaultBufferSize
            );

        RTLSupport.FixRTL(
            message,
            result,
            false,  // Arabic وليس Farsi
            true,   // Preserve Numbers ← هذا المهم
            false
        );

        string fixedText = result.ToString();

        const string arabicDigits = "٠١٢٣٤٥٦٧٨٩";

        for (int i = 0; i < 10; i++)
        {
            fixedText = fixedText.Replace(
                (char)('0' + i),
                arabicDigits[i]
            );
        }

        return fixedText;
    }

    private string FormatPrayerTimeDisplay(DateTime time)
    {
        string clock = time.ToString("hh:mm", CultureInfo.InvariantCulture);
        const string arabicDigits = "٠١٢٣٤٥٦٧٨٩";

        for (int digit = 0; digit < arabicDigits.Length; digit++)
            clock = clock.Replace((char)('0' + digit), arabicDigits[digit]);

        string period = time.Hour < 12 ? "ص" : "م";
        return $"{period} {clock}";
    }
    private string FormatCountdownTime(int totalMinutes)
    {
        int hours = totalMinutes / 60;
        int minutes = totalMinutes % 60;
        return $"{hours}:{minutes:00}";
    }
}
