
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public static class KhatmahDistributionEngine
{
    private static readonly string[] FardPrayerOrder =
    {
        "Fajr",
        "Dhuhr",
        "Asr",
        "Maghrib",
        "Isha"
    };

    public static bool IsQiyamOnly(KhatmahDistributionConfig config)
    {
        return config.selectedPrayers != null &&
               config.selectedPrayers.Count == 1 &&
               config.selectedPrayers[0] == "Qiyam";
    }

    public static (int firstDay, int firstEndDay, int lastDay, int minimumDays) GetDayLimits(
        KhatmahDistributionConfig config, int ramadanDayCount)
    {
        if (!IsQiyamOnly(config))
            return (1, 25, 29, 7);

        var slots = BuildReadingSlots(new KhatmahDistributionConfig
        {
            startDay = 1,
            endDay = 29,
            selectedPrayers = config.selectedPrayers
        }, ramadanDayCount, allowNight30: config.allowNight30);
        const int minimumQiyamDays = 7;

        return slots.Count == 0
            ? (1, 1, 0, minimumQiyamDays)
            : (slots[0].day, slots[0].day + minimumQiyamDays - 1,
               slots[slots.Count - 1].day, minimumQiyamDays);
    }

    public static void NormalizeDraftDays(KhatmahDistributionConfig config, int ramadanDayCount)
    {
        var limits = GetDayLimits(config, ramadanDayCount);
        config.endDay = Mathf.Clamp(config.endDay, limits.firstEndDay, limits.lastDay);
        config.startDay = Mathf.Clamp(config.startDay, limits.firstDay, config.endDay - limits.minimumDays + 1);
    }

    public static bool IsValidDateRange(KhatmahDistributionConfig config, int ramadanDayCount)
    {
        if (ramadanDayCount < 29 || ramadanDayCount > 30 ||
            config.startDay < 1 || config.endDay > 29 || config.startDay > config.endDay)
            return false;

        var limits = GetDayLimits(config, ramadanDayCount);
        if (IsQiyamOnly(config))
        {
            return config.startDay >= limits.firstDay && config.endDay <= limits.lastDay &&
                config.endDay - config.startDay + 1 >= limits.minimumDays;
        }

        return config.endDay >= limits.firstEndDay &&
               config.endDay - config.startDay + 1 >= limits.minimumDays;
    }

    public static List<KhatmahReadingSlot> BuildKhatmahReadingSlots(
        KhatmahDistributionConfig config,
        int ramadanDayCount,
        DateTime? ramadanStartDate = null)
    {
        return BuildReadingSlots(config, ramadanDayCount, ramadanStartDate, config.allowNight30);
    }

    internal static List<KhatmahReadingSlot> BuildLegacyCompletionSlots(
        KhatmahDistributionConfig config, int ramadanDayCount)
    {
        var slots = BuildReadingSlots(config, ramadanDayCount);
        if (slots.Count == 0)
            return slots;

        int completionIndex = slots.FindLastIndex(slot => slot.prayerName == "Qiyam");
        if (completionIndex < 0)
            completionIndex = slots.FindLastIndex(slot => slot.prayerName == "Taraweeh");
        if (completionIndex < 0)
            completionIndex = slots.Count - 1;

        slots.RemoveRange(completionIndex + 1, slots.Count - completionIndex - 1);
        return slots;
    }

    internal static bool IsFirstTaraweehDateSupported(DateTime? ramadanStartDate)
    {
        if (!ramadanStartDate.HasValue)
            return false;

        try
        {
            var calendar = new UmAlQuraCalendar();
            DateTime shaaban = ramadanStartDate.Value.Date.AddDays(-1);
            int day = calendar.GetDayOfMonth(shaaban);
            return calendar.GetMonth(shaaban) == 8 && day >= 29 && day <= 30 &&
                calendar.GetYear(shaaban) == calendar.GetYear(ramadanStartDate.Value.Date.AddDays(10));
        }
        catch (ArgumentOutOfRangeException)
        {
            return false;
        }
    }

    public static List<KhatmahReadingSlot> BuildReadingSlots(
        KhatmahDistributionConfig config,
        int ramadanDayCount,
        DateTime? ramadanStartDate = null,
        bool allowNight30 = false)
    {
        List<KhatmahReadingSlot> slots =
            new List<KhatmahReadingSlot>();

        if (config == null ||
            config.selectedPrayers == null ||
            config.selectedPrayers.Count == 0 ||
            ramadanDayCount < 29 ||
            ramadanDayCount > 30)
        {
            return slots;
        }

        int startDay = Mathf.Clamp(
            config.startDay, 1, 29
        );

        int endDay = Mathf.Clamp(
            config.endDay, startDay, 29
        );

        bool hasStartDate =
            ramadanStartDate.HasValue;

        DateTime firstRamadanDate = hasStartDate
            ? ramadanStartDate.Value.Date
            : DateTime.MinValue;

        HashSet<string> selectedPrayers =
            new HashSet<string>(
                config.selectedPrayers
            );

        // First Taraweeh takes place on the
        // last Shaaban evening.
        if (config.includeFirstTaraweeh && startDay == 1 &&
            (!hasStartDate || IsFirstTaraweehDateSupported(ramadanStartDate)) &&
            selectedPrayers.Contains("Taraweeh"))
        {
            DateTime shaabanDate = hasStartDate
                ? firstRamadanDate.AddDays(-1)
                : DateTime.MinValue;

            slots.Add(
                new KhatmahReadingSlot(
                    0,
                    "Taraweeh",
                    shaabanDate,
                    true
                )
            );
        }

        for (int day = startDay;
             day <= endDay;
             day++)
        {
            DateTime scheduleDate = hasStartDate
                ? firstRamadanDate.AddDays(day - 1)
                : DateTime.MinValue;

            // 1. Five Fard prayers
            foreach (string prayer in FardPrayerOrder)
            {
                if (!selectedPrayers.Contains(prayer))
                    continue;

                slots.Add(
                    new KhatmahReadingSlot(
                        day,
                        prayer,
                        scheduleDate,
                        false
                    )
                );
            }

            // 2. Taraweeh
            // Day 1 -> Taraweeh of night 2.
            // Day 26 -> Taraweeh of night 27.
            int nextNight = day + 1;

            bool nextNightExists =
                nextNight <= 29 ||
                (nextNight == 30 &&
                 ramadanDayCount == 30 &&
                 allowNight30);

            if (selectedPrayers.Contains("Taraweeh") &&
                nextNightExists)
            {
                slots.Add(
                    new KhatmahReadingSlot(
                        day,
                        "Taraweeh",
                        scheduleDate,
                        false
                    )
                );
            }

            // 3. Qiyam
            // Begins on the evening of Ramadan 20,
            // corresponding to night 21.
            // It belongs to the same displayed
            // schedule day as Taraweeh.
            if (selectedPrayers.Contains("Qiyam") &&
                day >= 20 &&
                nextNightExists)
            {
                slots.Add(
                    new KhatmahReadingSlot(
                        day,
                        "Qiyam",
                        scheduleDate,
                        false
                    )
                );
            }
        }

        return slots;
    }
}
