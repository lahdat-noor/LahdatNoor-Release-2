using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

internal sealed partial class CompletionMatrix
{
    private static readonly string[] Prayers = { "Fajr", "Dhuhr", "Asr", "Maghrib", "Isha", "Taraweeh", "Qiyam" };
    private static readonly DateTime RamadanStart = new UmAlQuraCalendar().ToDateTime(1448, 9, 1, 0, 0, 0, 0);
    private readonly DatabaseManager database;
    private readonly List<DatabaseManager.QuranAyahRecord> ayahs;
    private readonly KhatmahScheduleSaveManager saveManager = new KhatmahScheduleSaveManager();
    private readonly Dictionary<string, int> totals = new Dictionary<string, int>();
    private readonly Dictionary<string, int> groups = new Dictionary<string, int>();
    private readonly Dictionary<string, int> failures = new Dictionary<string, int>();
    private readonly TextWriter results;
    private readonly string batch;
    private bool IsExhaustive => batch == "Days" || batch.StartsWith("Start", StringComparison.Ordinal);
    private bool IsRobustness => batch == "Robustness" || batch == "HeavyDb";

    private CompletionMatrix(string dbPath, TextWriter results, string batch)
    {
        this.batch = batch;
        database = QuranDatabaseFixture.Open(dbPath);
        ayahs = database.GetAllAyahs();
        this.results = results;
        typeof(KhatmahScheduleSaveManager).GetField("quranDatabase", BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(saveManager, database);
    }

    public static int Main(string[] args)
    {
        using (var writer = new StreamWriter(Path.Combine(args[1], "results.csv"), false, new UTF8Encoding(true)))
        {
            writer.WriteLine("group,status,prayers,month_days,start_day,end_day,start_ayah,taraweeh_tasleems,qiyam_tasleems,light_fard_pages,ayahs,min_ayahs,completion,reason,engine_message,fingerprint,elapsed_ms");
            var matrix = new CompletionMatrix(args[0], writer, args.Length > 2 ? args[2] : "Regression");
            if (matrix.batch == "Days")
                matrix.RunAllDays();
            else if (matrix.batch == "Preview")
                matrix.TestFirstTaraweehAndCompletion();
            else if (matrix.IsExhaustive)
                matrix.RunAllStartingAyahs();
            else if (matrix.IsRobustness)
                matrix.RunRobustness();
            else
                matrix.Run();
            foreach (var pair in matrix.groups)
                Console.WriteLine(pair.Key + ": " + pair.Value);
            foreach (var pair in matrix.totals)
                Console.WriteLine(pair.Key + ": " + pair.Value);
            foreach (var pair in matrix.failures)
                Console.WriteLine(pair.Key + ": " + pair.Value);
            Console.WriteLine("Total: " + matrix.totals.Values.Sum());
            Console.WriteLine("CSV: " + Path.Combine(args[1], "results.csv"));
            return matrix.totals.ContainsKey("assertion_failed") || matrix.totals.ContainsKey("feasible_rejected") ? 1 : 0;
        }
    }

    private void RunAllDays()
    {
        var prayerSets = new[]
        {
            new[] { "Qiyam" },
            new[] { "Taraweeh" },
            Prayers.Take(5).ToArray(),
            new[] { "Isha", "Qiyam" }
        };

        foreach (int monthDays in new[] { 29, 30 })
        foreach (var prayers in prayerSets)
        for (int first = 1; first <= monthDays; first++)
        for (int last = 1; last <= monthDays; last++)
            RunCase("days_" + monthDays, Config(first, last, prayers), monthDays, 5, 5);
    }

    private void RunAllStartingAyahs()
    {
        KhatmahDistributionConfig config;
        int monthDays;
        switch (batch)
        {
            case "StartQiyam":
                config = Config(20, 26, "Qiyam");
                monthDays = 29;
                break;
            case "StartTaraweeh":
                config = Config(1, 27, "Taraweeh");
                monthDays = 30;
                break;
            case "StartFard":
                config = Config(23, 29, Prayers.Take(5).ToArray());
                monthDays = 29;
                break;
            case "StartMixed":
                config = Config(23, 29, "Isha", "Qiyam");
                config.lightFardReadingEnabled = true;
                config.lightFardPages = 1;
                monthDays = 30;
                break;
            default:
                throw new ArgumentException("Unknown test batch: " + batch);
        }

        // The picker disables Al-Fatihah and accepts each existing ayah in surahs 2–114.
        foreach (var ayah in ayahs.Where(ayah => ayah.surah >= 2 && ayah.surah <= 114))
        {
            config.startSurahNumber = ayah.surah;
            config.startAyahNumber = ayah.ayah;
            RunCase(batch, config, monthDays, 3, 5);
        }
    }

    private void Run()
    {
        for (int mask = 1; mask < (1 << Prayers.Length); mask++)
        {
            var prayers = Prayers.Where((name, index) => (mask & (1 << index)) != 0).ToArray();
            RunCase("combinations", Config(1, 29, prayers), 29, 5, 5);
        }

        for (int taraweeh = 1; taraweeh <= 20; taraweeh++)
        {
            RunCase("single_night_counts", Config(23, 29, "Taraweeh"), 29, taraweeh, 5);
            RunCase("single_night_counts", Config(22, 28, "Qiyam"), 29, 5, taraweeh);
            for (int qiyam = 1; qiyam <= 20; qiyam++)
                RunCase("paired_counts", Config(23, 29, "Taraweeh", "Qiyam"), 29, taraweeh, qiyam);
        }

        foreach (int monthDays in new[] { 29, 30 })
        {
            foreach (int start in new[] { 1, 2, 19, 20, 21, 22, 23 })
            foreach (int end in new[] { 25, 26, 27, 28, 29 })
            {
                RunCase("calendar", Config(start, end, "Isha", "Taraweeh", "Qiyam"), monthDays, 3, 7);
                RunCase("calendar", Config(start, end, "Qiyam"), monthDays, 3, 7);
            }

            foreach (bool allowNight30 in new[] { false, true })
            {
                var config = Config(1, 29, "Isha", "Taraweeh", "Qiyam");
                config.includeFirstTaraweeh = true;
                var raw = KhatmahDistributionEngine.BuildReadingSlots(config, monthDays, RamadanStart, allowNight30);
                bool night30 = monthDays == 30 && allowNight30;
                bool passed = raw[0].day == 0 && raw[0].isPreRamadanNight &&
                    raw[0].gregorianDate == RamadanStart.AddDays(-1) &&
                    raw.Find(slot => slot.prayerName == "Qiyam").day == 20 &&
                    raw.FindLast(slot => slot.prayerName == "Qiyam").day == (night30 ? 29 : 28) &&
                    raw.FindLast(slot => slot.prayerName == "Taraweeh").day == (night30 ? 29 : 28);
                Record("raw_calendar", passed ? "passed" : "assertion_failed",
                    monthDays: monthDays, reason: "allowNight30=" + allowNight30);
            }
        }

        foreach (string prayer in new[] { "Taraweeh", "Qiyam" })
        foreach (int changedCount in new[] { 4, 6 })
        {
            var card = Card(Config(23, 29, "Isha", "Taraweeh", "Qiyam"), 5, 5);
            string initial = RunCase("recalculation", card, 30);
            if (prayer == "Taraweeh")
                card.TaraweehReadingRakahs = changedCount * 2;
            else
                card.QiyamReadingRakahs = changedCount * 2;
            string changed = RunCase("recalculation", card, 30);
            card.TaraweehReadingRakahs = card.QiyamReadingRakahs = 10;
            RunCase("recalculation", card, 30, initial, changed);
        }

        foreach (var prayers in new[]
        {
            new[] { "Isha" }, new[] { "Qiyam" }, new[] { "Isha", "Taraweeh" },
            new[] { "Isha", "Qiyam" }, new[] { "Isha", "Taraweeh", "Qiyam" }
        })
        foreach (int cap in new[] { 0, 1, 2, 3, 4 })
        {
            bool qiyamOnly = prayers.Length == 1 && prayers[0] == "Qiyam";
            var config = qiyamOnly ? Config(22, 28, prayers) : Config(23, 29, prayers);
            config.lightFardReadingEnabled = cap > 0;
            config.lightFardPages = cap;
            RunCase("page_caps", config, 29, 3, 5);
            int needed = ExpectedSlots(config).Sum(slot => RakahCount(slot.prayerName, 3, 5));
            foreach (int offset in new[] { -1, 0, 1, 12 })
            {
                var start = ayahs[ayahs.Count - needed - offset];
                config.startSurahNumber = start.surah;
                config.startAyahNumber = start.ayah;
                RunCase("late_ayah", config, 29, 3, 5);
            }
        }

        RunCase("invalid_day_edges", Config(1, 19, "Qiyam"), 29, 5, 5);
        RunCase("invalid_day_edges", Config(24, 29, "Isha", "Qiyam"), 29, 5, 5);
        RunCase("invalid_day_edges", Config(19, 26, "Qiyam"), 30, 5, 5);
        RunCase("invalid_day_edges", Config(23, 30, "Isha", "Taraweeh"), 30, 5, 5);
        foreach (int monthDays in new[] { 29, 30 })
        {
            RunCase("general_day_25", Config(19, 25, "Isha"), monthDays, 5, 5);
            RunCase("general_day_25", Config(20, 25, "Isha"), monthDays, 5, 5);
        }
        TestConflicts();
        TestQiyamDays();
        TestFirstTaraweehAndCompletion();
    }

    private static KhatmahDistributionConfig Config(int start, int end, params string[] prayers) =>
        new KhatmahDistributionConfig { startDay = start, endDay = end, selectedPrayers = prayers.ToList() };

    private static KhatmahCardUI Card(KhatmahDistributionConfig config, int taraweeh, int qiyam) =>
        new KhatmahCardUI { Config = config, TaraweehReadingRakahs = taraweeh * 2, QiyamReadingRakahs = qiyam * 2 };

    private static int RakahCount(string prayer, int taraweeh, int qiyam) =>
        2 * (prayer == "Taraweeh" ? taraweeh : prayer == "Qiyam" ? qiyam : 1);

    // Calendar oracle for the production path, which uses allowNight30=false.
    private static List<KhatmahReadingSlot> ExpectedSlots(KhatmahDistributionConfig config)
    {
        var slots = new List<KhatmahReadingSlot>();
        if (config.includeFirstTaraweeh && config.startDay == 1 && config.selectedPrayers.Contains("Taraweeh"))
            slots.Add(new KhatmahReadingSlot(0, "Taraweeh", RamadanStart.AddDays(-1), true));
        for (int day = config.startDay; day <= config.endDay; day++)
        foreach (string prayer in Prayers.Where(config.selectedPrayers.Contains))
        {
            if (prayer == "Taraweeh" && day >= 29 || prayer == "Qiyam" && (day < 20 || day >= 29))
                continue;
            slots.Add(new KhatmahReadingSlot(day, prayer, RamadanStart.AddDays(day - 1), false));
        }
        return slots;
    }

    private string RunCase(string group, KhatmahDistributionConfig config, int monthDays, int t, int q) =>
        RunCase(group, Card(config, t, q), monthDays);

    private string RunCase(string group, KhatmahCardUI card, int monthDays, string restore = null, string changed = null)
    {
        var stopwatch = Stopwatch.StartNew();
        card.MonthDays = monthDays;
        var config = card.Config;
        int t = card.TaraweehReadingRakahs / 2;
        int q = card.QiyamReadingRakahs / 2;
        int start = ayahs.FindIndex(ayah => ayah.surah == config.startSurahNumber && ayah.ayah == config.startAyahNumber);
        int length = ayahs.Count - start;
        bool qiyamOnly = config.selectedPrayers.SequenceEqual(new[] { "Qiyam" });
        string dateError = ExpectedDateError(config, qiyamOnly, monthDays);
        bool datesValid = dateError == null;
        var expected = datesValid ? ExpectedSlots(config) : new List<KhatmahReadingSlot>();
        int minimum = expected.Sum(slot => RakahCount(slot.prayerName, t, q));
        bool knownToCard = config.startAyahNumber == 1 && config.startSurahNumber <= 2;
        int? pageForValidator = IsRobustness && !knownToCard ? (int?)null : ayahs[start].page;
        var validator = KhatmahFeasibilityValidator.Check(config, monthDays, pageForValidator);
        string policy = !datesValid ? "date_rules" :
            config.lightFardReadingEnabled && expected.All(slot => IsNight(slot.prayerName)) ? "light_fard_without_fard" : null;
        var counts = new Dictionary<string, int> { { "Taraweeh", t * 2 }, { "Qiyam", q * 2 } };
        bool quranOk = KhatmahQuranDistributionEngine.TryBuildDistribution(
            database, config, monthDays, RamadanStart, counts, out var readings, out string error);
        List<KhatmahRakahAssignment> rakahs = null;
        bool rakahOk = quranOk && KhatmahRakahDistributionEngine.TryDistribute(readings, counts, out rakahs, out error);

        string completion = expected.Count == 0 ? "" :
            expected.Last().day + ":" + expected.Last().prayerName + ":" + RakahCount(expected.Last().prayerName, t, q);
        bool feasible = policy == null && HasFeasiblePartition(expected, config, start, t, q);
        string status, reason, fingerprint = "";
        if (datesValid && (validator.totalSlots != expected.Count ||
            !SameSlots(KhatmahDistributionEngine.BuildKhatmahReadingSlots(config, monthDays, RamadanStart), expected)))
        {
            status = "assertion_failed";
            reason = "schedule_or_validator_mismatch";
        }
        else if (policy != null)
        {
            bool rejectedCorrectly = !validator.CanProceedToDistribution && (datesValid || !quranOk);
            if (batch == "Days" && !datesValid)
            {
                string message = qiyamOnly ? "اختر سبع ليال متاحة على الأقل للقيام." :
                    "المدة لا تقل عن 7 أيام ويكون الإتمام بين 25 و29 رمضان.";
                rejectedCorrectly &= validator.message == message && error == message;
            }
            status = rejectedCorrectly ?
                "expected_rejection" : "assertion_failed";
            reason = batch == "Days" ? dateError : policy;
            if (!validator.CanProceedToDistribution) error = validator.message;
        }
        else if (!rakahOk || !validator.CanProceedToDistribution)
        {
            status = feasible ? "feasible_rejected" : "expected_rejection";
            string stage = !validator.CanProceedToDistribution ? "validator" : quranOk ? "rakah" : "quran";
            reason = length < minimum ? "insufficient_ayahs/" + stage :
                feasible ? "feasible_partition/" + stage : "page_cap_infeasible/" + stage;
            if (batch.StartsWith("Start", StringComparison.Ordinal) && length < minimum &&
                (stage != "quran" || error != "الآيات المتبقية أقل من مجموع ركعات القراءة."))
                status = "assertion_failed";
            if (!validator.CanProceedToDistribution) error = validator.message;
            else if (quranOk)
            {
                foreach (var reading in readings)
                {
                    int assigned = reading.ranges.Sum(range => range.endAyah - range.startAyah + 1);
                    int required = RakahCount(reading.slot.prayerName, t, q);
                    if (assigned >= required)
                        continue;
                    error += $" [day={reading.slot.day}, assigned={assigned}, required={required}]";
                    break;
                }
            }
        }
        else
        {
            reason = feasible ? VerifyPlan(expected, rakahs, start, t, q, config, readings) : "oracle_infeasible";
            if (reason == null && !IsExhaustive)
            {
                fingerprint = Fingerprint(rakahs);
                if (restore != null && (restore == "" || restore != fingerprint || changed == "" || changed == fingerprint))
                    reason = "recalculation_mismatch";
                else
                    reason = VerifyBatch(card, monthDays, expected, fingerprint);
            }
            status = reason == null ? "passed" : "assertion_failed";
        }

        if (IsRobustness && (status == "passed" || status == "expected_rejection"))
        {
            string flowError = VerifyPreflight(card, status == "passed", error);
            if (flowError != null)
            {
                status = "assertion_failed";
                reason = flowError;
            }
        }

        Record(group, status, string.Join("+", config.selectedPrayers), monthDays, config.startDay,
            config.endDay, config.startSurahNumber + ":" + config.startAyahNumber, t, q,
            config.lightFardReadingEnabled ? config.lightFardPages : 0, length, minimum,
            completion, reason, error, fingerprint, stopwatch.ElapsedMilliseconds);
        return status == "passed" ? fingerprint : "";
    }

    private static string ExpectedDateError(KhatmahDistributionConfig config, bool qiyamOnly, int monthDays)
    {
        if (monthDays < 29 || monthDays > 30 || config.startDay < 1 || config.startDay > 29 ||
            config.endDay < 1 || config.endDay > 29)
            return "date_outside_supported_days";
        if (config.startDay > config.endDay)
            return "start_after_end";
        if (qiyamOnly)
            return config.startDay < 20 || config.endDay > 28 || config.endDay - config.startDay + 1 < 7
                ? "under_seven_qiyam_nights" : null;
        if (config.endDay < 25)
            return "end_before_25";
        return config.endDay - config.startDay + 1 < 7 ? "under_seven_days" : null;
    }

    private static bool IsNight(string prayer) => prayer == "Taraweeh" || prayer == "Qiyam";

    private static string SlotKey(KhatmahReadingSlot slot) =>
        slot.day + ":" + slot.prayerName + ":" + slot.gregorianDate.Ticks + ":" + slot.isPreRamadanNight;

    private static bool SameSlots(IEnumerable<KhatmahReadingSlot> left, IEnumerable<KhatmahReadingSlot> right) =>
        left.Select(SlotKey).SequenceEqual(right.Select(SlotKey));

    // A reachable boundary i can move to every end in [i + rakahs, pageLimitEnd].
    // Difference arrays union those intervals without enumerating every partition.
    private bool HasFeasiblePartition(List<KhatmahReadingSlot> slots, KhatmahDistributionConfig config, int start, int t, int q)
    {
        int n = ayahs.Count - start;
        if (n < slots.Sum(slot => RakahCount(slot.prayerName, t, q)))
            return false;
        if (!config.lightFardReadingEnabled)
            return true;

        var pageEnds = new int[n];
        int end = 0;
        for (int i = 0; i < n; i++)
        {
            while (end < n && ayahs[start + end].page - ayahs[start + i].page < config.lightFardPages)
                end++;
            pageEnds[i] = end;
        }

        var reachable = new bool[n + 1];
        reachable[0] = true;
        foreach (var slot in slots)
        {
            int minimum = RakahCount(slot.prayerName, t, q);
            var offsets = new int[n + 2];
            for (int i = 0; i <= n - minimum; i++)
            {
                if (!reachable[i])
                    continue;
                int limit = IsNight(slot.prayerName) ? n : pageEnds[i];
                if (i + minimum > limit)
                    continue;
                offsets[i + minimum]++;
                offsets[limit + 1]--;
            }
            int coverage = 0;
            for (int i = 0; i <= n; i++)
            {
                coverage += offsets[i];
                reachable[i] = coverage > 0;
            }
        }
        return reachable[n];
    }

    private string VerifyPlan(List<KhatmahReadingSlot> expected, List<KhatmahRakahAssignment> rakahs,
        int cursor, int t, int q, KhatmahDistributionConfig config, List<KhatmahAssignedReading> readings = null)
    {
        if (readings != null && readings.Count != expected.Count)
            return "prayer_reading_count";

        int index = 0;
        for (int prayer = 0; prayer < expected.Count; prayer++)
        {
            var slot = expected[prayer];
            int first = cursor;
            int count = RakahCount(slot.prayerName, t, q);
            for (int number = 1; number <= count; number++)
            {
                if (index >= rakahs.Count)
                    return "missing_rakah";
                var rakah = rakahs[index++];
                if (SlotKey(rakah.slot) != SlotKey(slot) || rakah.rakahNumber != number || rakah.ranges.Count == 0)
                    return "wrong_slot_or_rakah";
                foreach (var range in rakah.ranges)
                {
                    if (range.startAyah > range.endAyah)
                        return "empty_range";
                    for (int ayah = range.startAyah; ayah <= range.endAyah; ayah++)
                    {
                        if (cursor >= ayahs.Count || ayahs[cursor].surah != range.surahNumber || ayahs[cursor].ayah != ayah)
                            return "ayah_gap_duplicate_or_order";
                        cursor++;
                    }
                }
            }
            // Given the global sequence, matching each prayer's inclusive
            // end also proves that the next prayer begins at the same ayah.
            if (readings != null)
            {
                var end = readings[prayer].ranges.Last();
                if (SlotKey(readings[prayer].slot) != SlotKey(slot) ||
                    ayahs[cursor - 1].surah != end.surahNumber || ayahs[cursor - 1].ayah != end.endAyah)
                    return "prayer_reading_changed";
            }
            if (config.lightFardReadingEnabled && !IsNight(slot.prayerName) &&
                ayahs[cursor - 1].page - ayahs[first].page + 1 > config.lightFardPages)
                return "fard_page_cap";
        }
        if (index != rakahs.Count || cursor != ayahs.Count)
            return "trailing_rakah_or_missing_ayah";
        var last = rakahs.Last().ranges.Last();
        return last.surahNumber == 114 && last.endAyah == 6 ? null : "last_ayah";
    }

    private static string Fingerprint(IEnumerable<KhatmahRakahAssignment> rakahs)
    {
        var data = string.Join(";", rakahs.Select(rakah => SlotKey(rakah.slot) + ":" + rakah.rakahNumber +
            ":" + string.Join(",", rakah.ranges.Select(range => $"{range.surahNumber}:{range.startAyah}-{range.endAyah}"))));
        using (var hash = SHA256.Create())
            return Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(data)));
    }

    private string VerifyBatch(KhatmahCardUI card, int monthDays, List<KhatmahReadingSlot> expected, string fingerprint)
    {
        if (!saveManager.TryPreparePlan(card, monthDays, RamadanStart, out var plan, out string error) ||
            !saveManager.TryBuildSaveBatch(plan, out var batch, out error))
            return "save_preparation: " + error;

        if (!batch.prayers.Select(prayer => $"{prayer.ramadanDay}:{prayer.prayerName}:{prayer.gregorianDate.Ticks}")
            .SequenceEqual(expected.Select(slot => $"{slot.day}:{slot.prayerName}:{slot.gregorianDate.Ticks}")))
            return "save_slot_mismatch";

        return Fingerprint(GetSavedRakahs(batch)) == fingerprint ? null : "save_rakah_mismatch";
    }

    private static IEnumerable<KhatmahRakahAssignment> GetSavedRakahs(KhatmahSaveBatch batch) =>
        batch.prayers.SelectMany(prayer => prayer.rakahs)
            .Select(rakah => new KhatmahRakahAssignment
            {
                slot = rakah.slot, rakahNumber = rakah.rakahNumber, ranges = rakah.ranges
            });

    private void TestQiyamDays()
    {
        foreach (int days in new[] { 29, 30 })
        {
            var config = Config(1, 29, "Qiyam");
            var limits = KhatmahDistributionEngine.GetDayLimits(config, days);
            KhatmahDistributionEngine.NormalizeDraftDays(config, days);
            Record("qiyam_day_controls", limits == (20, 26, 28, 7) &&
                config.startDay == 20 && config.endDay == 28 ? "passed" : "assertion_failed",
                "Qiyam", days, config.startDay, config.endDay, reason: "first_and_last_actual_days");

            config.startDay = config.endDay = 20;
            RunCase("qiyam_seven_nights", config, days, 5, 5);
            RunCase("qiyam_seven_nights", Config(20, 26, "Qiyam"), days, 5, 5);
            RunCase("qiyam_seven_nights", Config(22, 28, "Qiyam"), days, 5, 5);
            RunCase("qiyam_seven_nights", Config(20, 25, "Qiyam"), days, 5, 5);

            config.selectedPrayers.Add("Isha");
            KhatmahDistributionEngine.NormalizeDraftDays(config, days);
            limits = KhatmahDistributionEngine.GetDayLimits(config, days);
            Record("qiyam_day_controls", limits == (1, 25, 29, 7) &&
                config.startDay == 19 && config.endDay == 25 ? "passed" : "assertion_failed",
                "Qiyam+Isha", days, config.startDay, config.endDay, reason: "adding_prayer_restores_regular_limits");

            config.endDay = 29;
            config.selectedPrayers.Remove("Isha");
            KhatmahDistributionEngine.NormalizeDraftDays(config, days);
            Record("qiyam_day_controls", config.startDay == 20 && config.endDay == 28 ?
                "passed" : "assertion_failed", "Qiyam", days, config.startDay, config.endDay,
                reason: "removing_prayer_restores_qiyam_limits");

            RunCase("qiyam_single_night", Config(28, 28, "Qiyam"), days, 5, 5);
            RunCase("qiyam_single_night", Config(29, 29, "Qiyam"), days, 5, 5);

            var card = Card(Config(5, 29), 5, 5);
            card.MonthDays = days;
            card.Config.selectedPrayers.Add("Qiyam");
            card.ApplyDraftPeriodForTest();
            bool first = card.Config.startDay == 20 && card.Config.endDay == 28;
            card.Config.startDay = 22;
            var prospective = card.GetDistributionConfig();
            prospective.selectedPrayers.Add("Taraweeh");
            card.ApplyDraftPeriod(prospective, days);
            card.Config.selectedPrayers.Add("Taraweeh");
            card.ApplyDraftPeriodForTest();
            bool general = prospective.startDay == 5 && prospective.endDay == 29 &&
                card.Config.startDay == 5 && card.Config.endDay == 29;
            card.Config.selectedPrayers.Remove("Taraweeh");
            card.ApplyDraftPeriodForTest();
            bool qiyam = card.Config.startDay == 22 && card.Config.endDay == 28;
            Record("draft_period_memory", first && general && qiyam ? "passed" : "assertion_failed",
                "Qiyam+Taraweeh", days, reason: "restore_both_modes_and_prospective_conflict_dates");

            var shortDraft = Card(Config(20, 20, "Qiyam"), 5, 5);
            shortDraft.MonthDays = days;
            shortDraft.ApplyDraftPeriodForTest();
            Record("draft_period_memory", shortDraft.Config.startDay == 20 && shortDraft.Config.endDay == 26
                ? "passed" : "assertion_failed", "Qiyam", days, reason: "normalize_previous_single_night");
        }
    }

    private void TestConflicts()
    {
        var mixed = Card(Config(23, 29, "Isha", "Qiyam"), 5, 5);
        var trailing = Card(Config(29, 29, "Isha"), 5, 5);
        var overlapping = Card(Config(28, 29, "Isha"), 5, 5);
        var prospective = Card(Config(23, 29, "Qiyam"), 5, 5);
        var fixture = new ConflictFixture { MonthDays = 29, Cards = new[] { mixed, trailing } };
        AssertConflict(fixture, trailing, "Isha", true, "chronological_draft_keeps_day29");
        fixture.Cards = new[] { mixed, overlapping };
        AssertConflict(fixture, overlapping, "Isha", true, "day28_still_overlaps");
        fixture.Cards = new[] { prospective, trailing };
        AssertConflict(fixture, prospective, "Isha", true, "prospective_isha_has_day29");
        fixture.Cards = new[] { mixed, trailing };
        mixed.IsApproved = true;
        AssertConflict(fixture, trailing, "Isha", true, "saved_chronological_keeps_day29");
        mixed.UsesAutomaticCompletion = true;
        AssertConflict(fixture, trailing, "Isha", false, "saved_night_priority_frees_day29");
        var noQiyam = Card(Config(1, 19, "Isha"), 5, 5);
        fixture.Cards = new[] { noQiyam };
        AssertConflict(fixture, noQiyam, "Qiyam", true, "no_qiyam_slots_before_evening20");
    }

    private void TestFirstTaraweehAndCompletion()
    {
        var laterConfig = Config(8, 29, "Taraweeh");
        laterConfig.includeFirstTaraweeh = true;
        var laterCard = Card(laterConfig, 9, 5);
        var secondConfig = Config(1, 29, "Taraweeh");
        secondConfig.includeFirstTaraweeh = true;
        var secondCard = Card(secondConfig, 9, 5);
        var reservations = CreateFlow(30, laterCard, secondCard);
        bool onlyRamadanBlocked = reservations.IsFirstTaraweehAvailable(secondCard) &&
            reservations.IsPrayerUsedByAnotherKhatmah(secondCard, "Taraweeh");
        laterConfig.startDay = 1;
        bool reserved = !reservations.IsFirstTaraweehAvailable(secondCard);
        reservations.Cards = new[] { secondCard };
        bool released = reservations.IsFirstTaraweehAvailable(secondCard);

        Record("shaaban_reservation", onlyRamadanBlocked && reserved && released ? "passed" : "assertion_failed");
        var mixed = Config(1, 29, "Dhuhr", "Asr", "Taraweeh");
        foreach (bool include in new[] { false, true })
        {
            mixed.includeFirstTaraweeh = include;
            RunCase(include ? "first_taraweeh_on" : "first_taraweeh_off", mixed, 30, 9, 5);
            var card = Card(mixed, 9, 5);
            var flow = CreateFlow(30, card);
            flow.OpenPreview(new List<KhatmahCardUI> { card });
            var batch = flow.PreviewedBatch;
            var firstNightDate = RamadanStart.AddDays(-1);
            var calendar = new UmAlQuraCalendar();
            var firstRange = batch?.prayers.First().rakahs.First().ranges.First();
            bool prepared = batch != null && firstRange?.surahNumber == 2 && firstRange.startAyah == 1 &&
                batch.settings.includeFirstTaraweeh == include &&
                batch.prayers.Count(prayer => prayer.ramadanDay == 0) == (include ? 1 : 0) &&
                (!include || batch.prayers.Any(prayer => prayer.ramadanDay == 0 &&
                    prayer.prayerName == "Taraweeh" && prayer.targetHijriMonth == 8 &&
                    prayer.targetHijriDay == calendar.GetDayOfMonth(firstNightDate) &&
                    prayer.databaseDayDate == firstNightDate && prayer.tasleemCount == 9 &&
                    prayer.rakahs.Count == 18)) &&
                batch.prayers.Any(prayer => prayer.ramadanDay == 28 && prayer.prayerName == "Taraweeh" &&
                    prayer.databaseDayDate == RamadanStart.AddDays(27) && prayer.tasleemCount == 9 &&
                    prayer.rakahs.Count == 18) &&
                batch.prayers.Any(prayer => prayer.ramadanDay == 29 && prayer.prayerName == "Dhuhr" &&
                    prayer.databaseDayDate == RamadanStart.AddDays(28) && prayer.targetHijriDay == 29) &&
                !batch.prayers.Any(prayer => prayer.ramadanDay >= 29 && prayer.prayerName == "Taraweeh") &&
                batch.prayers.Last().ramadanDay == 29 && batch.prayers.Last().prayerName == "Asr" &&
                batch.prayers.Last().databaseDayDate == RamadanStart.AddDays(28) &&
                flow.PreviewSummary.Contains("آخر قراءة في صلاة العصر يوم ٢٩ رمضان.");
            Record("first_taraweeh_preview", prepared ? "passed" : "assertion_failed",
                reason: include ? "includes_day_zero" : "excludes_day_zero");
        }
        foreach (int monthDays in new[] { 29, 30 })
        foreach (bool mixedPlan in new[] { false, true })
        {
            var config = Config(20, 29, mixedPlan
                ? new[] { "Asr", "Taraweeh", "Qiyam" }
                : new[] { "Taraweeh", "Qiyam" });
            config.allowNight30 = monthDays == 30;
            var card = Card(config, 9, 6);
            var flow = CreateFlow(monthDays, card);
            flow.OpenPreview(new List<KhatmahCardUI> { card });
            var batch = flow.PreviewedBatch;
            string lastPrayer = monthDays == 30 || !mixedPlan ? "Qiyam" : "Asr";
            int lastDay = monthDays == 30 || mixedPlan ? 29 : 28;
            var lastRange = batch?.prayers.Last().rakahs.Last().ranges.Last();
            string expectedCompletion = monthDays == 30
                ? "آخر قراءة في قيام ليلة ٣٠، ضمن يوم ٢٩ رمضان."
                : mixedPlan ? "آخر قراءة في صلاة العصر يوم ٢٩ رمضان."
                : "آخر قراءة في قيام ليلة ٢٩، ضمن يوم ٢٨ رمضان.";
            bool correctNight = batch != null && lastRange?.surahNumber == 114 && lastRange.endAyah == 6 &&
                flow.PreviewSummary.Contains(expectedCompletion) &&
                batch.prayers.Count(p => p.ramadanDay == 29 &&
                    (p.prayerName == "Taraweeh" || p.prayerName == "Qiyam")) == (monthDays == 30 ? 2 : 0) &&
                batch.prayers.Last().prayerName == lastPrayer &&
                batch.prayers.Last().ramadanDay == lastDay &&
                batch.prayers.Last().databaseDayDate == RamadanStart.AddDays(lastDay - 1);
            Record("confirmed_night_30_preview", correctNight ? "passed" : "assertion_failed",
                reason: monthDays + "/" + mixedPlan);
        }
        var night = Config(22, 28, "Taraweeh", "Qiyam");
        RunCase("night_only_completion", night, 29, 9, 5);
        var nightCard = Card(night, 9, 5);
        var nightFlow = CreateFlow(29, nightCard);
        nightFlow.OpenPreview(new List<KhatmahCardUI> { nightCard });
        Record("night_preview", nightFlow.PreviewSummary?.Contains("قيام ليلة ٢٩، ضمن يوم ٢٨ رمضان") == true
            ? "passed" : "assertion_failed");
        bool correct = ConflictFixture.DescribeKhatmahCompletion(new KhatmahReadingSlot(29, "Asr")) ==
            "آخر قراءة في صلاة العصر يوم ٢٩ رمضان." &&
            ConflictFixture.DescribeKhatmahCompletion(new KhatmahReadingSlot(28, "Taraweeh")) ==
            "آخر قراءة في تراويح ليلة ٢٩، ضمن يوم ٢٨ رمضان.";
        Record("completion_preview_text", correct ? "passed" : "assertion_failed");
    }

    private void AssertConflict(ConflictFixture fixture, KhatmahCardUI card, string prayer, bool expected, string label) =>
        Record("conflict", fixture.IsPrayerUsedByAnotherKhatmah(card, prayer) == expected ? "passed" : "assertion_failed",
            prayer, fixture.MonthDays, card.Config.startDay, card.Config.endDay, reason: label);

    private void Record(string group, string status, string prayers = "", int monthDays = 0,
        int start = 0, int end = 0, string startAyah = "", int t = 0, int q = 0, int cap = 0,
        int length = 0, int minimum = 0, string completion = "", string reason = "", string error = "",
        string fingerprint = "", long elapsedMs = 0)
    {
        Increment(totals, status);
        Increment(groups, group + "/" + status);
        if (status != "passed")
            Increment(failures, status + "/" + reason);
        object[] fields = { group, status, prayers, monthDays, start, end, startAyah, t, q, cap,
            length, minimum, completion, reason, error, fingerprint, elapsedMs };
        results.WriteLine(string.Join(",", fields.Select(field =>
            "\"" + (field?.ToString() ?? "").Replace("\"", "\"\"") + "\"")));
    }

    private static void Increment(Dictionary<string, int> counts, string key)
    {
        counts.TryGetValue(key, out int count);
        counts[key] = count + 1;
    }
}
