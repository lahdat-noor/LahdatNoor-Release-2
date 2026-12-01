
using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class KhatmahAyahRange
{
    public int surahNumber;
    public int startAyah;
    public int endAyah;
}

[Serializable]
public class KhatmahAssignedReading
{
    public int khatmahNumber;
    public int sequenceNumber;
    public KhatmahReadingSlot slot;

    public List<KhatmahAyahRange> ranges =
        new List<KhatmahAyahRange>();

    public int estimatedWordCount;
    internal readonly List<int> AyahWordCounts = new List<int>();
}

public static class KhatmahQuranDistributionEngine
{
    // Quran page numbers are read directly from quran.db
    // through DatabaseManager.QuranAyahRecord.page.
    // No Resources JSON file is required.

    private static float GetPrayerWeight(
        string prayer,
        bool light)
    {
        if (prayer == "Taraweeh")
            return 2f;

        if (prayer == "Qiyam")
            return 1.5f;

        return light ? 0.35f : 1f;
    }

    private static bool IsFard(string prayer)
    {
        return prayer == "Fajr" ||
               prayer == "Dhuhr" ||
               prayer == "Asr" ||
               prayer == "Maghrib" ||
               prayer == "Isha";
    }

    private static int CountWords(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return 1;

        return Mathf.Max(
            1,
            text.Split(
                new char[]
                {
                    ' ',
                    '\n',
                    '\r',
                    '\t'
                },
                StringSplitOptions.RemoveEmptyEntries
            ).Length
        );
    }

    private static int[] BuildPageEnds(int[] pages, int pageCap)
    {
        var ends = new int[pages.Length];
        int end = 0;
        for (int start = 0; start < pages.Length; start++)
        {
            while (end < pages.Length && pages[end] - pages[start] < pageCap)
                end++;
            ends[start] = end;
        }

        return ends;
    }

    private static bool[][] BuildFeasibleStarts(
        List<KhatmahReadingSlot> slots, int[] minimumAyahs, int[] pageEnds)
    {
        int ayahCount = pageEnds.Length;
        var feasible = new bool[slots.Count + 1][];
        feasible[slots.Count] = new bool[ayahCount + 1];
        feasible[slots.Count][ayahCount] = true;

        // For each possible start, the next prayer must have a feasible start
        // between this prayer's minimum reading and its exclusive page limit.
        var nextFeasible = new int[ayahCount + 1];
        for (int i = slots.Count - 1; i >= 0; i--)
        {
            int next = ayahCount + 1;
            for (int end = ayahCount; end >= 0; end--)
            {
                if (feasible[i + 1][end])
                    next = end;
                nextFeasible[end] = next;
            }

            bool capped = IsFard(slots[i].prayerName);
            int required = minimumAyahs[i] - minimumAyahs[i + 1];
            int latestEnd = ayahCount - minimumAyahs[i + 1];
            var row = new bool[ayahCount + 1];
            for (int start = 0; start <= ayahCount - minimumAyahs[i]; start++)
            {
                int limit = capped ? Mathf.Min(latestEnd, pageEnds[start]) : latestEnd;
                row[start] = nextFeasible[start + required] <= limit;
            }

            feasible[i] = row;
        }

        return feasible;
    }

    private static int FindFeasibleEnd(int preferred, int minimum, int maximum, bool[] feasible)
    {
        if (feasible[preferred])
            return preferred;

        // The current start was proven feasible. Search outwards to stay close
        // to the weighted boundary, favoring the earlier end on ties.
        for (int distance = 1; preferred - distance >= minimum || preferred + distance <= maximum; distance++)
        {
            int earlier = preferred - distance;
            if (earlier >= minimum && feasible[earlier])
                return earlier;

            int later = preferred + distance;
            if (later <= maximum && feasible[later])
                return later;
        }

        throw new InvalidOperationException("A feasible prayer start must have a feasible end.");
    }

    internal sealed class QuranSnapshot
    {
        public readonly List<DatabaseManager.QuranAyahRecord> Ayahs;
        public readonly Dictionary<int, int> SurahAyahCounts = new Dictionary<int, int>();

        public QuranSnapshot(List<DatabaseManager.QuranAyahRecord> ayahs)
        {
            Ayahs = ayahs;
            foreach (var ayah in ayahs)
            {
                SurahAyahCounts.TryGetValue(ayah.surah, out int count);
                SurahAyahCounts[ayah.surah] = count + 1;
            }
        }
    }

    internal static QuranSnapshot ReadQuranSnapshot(DatabaseManager database)
    {
        var ayahs = database != null && database.IsReady ? database.GetAllAyahs() : null;
        return ayahs == null || ayahs.Count == 0 ? null : new QuranSnapshot(ayahs);
    }

    // Builds a Quran distribution in memory.
    // Does not write anything to Supabase.

    public static bool TryBuildDistribution(
        DatabaseManager database,
        KhatmahDistributionConfig config,
        int ramadanDayCount,
        DateTime ramadanStartDate,
        Dictionary<string, int> rakahCounts,
        out List<KhatmahAssignedReading> result,
        out string error)
    {
        return TryBuildDistribution(database, config, ramadanDayCount, ramadanStartDate,
            rakahCounts, out result, out error, null);
    }

    internal static bool TryBuildDistribution(
        DatabaseManager database,
        KhatmahDistributionConfig config,
        int ramadanDayCount,
        DateTime ramadanStartDate,
        Dictionary<string, int> rakahCounts,
        out List<KhatmahAssignedReading> result,
        out string error,
        QuranSnapshot snapshot)
    {
        result = new List<KhatmahAssignedReading>();
        error = "";

        // ==========================================
        // Database validation
        // ==========================================

        if (database == null || !database.IsReady)
        {
            error = "ﬁ«⁄œ… »Ì«‰«  «·ﬁ—¬‰ €Ì— Ã«Â“….";
            return false;
        }

        if (config == null)
        {
            error = "≈⁄œ«œ«  «·Œ „… €Ì— „ÊÃÊœ….";
            return false;
        }

        // ==========================================
        // Day validation
        // ==========================================

        if (!KhatmahDistributionEngine.IsValidDateRange(config, ramadanDayCount))
        {
            error = KhatmahDistributionEngine.IsQiyamOnly(config)
                ? "«Œ — ”»⁄ ·Ì«· „ «Õ… ⁄·Ï «·√ﬁ· ··ﬁÌ«„."
                : "«·„œ… ·«  ﬁ· ⁄‰ 7 √Ì«„ ÊÌﬂÊ‰ «·≈ „«„ »Ì‰ 25 Ê29 —„÷«‰.";
            return false;
        }

        // ==========================================
        // Light Fard validation
        // ==========================================

        bool usePageCap =
            config.lightFardReadingEnabled;

        if (usePageCap &&
            (config.lightFardPages < 1 ||
             config.lightFardPages > 4))
        {
            error =
                "«Œ «—Ì „ﬁœ«—« „‰ ’›Õ… ≈·Ï √—»⁄ ’›Õ« .";

            return false;
        }

        // ==========================================
        // Build prayer slots
        // ==========================================

        List<KhatmahReadingSlot> slots =
            KhatmahDistributionEngine.BuildKhatmahReadingSlots(
                config,
                ramadanDayCount,
                ramadanStartDate
            );

        if (slots == null || slots.Count == 0)
        {
            error = "«Œ «—Ì ’·«… Ê«Õœ… ⁄·Ï «·√ﬁ·.";
            return false;
        }

        // ==========================================
        // Read Quran database
        // ==========================================

        snapshot = snapshot ?? ReadQuranSnapshot(database);
        if (snapshot == null)
        {
            error = " ⁄–— ﬁ—«¡… ¬Ì«  «·ﬁ—¬‰.";
            return false;
        }

        // ==========================================
        // Find starting ayah
        // ==========================================

        var allAyahs = snapshot.Ayahs;
        int start = -1;

        for (int i = 0; i < allAyahs.Count; i++)
        {
            if (allAyahs[i].surah ==
                    config.startSurahNumber &&
                allAyahs[i].ayah ==
                    config.startAyahNumber)
            {
                start = i;
                break;
            }
        }

        if (start < 0)
        {
            error =
                "”Ê—… «·»œ«Ì… √Ê «·¬Ì… €Ì— „ÊÃÊœ….";

            return false;
        }

        List<DatabaseManager.QuranAyahRecord> ayahs =
            allAyahs.GetRange(
                start,
                allAyahs.Count - start
            );

        // ==========================================
        // Verify end of Quran
        // ==========================================

        if (ayahs[ayahs.Count - 1].surah != 114 ||
            !snapshot.SurahAyahCounts.TryGetValue(114, out int lastSurahCount) ||
            ayahs[ayahs.Count - 1].ayah != lastSurahCount)
        {
            error =
                "‰Â«Ì… »Ì«‰«  «·„’Õ› €Ì— „ﬂ „·….";

            return false;
        }

        int[] minimumAyahs = new int[slots.Count + 1];
        for (int i = slots.Count - 1; i >= 0; i--)
        {
            string prayer = slots[i].prayerName;
            int count = KhatmahRakahDistributionEngine.GetReadingRakahCount(prayer, rakahCounts);
            if (count == 0)
            {
                error = "⁄œœ —ﬂ⁄«  «·ﬁ—«¡… €Ì— ’«·Õ ›Ì " + prayer;
                return false;
            }

            if (count > ayahs.Count - minimumAyahs[i + 1])
            {
                error = "«·¬Ì«  «·„ »ﬁÌ… √ﬁ· „‰ „Ã„Ê⁄ —ﬂ⁄«  «·ﬁ—«¡….";
                return false;
            }

            minimumAyahs[i] = count + minimumAyahs[i + 1];
        }

        // ==========================================
        // Verify Quran sequence
        // ==========================================

        for (int i = 1; i < ayahs.Count; i++)
        {
            var previous = ayahs[i - 1];
            var current = ayahs[i];

            bool contiguous =
                (
                    previous.surah == current.surah &&
                    current.ayah == previous.ayah + 1
                )
                ||
                (
                    current.surah == previous.surah + 1 &&
                    previous.ayah ==
                        snapshot.SurahAyahCounts[previous.surah] &&
                    current.ayah == 1
                );

            if (!contiguous)
            {
                error =
                    " ÊÃœ ›ÃÊ… ›Ì  — Ì» ¬Ì«  «·ﬁ—¬‰.";

                return false;
            }
        }

        // ==========================================
        // Count words and assign page numbers
        // ==========================================

        int[] words = new int[ayahs.Count];

        int[] suffixWords =
            new int[ayahs.Count + 1];

        int[] pageNumbers =
            usePageCap
                ? new int[ayahs.Count]
                : null;

        for (int i = ayahs.Count - 1; i >= 0; i--)
        {
            words[i] =
                CountWords(ayahs[i].plainText);

            suffixWords[i] =
                suffixWords[i + 1] + words[i];

            if (usePageCap)
            {
                pageNumbers[i] = ayahs[i].page;

                // This field comes from the existing Quran SQLite DB.
                if (pageNumbers[i] < 1 || pageNumbers[i] > 604 ||
                    (i < ayahs.Count - 1 &&
                     pageNumbers[i] > pageNumbers[i + 1]))
                {
                    error = "»Ì«‰«  ’›Õ«  «·„’Õ› €Ì— ’«·Õ… √Ê €Ì— „— »….";
                    result.Clear();
                    return false;
                }
            }
        }

        int[] pageEnds = usePageCap ? BuildPageEnds(pageNumbers, config.lightFardPages) : null;
        bool[][] feasibleStarts = usePageCap
            ? BuildFeasibleStarts(slots, minimumAyahs, pageEnds)
            : null;
        if (usePageCap && !feasibleStarts[0][0])
        {
            error = "·« Ì„ﬂ‰  Ê“Ì⁄ «·¬Ì«  ÷„‰ ”ﬁ› ’›Õ«  «·›—«∆÷ Ê⁄œœ —ﬂ⁄«  «·ﬁ—«¡….";
            return false;
        }

        int[] futureFard = new int[slots.Count + 1];
        float[] futureNightWeight = new float[slots.Count + 1];
        if (usePageCap)
        {
            for (int i = slots.Count - 1; i >= 0; i--)
            {
                bool fard = IsFard(slots[i].prayerName);
                futureFard[i] = futureFard[i + 1] + (fard ? 1 : 0);
                futureNightWeight[i] = futureNightWeight[i + 1] +
                    (fard ? 0f : GetPrayerWeight(slots[i].prayerName, false));
            }
        }

        // ==========================================
        // Distribution weights
        // ==========================================

        float[] weights =
            new float[slots.Count];

        float totalWeight = 0f;

        for (int i = 0; i < slots.Count; i++)
        {
            weights[i] = GetPrayerWeight(
                slots[i].prayerName,
                usePageCap
            );

            totalWeight += weights[i];
        }

        // ==========================================
        // Distribute ayahs
        // ==========================================

        int cursor = 0;

        for (int i = 0; i < slots.Count; i++)
        {
            int firstAllowed = cursor + minimumAyahs[i] - minimumAyahs[i + 1] - 1;
            int lastAllowed = ayahs.Count - minimumAyahs[i + 1] - 1;
            int last = cursor;

            if (usePageCap && IsFard(slots[i].prayerName))
            {
                lastAllowed = Mathf.Min(lastAllowed, pageEnds[cursor] - 1);
                last = lastAllowed;
            }
            else if (i == slots.Count - 1)
            {
                last = ayahs.Count - 1;
            }
            else if (usePageCap)
            {
                // Reserve an estimated portion for future light Fard
                // prayers, and share the rest among night prayers.
                // Night weights remain heuristic, not recitation-time
                // guarantees.
                float wordsPerPage = (float)suffixWords[0] /
                    Mathf.Max(1, pageNumbers[ayahs.Count - 1] - pageNumbers[0] + 1);
                float reservedWords = futureFard[i + 1] *
                    config.lightFardPages * wordsPerPage;
                float nightlyPool = Mathf.Max(1f,
                    suffixWords[cursor] - reservedWords);
                float nightTotal = futureNightWeight[i];
                float target = nightlyPool * (weights[i] /
                    Mathf.Max(0.001f, nightTotal));
                int accumulated = 0;
                while (last < lastAllowed)
                {
                    accumulated += words[last];
                    if (accumulated >= target)
                        break;
                    last++;
                }
            }
            else
            {
                // Preserve the original balanced weighted logic when
                // the light-reading restriction is switched OFF.
                float target = suffixWords[cursor] *
                    (weights[i] / totalWeight);
                int accumulated = 0;
                while (last < lastAllowed)
                {
                    accumulated += words[last];
                    if (accumulated >= target)
                        break;
                    last++;
                }

                if (last > cursor)
                {
                    int earlier = accumulated - words[last];
                    if (Mathf.Abs(earlier - target) <
                        Mathf.Abs(accumulated - target))
                        last--;
                }
            }

            last = Mathf.Clamp(last, firstAllowed, lastAllowed);
            if (usePageCap)
            {
                last = FindFeasibleEnd(last + 1, firstAllowed + 1, lastAllowed + 1,
                    feasibleStarts[i + 1]) - 1;
            }

            // ======================================
            // Create reading assignment
            // ======================================

            KhatmahAssignedReading assignment =
                new KhatmahAssignedReading
                {
                    khatmahNumber =
                        config.khatmahNumber,

                    sequenceNumber = i + 1,
                    slot = slots[i]
                };

            KhatmahAyahRange currentRange = null;

            for (int j = cursor; j <= last; j++)
            {
                var ayah = ayahs[j];

                assignment.estimatedWordCount += words[j];
                assignment.AyahWordCounts.Add(words[j]);

                if (
                    currentRange != null &&
                    currentRange.surahNumber == ayah.surah &&
                    currentRange.endAyah + 1 ==
                        ayah.ayah
                )
                {
                    currentRange.endAyah = ayah.ayah;
                }
                else
                {
                    currentRange =
                        new KhatmahAyahRange
                        {
                            surahNumber = ayah.surah,
                            startAyah = ayah.ayah,
                            endAyah = ayah.ayah
                        };

                    assignment.ranges.Add(
                        currentRange
                    );
                }
            }

            result.Add(assignment);

            cursor = last + 1;

            totalWeight -= weights[i];
        }

        // ==========================================
        // Final verification
        // ==========================================

        if (cursor != ayahs.Count)
        {
            error = "·„ Ìﬂ „·  Ê“Ì⁄ «·¬Ì« .";

            result.Clear();
            return false;
        }

        Debug.Log(
            "[Khatmah] Distribution generated. " +
            "Khatmah=" + config.khatmahNumber +
            " | Slots=" + result.Count +
            " | Ayahs=" + ayahs.Count
        );

        return true;
    }
}
