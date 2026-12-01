
using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class KhatmahRakahAssignment
{
    public int khatmahNumber;
    public int sequenceNumber;

    public KhatmahReadingSlot slot;
    public int rakahNumber;

    public List<KhatmahAyahRange> ranges =
        new List<KhatmahAyahRange>();
}

public static class KhatmahRakahDistributionEngine
{


    private static bool IsFard(string prayerName)
    {
        return prayerName == "Fajr" ||
               prayerName == "Dhuhr" ||
               prayerName == "Asr" ||
               prayerName == "Maghrib" ||
               prayerName == "Isha";
    }

    internal static int GetReadingRakahCount(string prayerName, Dictionary<string, int> rakahCounts)
    {
        if (IsFard(prayerName))
            return 2;

        if ((prayerName == "Taraweeh" || prayerName == "Qiyam") &&
            rakahCounts != null &&
            rakahCounts.TryGetValue(prayerName, out int count) &&
            count >= 2 && count % 2 == 0)
        {
            return count;
        }

        return 0;
    }

    private static int[] BalanceWords(List<int> words, int rakahCount)
    {
        int ayahCount = words.Count;
        var prefix = new long[ayahCount + 1];
        for (int i = 0; i < ayahCount; i++)
            prefix[i + 1] = prefix[i] + words[i];

        long target = prefix[ayahCount];
        // Scale the deviation by the number of rakahs to compare against the
        // exact mean without rounding it. A split by ayah count is a valid upper bound.
        for (int i = 1; i <= ayahCount; i++)
            prefix[i] *= rakahCount;

        long upper = 0;
        int start = 0;
        for (int remaining = rakahCount; remaining > 0; remaining--)
        {
            int end = start + (ayahCount - start + remaining - 1) / remaining;
            upper = Math.Max(upper, Math.Abs(prefix[end] - prefix[start] - target));
            start = end;
        }

        long lower = 0;
        while (lower < upper)
        {
            long middle = lower + (upper - lower) / 2;
            if (FindPartition(prefix, rakahCount, target, middle, null))
                upper = middle;
            else
                lower = middle + 1;
        }

        // With the smallest worst deviation fixed, minimize the sum of deviations.
        var previousEnds = new int[rakahCount + 1, ayahCount + 1];
        FindPartition(prefix, rakahCount, target, lower, previousEnds);
        var ends = new int[rakahCount];
        int boundary = ayahCount;
        for (int rakah = rakahCount; rakah > 0; rakah--)
        {
            ends[rakah - 1] = boundary;
            boundary = previousEnds[rakah, boundary];
        }
        return ends;
    }

    private static bool FindPartition(
        long[] prefix, int rakahCount, long target, long limit, int[,] previousEnds)
    {
        int ayahCount = prefix.Length - 1;
        var previous = new long[prefix.Length];
        var current = new long[prefix.Length];
        var nextReachable = new int[prefix.Length + 1];
        for (int i = 1; i <= ayahCount; i++)
            previous[i] = long.MaxValue;

        for (int rakah = 1; rakah <= rakahCount; rakah++)
        {
            nextReachable[ayahCount + 1] = ayahCount + 1;
            for (int i = ayahCount; i >= 0; i--)
            {
                current[i] = long.MaxValue;
                nextReachable[i] = previous[i] == long.MaxValue ? nextReachable[i + 1] : i;
            }

            // The preceding boundary must be in this word window. Both edges
            // move forward with the end, and every segment must contain an ayah.
            int first = rakah - 1;
            int last = first - 1;
            int lastEnd = ayahCount - (rakahCount - rakah);
            for (int end = rakah; end <= lastEnd; end++)
            {
                long desiredStart = prefix[end] - target;
                while (first < end && prefix[first] < desiredStart - limit)
                    first++;
                while (last + 1 < end && prefix[last + 1] <= desiredStart + limit)
                    last++;

                int candidate = nextReachable[first];
                if (candidate > last)
                    continue;

                if (previousEnds == null)
                {
                    current[end] = 0;
                    continue;
                }

                for (; candidate <= last; candidate = nextReachable[candidate + 1])
                {
                    long score = previous[candidate] + Math.Abs(desiredStart - prefix[candidate]);
                    if (score >= current[end])
                        continue;

                    current[end] = score;
                    previousEnds[rakah, end] = candidate;
                }
            }

            var swap = previous;
            previous = current;
            current = swap;
        }

        return previous[ayahCount] != long.MaxValue;
    }

    public static bool TryDistribute(
        List<KhatmahAssignedReading> readings,
        Dictionary<string, int> rakahCounts,
        out List<KhatmahRakahAssignment> result,
        out string error)
    {
        result = new List<KhatmahRakahAssignment>();
        error = "";

        if (readings == null || readings.Count == 0)
        {
            error = "·«  ÊÃœ ﬁ—«¡«  · Ê“Ì⁄Â«";
            return false;
        }

        if (rakahCounts == null)
        {
            error = "≈⁄œ«œ«  «·—ﬂ⁄«  €Ì— „ Ê›—…";
            return false;
        }

        foreach (KhatmahAssignedReading reading in readings)
        {
            if (reading == null ||
                reading.slot == null ||
                reading.ranges == null ||
                reading.ranges.Count == 0)
            {
                error = " ÊÃœ ﬁ—«¡… €Ì— ’«·Õ…";
                result.Clear();
                return false;
            }

            string prayerName = reading.slot.prayerName;

            int rakahCount = GetReadingRakahCount(prayerName, rakahCounts);
            if (rakahCount == 0)
            {
                error = "⁄œœ —ﬂ⁄«  «·ﬁ—«¡… €Ì— ’«·Õ ›Ì " + prayerName;
                result.Clear();
                return false;
            }

            // Expand all ranges into ordered ayah positions.
            List<Vector2Int> ayahs =
                new List<Vector2Int>();

            foreach (KhatmahAyahRange range
                     in reading.ranges)
            {
                if (range == null ||
                    range.surahNumber < 1 ||
                    range.surahNumber > 114 ||
                    range.startAyah < 1 ||
                    range.endAyah < range.startAyah)
                {
                    error = "‰ÿ«ﬁ ¬Ì«  €Ì— ’ÕÌÕ";
                    result.Clear();
                    return false;
                }

                for (int ayah = range.startAyah;
                     ayah <= range.endAyah;
                     ayah++)
                {
                    ayahs.Add(new Vector2Int(
                        range.surahNumber, ayah
                    ));
                }
            }

            if (ayahs.Count < rakahCount)
            {
                error =
                    "«·¬Ì«  «·„ «Õ… √ﬁ· „‰ —ﬂ⁄«  «·ﬁ—«¡… ›Ì " +
                    prayerName;

                result.Clear();
                return false;
            }

            int[] ends = null;
            if (ayahs.Count > rakahCount)
            {
                if (reading.AyahWordCounts.Count != ayahs.Count)
                {
                    error = "⁄œœ ﬂ·„«  «·¬Ì«  €Ì— „ Ê›— ›Ì " + prayerName;
                    result.Clear();
                    return false;
                }
                ends = BalanceWords(reading.AyahWordCounts, rakahCount);
            }

            int cursor = 0;

            for (int rakah = 1;
                 rakah <= rakahCount;
                 rakah++)
            {
                int end = ends == null ? rakah : ends[rakah - 1];

                KhatmahRakahAssignment assignment =
                    new KhatmahRakahAssignment
                    {
                        khatmahNumber =
                            reading.khatmahNumber,

                        sequenceNumber =
                            reading.sequenceNumber,

                        slot = reading.slot,

                        rakahNumber = rakah
                    };

                KhatmahAyahRange currentRange = null;

                while (cursor < end)
                {
                    Vector2Int position =
                        ayahs[cursor++];

                    if (currentRange != null &&
                        currentRange.surahNumber ==
                            position.x &&
                        currentRange.endAyah + 1 ==
                            position.y)
                    {
                        currentRange.endAyah =
                            position.y;
                    }
                    else
                    {
                        currentRange = new KhatmahAyahRange
                        {
                            surahNumber = position.x,
                            startAyah = position.y,
                            endAyah = position.y
                        };

                        assignment.ranges.Add(
                            currentRange
                        );
                    }
                }

                result.Add(assignment);
            }

            if (cursor != ayahs.Count)
            {
                error =
                    "·„ Ìﬂ „·  Ê“Ì⁄ ¬Ì«  «·’·«…";

                result.Clear();
                return false;
            }
        }

        Debug.Log(
            "[Khatmah] Rakah assignments generated: " +
            result.Count
        );

        return true;
    }



}
