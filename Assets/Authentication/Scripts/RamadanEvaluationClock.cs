using System;
using System.Globalization;
using UnityEngine;

public static class RamadanEvaluationClock
{
    // حساب ومسجد الاختبار فقط.
    private const string TestUserId =
        "afd2d5cb-7e89-4249-8a63-607a13a8ce0d";

    private const long TestMosqueId = 29;

    public static readonly DateTime RamadanStart =
        new DateTime(2027, 2, 8);

    private static bool enabled;
    private static DateTime simulatedNow;
    private static TimeSpan? testTime;

    public static int RamadanDays { get; private set; } = 30;
    public static bool AnnouncementConfirmed { get; private set; }

    public static bool IsAuthorizedAccount
    {
        get
        {
            return
                PlayerPrefs.GetString("user_id", "") == TestUserId &&
                long.TryParse(
                    PlayerPrefs.GetString("mosque_id", ""),
                    out long mosqueId
                ) &&
                mosqueId == TestMosqueId;
        }
    }

    public static bool IsEnabled
    {
        get
        {
            ClearTestIfUnauthorized();
            return enabled;
        }
    }

    public static bool HasTestTime
    {
        get
        {
            ClearTestIfUnauthorized();
            return testTime.HasValue;
        }
    }

    public static DateTime Now
    {
        get
        {
            DateTime current = IsEnabled ? simulatedNow : DateTime.Now;

            return testTime.HasValue
                ? current.Date.Add(testTime.Value)
                : current;
        }
    }

    public static DateTime Today => Now.Date;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        End();
        RamadanDays = 30;
        simulatedNow = default;
    }

    public static bool Begin(int days)
    {
        if (!IsAuthorizedAccount || days != 30)
            return false;

        RamadanDays = 30;
        simulatedNow = RamadanStart.AddDays(-1).AddHours(12);
        testTime = null;
        AnnouncementConfirmed = true;
        enabled = true;

        return true;
    }
    public static void End()
    {
        enabled = false;
        testTime = null;
        AnnouncementConfirmed = false;
    }

    public static void SetDay(int ramadanDay)
    {
        if (!IsEnabled)
            return;

        int day = Mathf.Clamp(ramadanDay, 0, RamadanDays + 1);

        simulatedNow = RamadanStart
            .AddDays(day - 1)
            .AddHours(12);
    }

    public static void SetTime(int hour, int minute)
    {
        if (!IsEnabled || hour < 0 || hour > 23 || minute < 0 || minute > 59)
            return;

        testTime = null;
        simulatedNow = simulatedNow.Date.AddHours(hour).AddMinutes(minute);
    }

    public static void SetTestTime(TimeSpan time)
    {
        if (!IsAuthorizedAccount ||
            time < TimeSpan.Zero ||
            time >= TimeSpan.FromDays(1))
            return;

        testTime = time;
    }

    public static void SetAnnouncement(bool confirmed)
    {
        if (IsEnabled)
            AnnouncementConfirmed = confirmed;
    }

    public static int GetYear(DateTime date)
    {
        return IsSimulatedMonth(date)
            ? 1448
            : new UmAlQuraCalendar().GetYear(date);
    }

    public static int GetMonth(DateTime date)
    {
        if (!IsSimulatedMonth(date))
            return new UmAlQuraCalendar().GetMonth(date);

        return date.Date < RamadanStart.AddDays(RamadanDays)
            ? 9
            : 10;
    }

    public static int GetDayOfMonth(DateTime date)
    {
        if (!IsSimulatedMonth(date))
            return new UmAlQuraCalendar().GetDayOfMonth(date);

        DateTime monthStart = GetMonth(date) == 9
            ? RamadanStart
            : RamadanStart.AddDays(RamadanDays);

        return (date.Date - monthStart).Days + 1;
    }

    private static bool IsSimulatedMonth(DateTime date)
    {
        return IsEnabled &&
               date.Date >= RamadanStart &&
               date.Date < RamadanStart.AddDays(RamadanDays + 29);
    }

    private static void ClearTestIfUnauthorized()
    {
        if ((enabled || testTime.HasValue) && !IsAuthorizedAccount)
            End();
    }
}