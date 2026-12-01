using System;
using System.Linq;

internal static class ContinuousReadingRulesTests
{
    public static int Main()
    {
        Expect("unchanged middle", Before(11) && After(21));
        Expect("gap before", !Before(15) && After(21));
        Expect("gap after", Before(11) && !After(19));
        Expect("two gaps", !Before(15) && !After(19));
        Expect("overlap", Before(11) && !After(23));
        Expect("duplicate next reading", !Before(22) && !After(60));
        Expect("exact bridge", IsAdjacent(10, 11) && IsAdjacent(14, 15));
        Expect("bridge leaves one ayah", !IsAdjacent(13, 15));
        Expect("bridge overlaps draft", !IsAdjacent(16, 15));
        Expect("end of surah", ContinuousReadingRules.AreAdjacent(1, 7, 7, 2, 1));
        Expect("missing end of surah", !ContinuousReadingRules.AreAdjacent(1, 6, 7, 2, 1));
        Expect("missing first ayah", !ContinuousReadingRules.AreAdjacent(1, 7, 7, 2, 2));
        Expect("first gap message", ContinuousReadingRules.DescribeConnection(2, 10, 2, 15).Contains("11–14"));
        Expect("second gap message", ContinuousReadingRules.DescribeConnection(2, 19, 2, 22).Contains("20–21"));
        Expect("remove middle", Parts(false, true, false).SequenceEqual(new[] { 0, -1, 1 }));
        Expect("remove first", Parts(true, false, false).SequenceEqual(new[] { -1, 0, 0 }));
        Expect("remove last", Parts(false, false, true).SequenceEqual(new[] { 0, 0, -1 }));
        Expect("survivors across multiple removed runs",
            Parts(false, true, false, true, true, false).SequenceEqual(new[] { 0, -1, 1, -1, -1, 2 }));
        Expect("ending midway stays one chain when connected",
            ContinuousReadingRules.FindChangedBreaks(4, i => i < 2, i => true).Count == 0);
        Expect("remaining break at end of draft",
            ContinuousReadingRules.FindChangedBreaks(4, i => i < 2, i => i != 2).SetEquals(new[] { 2 }));
        Expect("check internal and boundary breaks",
            ContinuousReadingRules.FindChangedBreaks(4, i => i < 2, i => false).SetEquals(new[] { 1, 2 }));
        Expect("untouched legacy break does not split",
            ContinuousReadingRules.FindChangedBreaks(4, i => i < 2, i => i != 3).Count == 0);
        string owner = "khatmah:aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee";
        string part = "11111111-2222-3333-4444-555555555555";
        string membership = ContinuousReadingRules.GetMembership(owner, 2, part);
        Expect("legacy khatmah is original segment", ContinuousReadingRules.GetMembership(owner, 1, null) == owner);
        Expect("segment has stable key after reload", membership == owner + "/11111111222233334444555555555555");
        Expect("split segment retains khatmah owner", ContinuousReadingRules.GetKhatmahOwnerChain(membership) == owner);
        Expect("detached reading has ownership without membership",
            ContinuousReadingRules.GetMembership(owner, 0, null) == null &&
            ContinuousReadingRules.GetKhatmahOwnerChain(owner) == owner);
        Expect("manual chain stays separate", ContinuousReadingRules.GetMembership("manual", 1, part) == "manual");
        foreach (bool toggle in new[] { false, true })
        foreach (int start in new[] { 11, 15 })
        {
            bool connected = ContinuousReadingRules.AreAdjacent(2, 10, 286, 2, start);
            var result = ContinuousReadingRules.DecideAddition(true, true, connected, toggle);
            Expect($"current rakah: toggle={toggle}, connected={connected}",
                !result.join && !result.offerContinuation);
            var regular = ContinuousReadingRules.DecideAddition(false, true, connected, toggle);
            Expect($"ordinary add to occupied rakah: toggle={toggle}, connected={connected}",
                !regular.join && !regular.offerContinuation);
        }
        Expect("empty next rakah keeps a matching chain",
            ContinuousReadingRules.DecideAddition(false, false, true, true) == (true, true));
        var calendar = new System.Globalization.UmAlQuraCalendar();
        var endOfMonth = calendar.ToDateTime(1448, 5, calendar.GetDaysInMonth(1448, 5), 23, 0, 0, 0);
        var fajrDate = endOfMonth.Date.AddDays(1);
        Expect("Isha to Fajr crosses the Hijri month", calendar.GetMonth(endOfMonth) == 5 &&
            calendar.GetMonth(fajrDate) == 6 && calendar.GetDayOfMonth(fajrDate) == 1);
        bool VisibleFrom(DateTime today) =>
            ContinuousReadingRules.IsNextMonthVisible((fajrDate - today.Date).Days);
        Expect("next month hidden six days before Fajr", !VisibleFrom(fajrDate.AddDays(-6)));
        Expect("next month visible five days before Fajr", VisibleFrom(fajrDate.AddDays(-5)));
        Expect("hidden Fajr stays blocked even if editable",
            !ContinuousReadingRules.CanFollowDestination(VisibleFrom(fajrDate.AddDays(-6)), true));
        Expect("visible Fajr still blocked if read only",
            !ContinuousReadingRules.CanFollowDestination(VisibleFrom(fajrDate.AddDays(-5)), false));
        Expect("visible and editable Fajr allowed",
            ContinuousReadingRules.CanFollowDestination(VisibleFrom(fajrDate.AddDays(-5)), true));
        return 0;
    }

    private static bool Before(int start) => IsAdjacent(10, start);
    private static bool After(int end) => IsAdjacent(end, 22);
    private static bool IsAdjacent(int end, int start) => ContinuousReadingRules.AreAdjacent(2, end, 286, 2, start);
    private static int[] Parts(params bool[] removed) => ContinuousReadingRules.GetSurvivingParts(removed);

    private static void Expect(string name, bool correct)
    {
        if (!correct)
            throw new InvalidOperationException(name);
        Console.WriteLine("PASS " + name);
    }
}