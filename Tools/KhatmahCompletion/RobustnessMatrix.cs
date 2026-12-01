using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

internal sealed partial class CompletionMatrix
{
    private void RunRobustness()
    {
        if (batch == "HeavyDb")
        {
            VerifySnapshotCounts();
            RunPreviewCase("heavy_unrestricted", Card(Config(1, 29, Prayers), 20, 20), 30);
            var capped = Config(1, 29, Prayers);
            capped.lightFardReadingEnabled = true;
            capped.lightFardPages = 1;
            RunPreviewCase("heavy_page_cap", Card(capped, 20, 20), 30);
            return;
        }

        int first = ayahs.FindIndex(ayah => ayah.surah == 78 && ayah.ayah == 1);
        var middle = ayahs[first + (ayahs.Count - first) / 2];
        RunAmmaMatrix("amma_first", 78, 1);
        RunAmmaMatrix("amma_middle", middle.surah, middle.ayah);
        RunAmmaMatrix("last_surahs", 112, 1);
        RunTightRakahBoundaries();
        RunRetrySequence();
        RunMultipleDrafts();
        RunPreviewValidity();
    }

    private void VerifySnapshotCounts()
    {
        var snapshot = KhatmahQuranDistributionEngine.ReadQuranSnapshot(database);
        bool valid = snapshot != null && Enumerable.Range(1, 114)
            .All(surah => snapshot.SurahAyahCounts.TryGetValue(surah, out int count) &&
                count == database.GetAyahCount(surah));
        Record("quran_snapshot_counts", valid ? "passed" : "assertion_failed",
            reason: "compare_114_surahs_with_database_counts");
    }

    private void RunAmmaMatrix(string group, int surah, int ayah)
    {
        var taraweehOnly = StartAt(Config(1, 29, "Taraweeh"), surah, ayah);
        var fardAndTaraweeh = StartAt(Config(1, 29, Prayers.Take(6).ToArray()), surah, ayah);
        var allPrayers = StartAt(Config(1, 29, Prayers), surah, ayah);
        var taraweehAndQiyam = StartAt(Config(1, 29, "Taraweeh", "Qiyam"), surah, ayah);
        var qiyamOnly = StartAt(Config(20, 28, "Qiyam"), surah, ayah);
        var qiyamSeven = StartAt(Config(22, 28, "Qiyam"), surah, ayah);

        for (int tasleems = 1; tasleems <= 20; tasleems++)
        {
            TryRobustCase(group, taraweehOnly, 29, tasleems, 5);
            TryRobustCase(group, qiyamOnly, 30, 5, tasleems);
            TryRobustCase(group, qiyamSeven, 29, 5, tasleems);
            for (int cap = 0; cap <= 4; cap++)
            {
                SetCap(fardAndTaraweeh, cap);
                TryRobustCase(group, fardAndTaraweeh, 29, tasleems, 5);
            }

            for (int qiyam = 1; qiyam <= 20; qiyam++)
                TryRobustCase(group, taraweehAndQiyam, 29, tasleems, qiyam);
        }

        for (int cap = 0; cap <= 4; cap++)
        {
            SetCap(allPrayers, cap);
            foreach (var pair in new[] { (1, 1), (1, 20), (20, 1), (20, 20), (5, 5), (7, 12) })
                TryRobustCase(group, allPrayers, 30, pair.Item1, pair.Item2);
        }
    }

    private static KhatmahDistributionConfig StartAt(KhatmahDistributionConfig config, int surah, int ayah)
    {
        config.startSurahNumber = surah;
        config.startAyahNumber = ayah;
        return config;
    }

    private static void SetCap(KhatmahDistributionConfig config, int cap)
    {
        config.lightFardReadingEnabled = cap > 0;
        config.lightFardPages = Math.Max(1, cap);
    }

    private void RunTightRakahBoundaries()
    {
        foreach (var config in new[]
        {
            Config(1, 29, "Taraweeh"),
            Config(1, 29, Prayers.Take(6).ToArray()),
            Config(1, 29, "Taraweeh", "Qiyam"),
            Config(22, 28, "Qiyam"),
            Config(23, 29, "Isha", "Qiyam")
        })
        foreach (int tasleems in new[] { 1, 5, 20 })
        foreach (int cap in config.selectedPrayers.Any(prayer => !IsNight(prayer)) ? new[] { 0, 1, 4 } : new[] { 0 })
        {
            SetCap(config, cap);
            int needed = ExpectedSlots(config).Sum(slot => RakahCount(slot.prayerName, tasleems, tasleems));
            for (int delta = -1; delta <= 1; delta++)
            {
                var start = ayahs[ayahs.Count - needed - delta];
                StartAt(config, start.surah, start.ayah);
                TryRobustCase("tight_boundary", config, 29, tasleems, tasleems);
            }
        }
    }

    private void TryRobustCase(string group, KhatmahDistributionConfig config, int monthDays, int t, int q)
    {
        try
        {
            RunCase(group, config, monthDays, t, q);
        }
        catch (Exception ex)
        {
            RecordException(group, Card(config, t, q), monthDays, ex);
        }
    }

    private void RecordException(string group, KhatmahCardUI card, int monthDays, Exception ex)
    {
        var config = card.Config;
        Record(group, "assertion_failed", string.Join("+", config.selectedPrayers), monthDays, config.startDay,
            config.endDay, config.startSurahNumber + ":" + config.startAyahNumber,
            card.TaraweehReadingRakahs / 2, card.QiyamReadingRakahs / 2,
            config.lightFardReadingEnabled ? config.lightFardPages : 0,
            reason: "exception", error: ex.ToString());
    }

    private ConflictFixture CreateFlow(int monthDays, params KhatmahCardUI[] cards)
    {
        foreach (var card in cards)
            card.MonthDays = monthDays;
        return new ConflictFixture
        {
            MonthDays = monthDays,
            Cards = cards,
            khatmahQuranDatabase = database,
            khatmahSaveManager = saveManager,
            scheduleDataManager = new ConflictFixture.ScheduleFixture { ConfirmedRamadanStartDate = RamadanStart }
        };
    }

    private string VerifyPreflight(KhatmahCardUI card, bool expected, string expectedMessage)
    {
        var flow = CreateFlow(card.MonthDays, card);
        if (flow.Preflight(card) != expected || card.Rejected == expected)
            return "card_preflight_mismatch";
        if (expected)
            return string.IsNullOrEmpty(card.PrayerMessage) ? null : "successful_card_retained_message";

        if (string.IsNullOrWhiteSpace(card.PrayerMessage) || card.PrayerMessage != expectedMessage)
            return "card_rejection_message_mismatch";
        if (saveManager.TryPreparePlan(card, card.MonthDays, RamadanStart, out var plan, out _) || plan != null ||
            saveManager.TryBuildSaveBatch(plan, out var prepared, out _) || prepared != null)
            return "rejected_attempt_produced_save_data";
        return null;
    }

    private void RunRetrySequence()
    {
        var card = Card(StartAt(Config(1, 29, "Taraweeh"), 78, 1), 20, 5);
        var flow = CreateFlow(29, card);
        var drafts = new List<KhatmahCardUI> { card };
        flow.OpenPreview(drafts);
        string rejectedMessage = card.PrayerMessage;
        bool blocked = card.Rejected && !string.IsNullOrWhiteSpace(rejectedMessage) &&
            flow.Confirmation == null && flow.BatchesAtHandoff.Count == 0 &&
            !string.IsNullOrWhiteSpace(flow.OperationMessage);
        RecordFlow("retry_high_counts", card, 29, blocked ? null : "failed_preview_published",
            (flow.OperationMessage ?? "") + " | " + rejectedMessage);

        card.TaraweehReadingRakahs = 2;
        // The production edit handler resets distribution feedback before refreshing the card.
        card.ResetDistributionValidation();
        card.RefreshLiveValidation();
        bool refreshed = !card.Rejected && card.PrayerMessage != rejectedMessage;
        flow.OpenPreview(drafts);
        var confirmation = flow.Confirmation;
        confirmation?.Invoke();
        string retryError = refreshed && !card.Rejected && string.IsNullOrEmpty(card.PrayerMessage)
            ? VerifyHandoff(flow, card, 1) : "rejection_feedback_not_cleared";
        RecordFlow("retry_after_lowering_counts", card, 29, retryError, card.PrayerMessage);

        flow.OpenPreview(drafts);
        confirmation = flow.Confirmation;
        StartAt(card.Config, 114, 6);
        card.ResetDistributionValidation();
        card.RefreshLiveValidation();
        confirmation?.Invoke();
        bool staleBlocked = flow.BatchesAtHandoff.Count == 1 && !string.IsNullOrWhiteSpace(flow.OperationMessage);
        RecordFlow("retry_stale_confirmation", card, 29, staleBlocked ? null : "stale_confirmation_handed_off",
            flow.OperationMessage);
        flow.OpenPreview(drafts);
        bool newFailure = card.Rejected && card.PrayerMessage == rejectedMessage &&
            flow.BatchesAtHandoff.Count == 1 && ReferenceEquals(confirmation, flow.Confirmation);
        RecordFlow("retry_new_start_rejected", card, 29, newFailure ? null : "new_failure_inconsistent", card.PrayerMessage);

        StartAt(card.Config, 78, 1);
        card.ResetDistributionValidation();
        card.RefreshLiveValidation();
        flow.OpenPreview(drafts);
        flow.Confirmation?.Invoke();
        RecordFlow("retry_start_restored", card, 29, VerifyHandoff(flow, card, 2), card.PrayerMessage);
    }

    private void RunMultipleDrafts()
    {
        var valid = Card(StartAt(Config(23, 29, "Isha"), 78, 1), 5, 1);
        var invalid = Card(StartAt(Config(22, 28, "Qiyam"), 112, 1), 5, 20);
        var flow = CreateFlow(29, valid, invalid);
        var drafts = new List<KhatmahCardUI> { valid, invalid };
        flow.OpenPreview(drafts);
        bool blocked = !valid.Rejected && invalid.Rejected && flow.Confirmation == null &&
            flow.BatchesAtHandoff.Count == 0 && !string.IsNullOrWhiteSpace(invalid.PrayerMessage);
        RecordFlow("multiple_drafts_reject_atomically", invalid, 29,
            blocked ? null : "partial_preview_published", invalid.PrayerMessage);

        invalid.QiyamReadingRakahs = 2;
        invalid.ResetDistributionValidation();
        invalid.RefreshLiveValidation();
        flow.OpenPreview(drafts);
        flow.Confirmation?.Invoke();
        string error = VerifyHandoff(flow, invalid, 2, 1) ?? VerifyHandoff(flow, valid, 2, 0);
        RecordFlow("multiple_drafts_retry", invalid, 29, error, invalid.PrayerMessage);
    }

    private void RunPreviewValidity()
    {
        const int days = 30;
        const string staleMessage = "تغيّرت بيانات الخطة. أعد عرض المعاينة قبل الحفظ.";
        foreach (string change in new[] { "unchanged", "ramadan_start", "month_days", "tasleems", "conflict", "mosque", "demo" })
        {
            var config = Config(23, 29, "Isha", "Qiyam");
            SetCap(config, 1);
            var card = Card(config, 5, 5);
            var flow = CreateFlow(days, card);
            flow.OpenPreview(new List<KhatmahCardUI> { card });
            var confirmation = flow.Confirmation;
            var previewedBatch = flow.PreviewedBatch;
            if (confirmation == null || previewedBatch == null)
            {
                RecordFlow("preview_" + change, card, days, "missing_preview", flow.OperationMessage);
                continue;
            }

            switch (change)
            {
                case "ramadan_start":
                    flow.scheduleDataManager.ConfirmedRamadanStartDate = RamadanStart.AddDays(1);
                    break;
                case "month_days":
                    flow.MonthDays = card.MonthDays = 29;
                    break;
                case "tasleems":
                    card.QiyamReadingRakahs = 12;
                    break;
                case "conflict":
                    flow.Cards = new[] { card, Card(Config(22, 28, "Qiyam"), 5, 5) };
                    break;
                case "mosque":
                    flow.testMosqueId++;
                    break;
                case "demo":
                    flow.ramadanDemoEnabled = true;
                    break;
            }

            confirmation();
            confirmation();
            bool passed = change == "unchanged"
                ? flow.BatchesAtHandoff.Count == 1 && ReferenceEquals(flow.BatchesAtHandoff[0], previewedBatch) &&
                    string.IsNullOrEmpty(flow.OperationMessage)
                : flow.BatchesAtHandoff.Count == 0 && flow.OperationMessage == staleMessage;
            RecordFlow("preview_" + change, card, days, passed ? null : "preview_validity_mismatch", flow.OperationMessage);
        }
    }

    private void RunPreviewCase(string group, KhatmahCardUI card, int monthDays)
    {
        try
        {
            var flow = CreateFlow(monthDays, card);
            var timer = Stopwatch.StartNew();
            flow.OpenPreview(new List<KhatmahCardUI> { card });
            long preview = timer.ElapsedMilliseconds;
            timer.Restart();
            flow.Confirmation?.Invoke();
            long confirm = timer.ElapsedMilliseconds;
            RecordFlow(group, card, monthDays, VerifyHandoff(flow, card, 1),
                card.PrayerMessage, preview + confirm, $"preview_ms={preview}; confirm_ms={confirm}");
        }
        catch (Exception ex)
        {
            RecordException(group, card, monthDays, ex);
        }
    }

    private string VerifyHandoff(ConflictFixture flow, KhatmahCardUI card, int count, int index = -1)
    {
        if (flow.BatchesAtHandoff.Count != count)
            return "unexpected_handoff_count";
        int start = ayahs.FindIndex(ayah => ayah.surah == card.Config.startSurahNumber &&
            ayah.ayah == card.Config.startAyahNumber);
        var saved = GetSavedRakahs(flow.BatchesAtHandoff[index < 0 ? count - 1 : index]).ToList();
        return VerifyPlan(ExpectedSlots(card.Config), saved, start,
            card.TaraweehReadingRakahs / 2, card.QiyamReadingRakahs / 2, card.Config);
    }

    private void RecordFlow(string group, KhatmahCardUI card, int monthDays, string error, string message,
        long elapsedMs = 0, string detail = "")
    {
        var config = card.Config;
        Record(group, error == null ? "passed" : "assertion_failed", string.Join("+", config.selectedPrayers),
            monthDays, config.startDay, config.endDay, config.startSurahNumber + ":" + config.startAyahNumber,
            card.TaraweehReadingRakahs / 2, card.QiyamReadingRakahs / 2,
            config.lightFardReadingEnabled ? config.lightFardPages : 0,
            reason: error ?? detail, error: message, elapsedMs: elapsedMs);
    }
}
