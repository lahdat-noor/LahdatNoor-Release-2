using System.Text.RegularExpressions;
using UnityEngine;

public class AyahSyncManager : MonoBehaviour
{
    [Header("Database Manager")]
    public DatabaseManager databaseManager;
[Header("Quran Search Index")]



public QuranSearchIndex quranSearchIndex;
    [Header("Current Recitation")]
    public int currentSurahNumber = 1;
    public int currentAyahNumber = 1;
    public int currentSegmentIndex = 0; // سيتم استخدامه كمؤشر للكلمة الحالية (النافذة المرنة)

    [Header("Sync Settings")]
    // Window size for visual stability: Number of words displayed simultaneously
    public int wordsPerSegment = 10;

    // Strict Tracking Window: lookBack = 0 prevents backward jumps to previous Ayahs
    public int lookBackAyahs = 0;

    // Strict Tracking Window: lookAhead = 1 restricts matching to only the current or next Ayah
    public int lookAheadAyahs = 1;

    [Header("Surah Detection")]
    // Flag to enable global search across the Quran only when starting a new Surah
    public bool isDetectingNewSurah = true; 

    private string lastDisplayedKey = "";

    /// <summary>
    /// Processes the speech input to find a matching Ayah or handle specific prayer events.
    /// </summary>
    public string TryGetDisplayText(string recognizedText, bool isFinal)
    {
        if (string.IsNullOrWhiteSpace(recognizedText)) return null;

        Debug.Log($"<color=cyan>[STT IN]</color> '{recognizedText}'");

        // 1. Explicit Event Trap (Ameen Detection)
        // Immediately catch 'Ameen' if Azure recognizes it perfectly to avoid latency
        if (recognizedText.Contains("آمين") || recognizedText.Contains("امين") || recognizedText.ToLower().Contains("amen"))
        {
            StartNewSurahDetection();
            return "آمِين";
        }

        string normalizedInput = NormalizeArabic(recognizedText);

        // 2. Strict Sequential Tracking Logic
        AyahMatch match = new AyahMatch();

        // Confines the search strictly to the active Surah to ensure high synchronization accuracy.
        // Prevents searching within the previous Surah if the system is transitioning to a new one.
        if (!isDetectingNewSurah)
        {
            match = FindMatchInCurrentSurah(normalizedInput);
        }

        // 3. End-of-Fatiha Fallback Logic (Smart Trap)
        // Ensures smooth transition after Al-Fatiha even if Azure STT struggles with the audio.
        // Triggers new Surah detection when the system is at the final Ayah of Fatiha.
        if (!match.hasMatch && currentSurahNumber == 1 && currentAyahNumber == databaseManager.GetAyahCount(1))
        {
            // Verifying the presence of expected variations of 'Ameen' 
            // to filter out background noise and safely trigger the transition.
            if (normalizedInput.Contains("امين") ||
                 normalizedInput.Contains("آمين") ||
                 normalizedInput.Contains("امن"))
            {
                Debug.Log("<color=magenta>💡 Smart Catch: Treated unrecognized sound after Fatiha as 'Ameen'</color>");
                StartNewSurahDetection();
                return "آمِين";
            }
        }

        // 4. إذا لم يجد، وكان وضع "اكتشاف سورة جديدة" مفعل (بعد الفاتحة أو آمين)
        if (!match.hasMatch && isDetectingNewSurah && isFinal)
        {
        QuranSearchIndex.SearchResult searchResult =
        quranSearchIndex.SearchInCandidateSurahs(normalizedInput);

        if (searchResult.hasMatch)
        {
        match.hasMatch = true;
        match.surah = searchResult.surah;
        match.ayah = searchResult.ayah;
        match.displayText = searchResult.displayText;
        }

   if (match.hasMatch)
{
    currentSurahNumber = match.surah;
    currentAyahNumber = match.ayah;
    isDetectingNewSurah = false;
              
                // OLD confirmation system - replaced by QuranSearchIndex pending candidates
                // private int candidateSurah = 0;
                // private int candidateAyah = 0;
                // private bool hasCandidateSurah = false;

                // OLD ambiguous openings list - replaced by QuranSearchIndex opening index
                // private string[] ambiguousOpenings =
                // {
                //     "الحمد لله",
                //     "الم",
                //     "حم",
                //     "قل",
                //     "اذا",
                //     "يا ايها",
                //     "تبارك"
                // };

                Debug.Log($"✔️ Surah Locked by QuranSearchIndex: {currentSurahNumber}, Ayah {currentAyahNumber}");
}
}


      if (match.hasMatch)
{
    string newKey = $"{match.surah}:{match.ayah}";

    if (lastDisplayedKey == newKey)
        return null;

    currentAyahNumber = match.ayah;
    lastDisplayedKey = newKey;
    return RemoveBasmalaFromDisplay(match.displayText);
}

        return null;
    }

    /// <summary>
    /// Implements the strict sequential tracking mechanism.
    /// Constrains the search scope to prevent the system from making erratic jumps across the text.
    /// </summary>
    /// <param name="normalizedInput">The normalized text received from the STT engine.</param>
    /// <returns>An AyahMatch object containing the fully diacritized verse if a match is found.</returns>
    private AyahMatch FindMatchInCurrentSurah(string normalizedInput)
    {
        AyahMatch bestMatch = new AyahMatch();

        // Strict Sequential Window: Restrict the search space to the current or the immediately succeeding Ayah
        int startAyah = currentAyahNumber;
        int endAyah = Mathf.Min(databaseManager.GetAyahCount(currentSurahNumber), currentAyahNumber + 1);

        for (int ayah = startAyah; ayah <= endAyah; ayah++)
        {
            string ayahText = databaseManager.GetAyahText(currentSurahNumber, ayah);
            if (string.IsNullOrWhiteSpace(ayahText)) continue;

            string normalizedAyah = NormalizeArabic(ayahText);

            // Utilize the flexible block-matching algorithm to overcome STT fragmentation
            if (FindFlexibleMatch(normalizedInput, normalizedAyah, out int matchedWordIndex))
            {
                bestMatch.hasMatch = true;
                bestMatch.surah = currentSurahNumber;
                bestMatch.ayah = ayah;
                // Retrieve the clean verse from the database to display as a stable text block
                bestMatch.displayText = ayahText; 
                return bestMatch;
            }
        }
        return bestMatch;

    }
    
    /*
    private AyahMatch FindMatchInAllQuran(string normalizedInput)
{
    AyahMatch bestMatch = new AyahMatch();
        Debug.Log($"<color=orange>[SURAH SEARCH START]</color> Input = {normalizedInput}");


    string[] inputWords = normalizedInput.Split(' ');

    // لا نبحث عن سورة جديدة من كلمة أو كلمتين
  if (inputWords.Length < 3)
    {
        Debug.Log("<color=orange>[SURAH SEARCH SKIPPED]</color> Less than 3 words");
        return bestMatch;
    }

    // بعد الفاتحة لا نبحث في الفاتحة مرة ثانية
    for (int surah = 2; surah <= 114; surah++)
    {
        int ayahCount = databaseManager.GetAyahCount(surah);

        for (int ayah = 1; ayah <= ayahCount; ayah++)
        {
            string ayahText = databaseManager.GetAyahTextIfExists(surah, ayah);

            if (string.IsNullOrWhiteSpace(ayahText))
                continue;

            string normalizedAyah = NormalizeArabic(ayahText);
           

            if (IsStrongSurahSearchMatch(normalizedInput, normalizedAyah))
            {
                bestMatch.hasMatch = true;
                bestMatch.surah = surah;
                bestMatch.ayah = ayah;
                bestMatch.wordIndex = 0;
                bestMatch.displayText = ayahText;
                bestMatch.fullAyahText = ayahText;

                Debug.Log($"🟢 STRONG NEW SURAH CANDIDATE: Surah {surah}, Ayah {ayah}");

                return bestMatch;
            }
        }
    }

    return bestMatch;
}

private bool IsStrongSurahSearchMatch(string input, string expectedAyah)
{
    if (string.IsNullOrWhiteSpace(input) || string.IsNullOrWhiteSpace(expectedAyah))
        return false;

    string[] inputWords = input.Split(' ');
    string[] expectedWords = expectedAyah.Split(' ');

    if (inputWords.Length < 2 || expectedWords.Length < 2)
        return false;

    // نحتاج 2 كلمات متتالية من الآية
   for (int i = 0; i <= expectedWords.Length - 2; i++)
{
    string first = expectedWords[i];
    string second = expectedWords[i + 1];

    if (IsWeakSearchWord(first) || IsWeakSearchWord(second))
        continue;

    string phrase = first + " " + second;

    if (input.Contains(phrase))
        return true;
}

return false;
}
private bool IsWeakSearchWord(string word)
{
    return word.Length <= 2 ||
           word == "الله" ||
           word == "الذي" ||
           word == "الذين" ||
           word == "في" ||
           word == "من" ||
           word == "على" ||
           word == "الى" ||
           word == "هذا" ||
           word == "ذلك";
}*/

    /// <summary>
    /// دالة مطابقة مرنة (Hack) لتجاوز مشاكل التقطيع والهلوسة في خدمة تحويل الصوت (Azure STT).
    /// تقوم بمسح المسافات ومقارنة كتل الحروف لضمان استمرار عرض الآيات حتى لو أرسل الـ STT كلمات مجزأة مثل (إياك نع).
    /// تشترط تطابق (3 حروف على الأقل) لضمان الدقة العالية، وللسماح للإمام بالرجوع للآية السابقة لتصحيح التلاوة بأمان دون تداخل مع الحروف المشتركة (في، لا، ما).
    /// </summary>
    /// <param name="input">النص اللحظي القادم من المايكروفون (Azure)</param>
    /// <param name="expectedText">النص القرآني النظيف من قاعدة البيانات</param>
    /// <param name="matchedWordIndex">مؤشر الكلمة التي تم التقاطها لتحديث النافذة المرنة على النظارة</param>
    /// <returns>True إذا وجد تطابقاً آمناً يسمح بانتقال الشاشة</returns>
   private bool FindFlexibleMatch(string input, string expectedText, out int matchedWordIndex)
{
    matchedWordIndex = -1;

    string[] inputWords = input.Split(' ');

    int strongWords = 0;
    foreach (string word in inputWords)
    {
        if (word.Length >= 3 && !IsWeakQuranWord(word))
            strongWords++;
    }

    if (strongWords == 0)
        return false;

    string cleanInput = input.Replace(" ", "");
    string cleanExpected = expectedText.Replace(" ", "");

    if (inputWords.Length >= 2 && cleanInput.Length >= 4 && cleanExpected.Contains(cleanInput))
    {
        matchedWordIndex = 0;
        return true;
    }

    foreach (string word in inputWords)
    {
        if (word.Length < 3)
            continue;

        if (IsWeakQuranWord(word))
            continue;

        if (cleanExpected.Contains(word))
        {
            matchedWordIndex = 0;
            return true;
        }
    }

    return false;
}

    // --- إضافة جديدة: دالة لتكوين نص النافذة المرنة المستمر لعرضه على النظارة ---
    private string GetSlidingWindowDisplay(string ayahText, int startIndex, int windowSize)
    {
        string[] words = ayahText.Split(' ');
        int count = Mathf.Min(windowSize, words.Length - startIndex);
        return string.Join(" ", words, startIndex, count);
    }

   /*
OLD ambiguous opening check - replaced by QuranSearchIndex
private bool IsAmbiguousStart(string input)
{
    foreach (var word in ambiguousOpenings)
    {
        if (input.StartsWith(word))
            return true;
    }
    return false;
}
*/
    private string NormalizeArabic(string text)
    {
        if (string.IsNullOrEmpty(text))
            return "";

        text = text.Replace("أ", "ا")
                   .Replace("إ", "ا")
                   .Replace("آ", "ا")
                   .Replace("ى", "ي")
                   .Replace("ة", "ه");

        text = Regex.Replace(text, @"[\u064B-\u065F\u0670]", "");
        text = Regex.Replace(text, @"[^\u0600-\u06FF\s]", "");
        text = Regex.Replace(text, @"\s+", " ").Trim();

        return text;
    }

    public void SetSurah(int surahNumber, int startAyah = 1)
    {
        currentSurahNumber = surahNumber;
        currentAyahNumber = startAyah;
        currentSegmentIndex = 0;
        lastDisplayedKey = "";
        isDetectingNewSurah = false;

        Debug.Log($"AyahSyncManager: Surah set to {surahNumber}, starting from ayah {startAyah}");
    }

 

    
    public void StartNewSurahDetection()
{
    isDetectingNewSurah = true;
//candidateSurah = 0;
    //candidateAyah = 0;
    //hasCandidateSurah = false;
    currentAyahNumber = 1;
    currentSegmentIndex = 0;
    lastDisplayedKey = "";

    if (quranSearchIndex != null)
    {
        quranSearchIndex.ResetPendingCandidates();
    }

    Debug.Log("AyahSyncManager: New surah detection enabled.");
}

 

    public void ResetSync()
    {
        currentSurahNumber = 1;
        currentAyahNumber = 1;
        currentSegmentIndex = 0;
        lastDisplayedKey = "";
        isDetectingNewSurah = false; // التعديل: إقفال البحث على سورة الفاتحة فقط عند بداية كل ركعة

        Debug.Log("AyahSyncManager: Sync reset. Locked to Fatiha.");
    }
private bool IsWeakQuranWord(string word)
{
    return word == "الله" ||
           word == "هو" ||
           word == "له" ||
           word == "من" ||
           word == "في" ||
           word == "على" ||
           word == "الى";
}

private string RemoveBasmalaFromDisplay(string displayText)
{
    if (string.IsNullOrWhiteSpace(displayText))
        return displayText;

    string cleaned = displayText;

    cleaned = cleaned.Replace("بِسْمِ اللَّهِ الرَّحْمَٰنِ الرَّحِيمِ", "");
    cleaned = cleaned.Replace("بسم الله الرحمن الرحيم", "");

    return cleaned.Trim();
}
    private struct AyahMatch
    {
        public bool hasMatch;
        public int surah;
        public int ayah;
        // --- إضافة جديدة: تم استبدال الـ segment بالـ wordIndex للعمل مع النافذة المرنة ---
        public int wordIndex;
        public string displayText;
        public string fullAyahText;
    }
}