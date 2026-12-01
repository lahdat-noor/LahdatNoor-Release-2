
using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class KhatmahSaveRow
{
    public int khatmahNumber;
    public int scheduleDay;
    public DateTime gregorianDate;

    public string prayerName;
    public int rakahNumber;
    public int? tasleemNumber;
    public string rakahSection;

    public int surahNumber;
    public int startAyah;
    public int endAyah;

    public string chainId;
    public int chainOrder;
}

public static class KhatmahSavePreparation
{
    public static bool TryPrepare(
        List<KhatmahRakahAssignment> assignments,
        out List<KhatmahSaveRow> rows,
        out string error)
    {
        rows = new List<KhatmahSaveRow>();
        error = "";

        if (assignments == null || assignments.Count == 0)
        {
            error = "áÇ ÊæÌÏ ÑßÚÇÊ áÊÌåíÒåÇ";
            return false;
        }

        // One unique chain for this generation.
        string chainId = "khatmah-" + Guid.NewGuid().ToString("N");
        int chainOrder = 1;
        int khatmahNumber = assignments[0].khatmahNumber;

        foreach (KhatmahRakahAssignment assignment
                 in assignments)
        {
            if (assignment == null ||
                assignment.slot == null ||
                assignment.ranges == null ||
                assignment.ranges.Count == 0)
            {
                error = "ÊæÌÏ ÑßÚÉ ÈáÇ ŞÑÇÁÉ ÕÇáÍÉ";
                rows.Clear();
                return false;
            }

            if (assignment.khatmahNumber != khatmahNumber)
            {
                error = "áÇ íãßä ÏãÌ ÎÊãÊíä İí ÓáÓáÉ æÇÍÏÉ";
                rows.Clear();
                return false;
            }

            string prayer = assignment.slot.prayerName;

            bool isNight =
                prayer == "Taraweeh" ||
                prayer == "Qiyam";

            bool isFard =
                prayer == "Fajr" ||
                prayer == "Dhuhr" ||
                prayer == "Asr" ||
                prayer == "Maghrib" ||
                prayer == "Isha";

            if ((!isNight && !isFard) ||
                assignment.rakahNumber < 1 ||
                (isFard && assignment.rakahNumber > 2) ||
                (isNight &&
                 assignment.slot.gregorianDate == DateTime.MinValue))
            {
                error = "ÈíÇäÇÊ ÇáÕáÇÉ Ãæ ÇáÑßÚÉ ÛíÑ ÕÍíÍÉ";
                rows.Clear();
                return false;
            }

            if (assignment.slot.gregorianDate == DateTime.MinValue)
            {
                error = "ÊÇÑíÎ ÇáÕáÇÉ ÛíÑ ãÍÏÏ";
                rows.Clear();
                return false;
            }

            foreach (KhatmahAyahRange range in assignment.ranges)
            {
                if (range == null ||
                    range.surahNumber < 1 ||
                    range.surahNumber > 114 ||
                    range.startAyah < 1 ||
                    range.endAyah < range.startAyah)
                {
                    error = "äØÇŞ ÂíÇÊ ÛíÑ ÕÇáÍ";
                    rows.Clear();
                    return false;
                }

                KhatmahSaveRow row = new KhatmahSaveRow
                {
                    khatmahNumber = khatmahNumber,
                    scheduleDay = assignment.slot.day,
                    gregorianDate =
                        assignment.slot.gregorianDate.Date,

                    prayerName = prayer,
                    rakahNumber = assignment.rakahNumber,

                    tasleemNumber = isNight
                        ? (int?)((assignment.rakahNumber + 1) / 2)
                        : null,

                    rakahSection = "main",

                    surahNumber = range.surahNumber,
                    startAyah = range.startAyah,
                    endAyah = range.endAyah,

                    chainId = chainId,
                    chainOrder = chainOrder++
                };

                rows.Add(row);
            }
        }

        Debug.Log(
            "[Khatmah] Save preparation completed. " +
            "Rows = " + rows.Count +
            " | Chain = " + chainId
        );

        return true;
    }
}
