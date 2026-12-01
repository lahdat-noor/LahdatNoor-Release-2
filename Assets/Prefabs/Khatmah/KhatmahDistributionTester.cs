
using System;
using System.Collections.Generic;
using UnityEngine;

public class KhatmahDistributionTester : MonoBehaviour
{
    [SerializeField] private DatabaseManager databaseManager;
    private static readonly Dictionary<string, int> DefaultRakahCounts =
        new Dictionary<string, int> { { "Taraweeh", 10 }, { "Qiyam", 10 } };

    [ContextMenu("Test Khatmah Distribution")]
    public void TestDistribution()
    {
        if (databaseManager == null)
        {
            databaseManager = FindObjectOfType<DatabaseManager>();
        }

        if (databaseManager == null || !databaseManager.IsReady)
        {
            Debug.LogError(
                "[Khatmah Test] Quran database is not ready. " +
                "Enter Play Mode and run again."
            );
            return;
        }

        // Test date only. NOT an official Ramadan date.
        DateTime testRamadanStart = new DateTime(2027, 2, 8);

        RunOriginalTests(testRamadanStart);
        RunNewTests(testRamadanStart);
        TestCompletionPrayer(testRamadanStart, 28, "Qiyam", 2, "Isha", "Qiyam");
        TestCompletionPrayer(testRamadanStart, 28, "Taraweeh", 2, "Isha", "Taraweeh");
        TestCompletionPrayer(testRamadanStart, 28, "Qiyam", 2, "Qiyam", "Taraweeh");
        TestCompletionPrayer(testRamadanStart, 29, "Isha", 2, "Fajr", "Dhuhr", "Asr", "Maghrib", "Isha");
    }

    private void TestCompletionPrayer(
        DateTime startDate, int expectedDay, string expectedPrayer, int expectedRakah,
        params string[] prayers)
    {
        var config = CreateConfig(false, 2, prayers);
        config.startDay = 23;
        var counts = new Dictionary<string, int> { { "Taraweeh", 2 }, { "Qiyam", 2 } };

        bool distributed = KhatmahQuranDistributionEngine.TryBuildDistribution(
            databaseManager, config, 29, startDate, counts, out var readings, out var error);
        if (!distributed || !KhatmahRakahDistributionEngine.TryDistribute(
            readings, counts, out var rakahs, out error))
        {
            Report("Completion for " + string.Join(" + ", prayers) + ": " + error, false);
            return;
        }

        var last = rakahs[rakahs.Count - 1];
        var range = last.ranges[last.ranges.Count - 1];
        bool passed = last.slot.day == expectedDay &&
            last.slot.prayerName == expectedPrayer &&
            last.rakahNumber == expectedRakah &&
            range.surahNumber == 114 &&
            range.endAyah == databaseManager.GetAyahCount(114) &&
            ValidateReadingSequence(readings, config);

        Report(
            $"Completion for {string.Join(" + ", prayers)}: day {last.slot.day}, " +
            $"{last.slot.prayerName}, rakah {last.rakahNumber}, {range.surahNumber}:{range.endAyah}",
            passed);
    }

    private KhatmahDistributionConfig CreateConfig(
        bool lightFard,
        int pages,
        params string[] prayers)
    {
        return new KhatmahDistributionConfig
        {
            khatmahNumber = 1,
            startDay = 1,
            endDay = 29,
            startSurahNumber = 2,
            startSurahName = "«·»ﬁ—…",
            startAyahNumber = 1,
            lightFardReadingEnabled = lightFard,
            lightFardPages = pages,
            selectedPrayers = new List<string>(prayers)
        };
    }

    private void RunOriginalTests(DateTime startDate)
    {
        KhatmahDistributionConfig config = CreateConfig(
            true, 2,
            "Fajr", "Isha", "Taraweeh", "Qiyam"
        );

        config.includeFirstTaraweeh = true;

        List<KhatmahReadingSlot> slots =
            KhatmahDistributionEngine.BuildReadingSlots(
                config, 29, startDate
            );

        Report(
            "First Taraweeh in Shaaban",
            slots.Exists(s =>
                s.isPreRamadanNight &&
                s.prayerName == "Taraweeh" &&
                s.gregorianDate == startDate.AddDays(-1))
        );

        Report(
            "Day 1 includes night 2 Taraweeh",
            slots.Exists(s =>
                s.day == 1 &&
                s.prayerName == "Taraweeh")
        );

        Report(
            "Qiyam begins on day 20 evening",
            slots.Exists(s =>
                s.day == 20 &&
                s.prayerName == "Qiyam") &&
            !slots.Exists(s =>
                s.day < 20 &&
                s.prayerName == "Qiyam")
        );

        Report(
            "No unconfirmed night 30",
            !slots.Exists(s =>
                s.day == 29 &&
                (s.prayerName == "Taraweeh" ||
                 s.prayerName == "Qiyam"))
        );

        List<KhatmahAssignedReading> readings;
        string error;

        bool generated =
            KhatmahQuranDistributionEngine.TryBuildDistribution(
                databaseManager, config, 29, startDate, DefaultRakahCounts,
                out readings, out error
            );

        if (!generated)
        {
            Debug.LogError(
                "[Khatmah Test] Original scenario generation failed: " +
                error
            );

            Report("All Quran ayahs in correct order", false);
            Report("Fard readings use first two Rakahs", false);
            return;
        }

        List<KhatmahRakahAssignment> rakahs;

        bool rakahGenerated =
            KhatmahRakahDistributionEngine.TryDistribute(
                readings,
                DefaultRakahCounts,
                out rakahs,
                out error
            );

        if (!rakahGenerated)
        {
            Debug.LogError(
                "[Khatmah Test] Rakah distribution failed: " +
                error
            );

            Report("All Quran ayahs in correct order", false);
            Report("Fard readings use first two Rakahs", false);
            return;
        }

        Report(
            "All Quran ayahs in correct order",
            ValidateRakahSequence(rakahs, config)
        );

        bool validFardRakahs = true;

        foreach (var rakah in rakahs)
        {
            if (IsFard(rakah.slot.prayerName) &&
                rakah.rakahNumber > 2)
            {
                validFardRakahs = false;
                break;
            }
        }

        Report(
            "Fard readings use first two Rakahs",
            validFardRakahs
        );

        Debug.Log(
            "[Khatmah Test] Original scenario: " +
            readings.Count + " slots, " +
            rakahs.Count + " rakah assignments."
        );
    }

    private void RunNewTests(DateTime startDate)
    {
        // TEST 7: Fajr only, 2 pages.
        var impossible = CreateConfig(
            true, 2, "Fajr"
        );

        List<KhatmahAssignedReading> impossibleReadings;
        string impossibleError;

        bool impossibleSuccess =
            KhatmahQuranDistributionEngine.TryBuildDistribution(
                databaseManager,
                impossible,
                29,
                startDate,
                DefaultRakahCounts,
                out impossibleReadings,
                out impossibleError
            );

        Report(
            "Fajr only + 2 pages must be rejected",
            !impossibleSuccess
        );

        Debug.Log(
            "[Khatmah Test] Fajr-only rejection reason: " +
            impossibleError
        );

        // TEST 8: Fajr, Taraweeh and Qiyam.
        var mixed = CreateConfig(
            false, 2,
            "Fajr", "Taraweeh", "Qiyam"
        );

        List<KhatmahAssignedReading> mixedReadings;
        string mixedError;

        bool mixedSuccess =
            KhatmahQuranDistributionEngine.TryBuildDistribution(
                databaseManager,
                mixed,
                29,
                startDate,
                DefaultRakahCounts,
                out mixedReadings,
                out mixedError
            );

        Report(
            "Mixed prayers distribution generated",
            mixedSuccess &&
            mixedReadings != null &&
            mixedReadings.Count > 0
        );

        Report(
            "Mixed prayers Quran sequence",
            mixedSuccess &&
            ValidateReadingSequence(mixedReadings, mixed)
        );

        // TEST 10: Every Fard reading respects page cap
        // in a configuration including night prayers.
        var cappedMixed = CreateConfig(
            true, 2,
            "Fajr", "Taraweeh", "Qiyam"
        );

        List<KhatmahAssignedReading> cappedReadings;
        string cappedError;

        bool cappedSuccess =
            KhatmahQuranDistributionEngine.TryBuildDistribution(
                databaseManager,
                cappedMixed,
                29,
                startDate,
                DefaultRakahCounts,
                out cappedReadings,
                out cappedError
            );

        bool pageCapsCorrect =
            cappedSuccess &&
            cappedReadings != null &&
            cappedReadings.Count > 0;

        if (pageCapsCorrect)
        {
            foreach (var reading in cappedReadings)
            {
                if (!IsFard(reading.slot.prayerName))
                    continue;

                int minPage = int.MaxValue;
                int maxPage = 0;

                foreach (var range in reading.ranges)
                {
                    for (int ayah = range.startAyah;
                         ayah <= range.endAyah;
                         ayah++)
                    {
                        int page = GetAyahPage(
                            range.surahNumber, ayah
                        );

                        minPage = Math.Min(minPage, page);
                        maxPage = Math.Max(maxPage, page);
                    }
                }

                if (maxPage - minPage + 1 >
                    cappedMixed.lightFardPages)
                {
                    pageCapsCorrect = false;
                    break;
                }
            }
        }

        Report(
            "Fard page limit respected",
            pageCapsCorrect
        );

        Debug.Log(
            "[Khatmah Test] Capped mixed scenario: " +
            (cappedSuccess ? "Generated" : "Rejected") +
            " | Reason: " + cappedError
        );
    }

    private int GetAyahPage(int surah, int ayah)
    {
        List<DatabaseManager.QuranAyahRecord> all =
            databaseManager.GetAllAyahs();

        foreach (var record in all)
        {
            if (record.surah == surah &&
                record.ayah == ayah)
            {
                return record.page;
            }
        }

        return -1;
    }

    private bool ValidateReadingSequence(
        List<KhatmahAssignedReading> readings,
        KhatmahDistributionConfig config)
    {
        List<string> actual = new List<string>();

        foreach (var reading in readings)
        {
            foreach (var range in reading.ranges)
            {
                for (int ayah = range.startAyah;
                     ayah <= range.endAyah;
                     ayah++)
                {
                    actual.Add(
                        range.surahNumber + ":" + ayah
                    );
                }
            }
        }

        return CompareWithExpected(actual, config);
    }

    private bool ValidateRakahSequence(
        List<KhatmahRakahAssignment> rakahs,
        KhatmahDistributionConfig config)
    {
        List<string> actual = new List<string>();

        foreach (var rakah in rakahs)
        {
            foreach (var range in rakah.ranges)
            {
                for (int ayah = range.startAyah;
                     ayah <= range.endAyah;
                     ayah++)
                {
                    actual.Add(
                        range.surahNumber + ":" + ayah
                    );
                }
            }
        }

        return CompareWithExpected(actual, config);
    }

    private bool CompareWithExpected(
        List<string> actual,
        KhatmahDistributionConfig config)
    {
        List<string> expected = new List<string>();
        bool reachedStart = false;

        foreach (var ayah in databaseManager.GetAllAyahs())
        {
            if (ayah.surah == config.startSurahNumber &&
                ayah.ayah == config.startAyahNumber)
            {
                reachedStart = true;
            }

            if (reachedStart)
            {
                expected.Add(ayah.surah + ":" + ayah.ayah);
            }
        }

        if (expected.Count != actual.Count)
            return false;

        for (int i = 0; i < expected.Count; i++)
        {
            if (expected[i] != actual[i])
                return false;
        }

        return true;
    }

    private bool IsFard(string prayer)
    {
        return prayer == "Fajr" ||
               prayer == "Dhuhr" ||
               prayer == "Asr" ||
               prayer == "Maghrib" ||
               prayer == "Isha";
    }

    private void Report(string testName, bool passed)
    {
        if (passed)
        {
            Debug.Log(
                "[Khatmah Test] PASS - " + testName
            );
        }
        else
        {
            Debug.LogError(
                "[Khatmah Test] FAIL - " + testName
            );
        }
    }

    [ContextMenu("Test Light Fard Rakah Distribution")]
    public void TestLightFardRakahDistribution()
    {
        if (databaseManager == null || !databaseManager.IsReady)
        {
            Debug.LogError("[Khatmah Test] Database not ready.");
            return;
        }

        var config = new KhatmahDistributionConfig
        {
            khatmahNumber = 1,
            startDay = 1,
            endDay = 29,
            startSurahNumber = 2,
            startSurahName = "«·»ﬁ—…",
            startAyahNumber = 1,
            lightFardReadingEnabled = true,
            lightFardPages = 2,
            selectedPrayers = new List<string>
        {
            "Fajr", "Taraweeh", "Qiyam"
        }
        };

        List<KhatmahAssignedReading> readings;
        string error;

        bool generated =
            KhatmahQuranDistributionEngine.TryBuildDistribution(
                databaseManager,
                config,
                29,
                new DateTime(2027, 2, 8),
                DefaultRakahCounts,
                out readings,
                out error
            );

        if (!generated)
        {
            Debug.LogError("[Khatmah Test] Distribution failed: " + error);
            return;
        }

        List<KhatmahRakahAssignment> rakahs;

        bool success =
            KhatmahRakahDistributionEngine.TryDistribute(
                readings,
                DefaultRakahCounts,
                out rakahs,
                out error
            );

        if (!success)
        {
            Debug.LogError("[Khatmah Test] Rakah distribution failed: " + error);
            return;
        }

        bool validSequence = ValidateRakahSequence(rakahs, config);

        bool validFard = true;

        foreach (var rakah in rakahs)
        {
            if (rakah.slot.prayerName == "Fajr" &&
                (rakah.rakahNumber < 1 || rakah.rakahNumber > 2))
            {
                validFard = false;
                break;
            }
        }

        Report("Light Fard Rakah Quran sequence", validSequence);
        Report("Light Fard first two Rakahs", validFard);

        Debug.Log(
            "[Khatmah Test] Light Fard Rakahs: " +
            rakahs.Count
        );
    }


}
