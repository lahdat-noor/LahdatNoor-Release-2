using System.Text.RegularExpressions;

public static class PrayerTextNormalizer
{
    public static string Clean(string rawText)
    {
        if (string.IsNullOrWhiteSpace(rawText)) return "";

        string clean = rawText;

        // إزالة التشكيل
        clean = Regex.Replace(clean, @"[\u064B-\u065F\u0670]", "");

        // توحيد الألف
        clean = clean.Replace("أ", "ا")
                     .Replace("إ", "ا")
                     .Replace("آ", "ا")
                     .Replace("ٱ", "ا");

        // توحيد بعض الحروف
        clean = clean.Replace("ى", "ي")
                     .Replace("ة", "ه");

        // إزالة علامات الترقيم والأرقام والرموز
        clean = Regex.Replace(clean, @"[^\u0600-\u06FF\s]", "");

        // ترتيب المسافات
        clean = Regex.Replace(clean, @"\s+", " ").Trim();

        return clean;
    }
}