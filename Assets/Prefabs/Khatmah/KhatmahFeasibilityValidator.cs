using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Fast, conservative validation for a Khatmah card. It does NOT approve saving.
/// Green/ready is reserved for the completed Quran+Rakah distribution preflight.
/// </summary>
public static class KhatmahFeasibilityValidator
{
    public enum Verdict { Invalid, NeedsDistributionCheck }

    public sealed class Result
    {
        public Verdict verdict;
        public string message;
        public int totalSlots;
        public int fardSlots;
        public int nightSlots;
        public int? requiredPages;
        public int? fardPageCapacity;
        public bool CanProceedToDistribution => verdict == Verdict.NeedsDistributionCheck;
    }

    /// <param name="startPage">Quran page number (1..604) of the starting ayah, from a verified ayah-to-page index;
    /// pass null when unknown, never guess pages for an arbitrary ayah.</param>
    public static Result Check(KhatmahDistributionConfig config,
                               int ramadanDayCount,
                               int? startPage = null)
    {
        Result result = new Result { verdict = Verdict.Invalid, message = "" };

        if (config == null)
            return Fail(result, " ⁄–— ﬁ—«¡… ≈⁄œ«œ«  «·Œ „….");

        if (!KhatmahDistributionEngine.IsValidDateRange(config, ramadanDayCount))
            return Fail(result, KhatmahDistributionEngine.IsQiyamOnly(config)
                ? "«Œ — ”»⁄ ·Ì«· „ «Õ… ⁄·Ï «·√ﬁ· ··ﬁÌ«„."
                : "«·„œ… ·«  ﬁ· ⁄‰ 7 √Ì«„ ÊÌﬂÊ‰ «·≈ „«„ »Ì‰ 25 Ê29 —„÷«‰.");

        if (config.startSurahNumber < 1 || config.startSurahNumber > 114 ||
            config.startAyahNumber < 1)
            return Fail(result, "—«Ã⁄Ì »œ«Ì… «·ﬁ—«¡…: «·”Ê—… √Ê —ﬁ„ «·¬Ì… €Ì— ’«·Õ.");

        if (config.selectedPrayers == null || config.selectedPrayers.Count == 0)
            return Fail(result, "«Œ «—Ì ’·«… Ê«Õœ… ⁄·Ï «·√ﬁ· ·Â–Â «·Œ „….");

        if (config.lightFardReadingEnabled &&
            (config.lightFardPages < 1 || config.lightFardPages > 4))
            return Fail(result, "«Œ «—Ì „ﬁœ«— «·ﬁ—«¡… ·ﬂ· ›—÷ „‰ ’›Õ… ≈·Ï √—»⁄ ’›Õ« .");

        List<KhatmahReadingSlot> slots;
        try
        {
            // The existing project engine owns Shaaban night, Qiyam and Ramadan night rules.
            slots = KhatmahDistributionEngine.BuildKhatmahReadingSlots(
                config, ramadanDayCount);
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[Khatmah Feasibility] " + ex.Message);
            return Fail(result, " ⁄–¯— Õ”«» „Ê«⁄Ìœ «·ﬁ—«¡…. —«Ã⁄Ì «·√Ì«„ Ê«·’·Ê« .");
        }

        if (slots == null || slots.Count == 0)
            return Fail(result, "·«  ÊÃœ ’·Ê«  „ «Õ… Œ·«· «·› —… «·„Œ «—….");

        foreach (KhatmahReadingSlot slot in slots)
        {
            if (slot == null) continue;
            bool fard = slot.prayerName == "Fajr" || slot.prayerName == "Dhuhr" ||
                        slot.prayerName == "Asr" || slot.prayerName == "Maghrib" ||
                        slot.prayerName == "Isha";
            if (fard) result.fardSlots++;
            else if (slot.prayerName == "Taraweeh" || slot.prayerName == "Qiyam")
                result.nightSlots++;
        }
        result.totalSlots = result.fardSlots + result.nightSlots;

        if (result.totalSlots == 0)
            return Fail(result, "·«  ÊÃœ ›—’ ··ﬁ—«¡… ›Ì «·√Ì«„ Ê«·’·Ê«  «·„Œ «—….");

        if (config.lightFardReadingEnabled && result.fardSlots == 0)
            return Fail(result, " Œ›Ì› «·›—Ê÷ Ì ÿ·» «Œ Ì«— ’·«… „›—Ê÷… Ê«Õœ… ⁄·Ï «·√ﬁ·.");

        if (startPage.HasValue && (startPage.Value < 1 || startPage.Value > 604))
            return Fail(result, "—ﬁ„ ’›Õ… »œ«Ì… «·ﬁ—«¡… €Ì— ’«·Õ.");

        if (config.lightFardReadingEnabled && result.nightSlots == 0)
        {
            result.fardPageCapacity = result.fardSlots * config.lightFardPages;
            if (!startPage.HasValue)
            {
                result.verdict = Verdict.NeedsDistributionCheck;
                result.message = "Ì·“„  ÕœÌœ ’›Õ… »œ«Ì… «·¬Ì… ·· Õﬁﬁ „‰ ≈„ﬂ«‰Ì… «·≈ „«„.";
                return result;
            }

            // A conservative impossibility check. Page counts are not a full ayah/rakah plan.
            // Conservative floor: ignores the partial starting page, avoiding false invalidation.
            result.requiredPages = 604 - startPage.Value;
            if (result.fardPageCapacity.Value < result.requiredPages.Value)
                return Fail(result, "Ì ⁄–— ≈ „«„ «·Œ „… »«·„ﬁœ«— «·„Œ «—. .");
        }

        result.verdict = Verdict.NeedsDistributionCheck;
        result.message = "«·≈⁄œ«œ«  «·√Ê·Ì… „‰«”»…∫ ”Ì„ «·›Õ’ ﬁ»· «·Õ›Ÿ.";
        return result;
    }

    private static Result Fail(Result result, string message)
    {
        result.verdict = Verdict.Invalid;
        result.message = message;
        return result;
    }
}
