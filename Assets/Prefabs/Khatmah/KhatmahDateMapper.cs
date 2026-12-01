
using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class KhatmahDateTarget
{
    public DateTime gregorianDate;
    public int ramadanDay;
    public int nightNumber;
    public bool isShaaban;
    public string prayerName;
}

public static class KhatmahDateMapper
{
    public static bool TryMap(
        List<KhatmahSaveRow> rows,
        DateTime confirmedRamadanStart,
        out List<KhatmahDateTarget> targets,
        out string error)
    {
        targets = new List<KhatmahDateTarget>();
        error = "";

        if (rows == null || rows.Count == 0 ||
            confirmedRamadanStart == DateTime.MinValue)
        {
            error = "»Ì«‰«  «·Œ „… √Ê »œ«Ì… —„÷«‰ €Ì— Ã«Â“…";
            return false;
        }

        DateTime start = confirmedRamadanStart.Date;

        foreach (KhatmahSaveRow row in rows)
        {
            if (row == null ||
                string.IsNullOrWhiteSpace(row.prayerName))
            {
                error = " ÊÃœ ﬁ—«¡… €Ì— ’«·Õ…";
                targets.Clear();
                return false;
            }

            bool isShaaban = row.scheduleDay == 0;

            DateTime expectedDate = isShaaban
                ? start.AddDays(-1)
                : start.AddDays(row.scheduleDay - 1);

            if (row.gregorianDate.Date != expectedDate ||
                row.scheduleDay < 0 ||
                row.scheduleDay > 30)
            {
                error = "ÌÊÃœ  ⁄«—÷ ›Ì  «—ÌŒ ≈ÕœÏ «·’·Ê« ";
                targets.Clear();
                return false;
            }

            if (isShaaban &&
                row.prayerName != "Taraweeh")
            {
                error = " —«ÊÌÕ √Ê· —„÷«‰ ÂÌ ›ﬁÿ «·„”„ÊÕ… ›Ì ÌÊ„ ‘⁄»«‰";
                targets.Clear();
                return false;
            }

            bool isNight =
                row.prayerName == "Taraweeh" ||
                row.prayerName == "Qiyam";

            KhatmahDateTarget target =
                new KhatmahDateTarget
                {
                    gregorianDate = expectedDate,
                    ramadanDay = row.scheduleDay,
                    nightNumber = isNight
                        ? row.scheduleDay + 1
                        : 0,
                    isShaaban = isShaaban,
                    prayerName = row.prayerName
                };

            targets.Add(target);
        }

        Debug.Log(
            "[Khatmah] Date mapping validated: " +
            targets.Count + " reading rows."
        );

        return true;
    }
}
