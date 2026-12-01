internal static class ContinuousReadingRules
{
    public static string GetKhatmahOwnerChain(string id)
    {
        const string prefix = "khatmah:";
        if (string.IsNullOrEmpty(id) || !id.StartsWith(prefix, System.StringComparison.Ordinal))
            return null;

        int separator = id.IndexOf('/');
        string owner = separator < 0 ? id : id.Substring(0, separator);
        return System.Guid.TryParse(owner.Substring(prefix.Length), out _) ? owner : null;
    }

    public static string GetMembership(string id, int order, string part)
    {
        string owner = GetKhatmahOwnerChain(id);
        if (owner == null)
            return id;
        if (order <= 0)
            return null;

        return System.Guid.TryParse(part, out var parsed) ? owner + "/" + parsed.ToString("N") : owner;
    }

    public static (bool join, bool offerContinuation) DecideAddition(
        bool useCurrentRakah, bool rakahContainsChain, bool matchesSuggestion, bool continuousEnabled)
    {
        bool standalone = useCurrentRakah || rakahContainsChain;
        return (!standalone && matchesSuggestion, !standalone && continuousEnabled);
    }

    public static bool IsNextMonthVisible(int daysUntilNextMonth, bool simulated = false) =>
        simulated || (daysUntilNextMonth >= 1 && daysUntilNextMonth <= 5);

    public static bool CanFollowDestination(bool monthVisible, bool destinationEditable) =>
        monthVisible && destinationEditable;

    public static bool AreAdjacent(int leftSurah, int end, int leftAyahCount, int rightSurah, int start)
    {
        return end > 0 && leftAyahCount > 0 &&
            ((leftSurah == rightSurah && end < leftAyahCount && start == end + 1) ||
             (end == leftAyahCount && rightSurah == leftSurah + 1 && start == 1));
    }

    public static string DescribeConnection(int leftSurah, int end, int rightSurah, int start)
    {
        if (leftSurah != rightSurah)
            return "نهاية السورة " + leftSurah + " آية " + end +
                   " لا تتصل ببداية السورة " + rightSurah + " آية " + start + ".";
        return end < start
            ? "فجوة في الآيات " + (end + 1) + "–" + (start - 1) + "."
            : "تداخل يبدأ من الآية " + start + "، والطرف السابق ينتهي عند " + end + ".";
    }

    public static System.Collections.Generic.HashSet<int> FindChangedBreaks(
        int count, System.Func<int, bool> isEdited, System.Func<int, bool> isConnectedToPrevious)
    {
        var breaks = new System.Collections.Generic.HashSet<int>();
        for (int i = 1; i < count; i++)
            if ((isEdited(i - 1) || isEdited(i)) && !isConnectedToPrevious(i))
                breaks.Add(i);
        return breaks;
    }

    // -1 denotes a removed member. Each surviving run gets a separate part.
    public static int[] GetSurvivingParts(bool[] removed)
    {
        var parts = new int[removed.Length];
        int part = 0;
        bool hasSurvivor = false;
        bool gap = false;
        for (int i = 0; i < removed.Length; i++)
        {
            if (removed[i])
            {
                gap = hasSurvivor;
                parts[i] = -1;
                continue;
            }

            if (gap)
                part++;
            parts[i] = part;
            hasSurvivor = true;
            gap = false;
        }

        return parts;
    }
}