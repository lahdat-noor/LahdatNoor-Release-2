
using System.Collections.Generic;
using UnityEngine;
public class QuranSearchIndex : MonoBehaviour
{
    [Header("Database")]
    public DatabaseManager databaseManager;

    private List<DatabaseManager.QuranAyahRecord> allAyahs =
        new List<DatabaseManager.QuranAyahRecord>();

    private bool isLoaded = false;




    private List<int> pendingCandidateSurahs =
    new List<int>();

private bool hasPendingCandidates = false;
private List<int> shortSurahPriority = new List<int>
{
    112, // الإخلاص
    113, // الفلق
    114, // الناس
    108, // الكوثر
    109, // الكافرون
    110, // النصر
    111, // المسد
    103, // العصر
    104, // الهمزة
    105, // الفيل
    106, // قريش
    107  // الماعون
};

    private Dictionary<string, List<int>> openingIndex =
        new Dictionary<string, List<int>>();
void Start()
{
    Debug.Log("QuranSearchIndex Start called. Waiting for DatabaseManager.");
}
public void InitializeAfterDatabaseReady()
{
    Debug.Log("QuranSearchIndex received database ready signal.");

    if (isLoaded)
        return;

    if (databaseManager == null)
        databaseManager = GetComponent<DatabaseManager>();

    if (databaseManager == null)
    {
        Debug.LogError("DatabaseManager not found for QuranSearchIndex!");
        return;
    }

    LoadQuranIntoMemory();

    //SearchInCandidateSurahs("الم");
//SearchResult test = SearchInCandidateSurahs("ذلك الكتاب لا ريب فيه");

//Debug.Log("TEST Confirmed: " + test.hasMatch +
       //   " Surah: " + test.surah +
       //   " Ayah: " + test.ayah);
}

    private void LoadQuranIntoMemory()
    {
        allAyahs = databaseManager.GetAllAyahs();

        Debug.Log("QuranSearchIndex Loaded: " + allAyahs.Count + " ayahs");

        isLoaded = true;

        BuildOpeningIndex();
    }

    public SearchResult Search(string recognizedText)
    {
        SearchResult bestResult = new SearchResult();

        if (!isLoaded)
        {
            Debug.LogWarning("QuranSearchIndex not loaded yet!");
            return bestResult;
        }

        string normalizedInput = PrayerTextNormalizer.Clean(recognizedText);

        foreach (var ayah in allAyahs)
        {
            string normalizedAyah = PrayerTextNormalizer.Clean(ayah.plainText);

            if (normalizedAyah.Contains(normalizedInput))
            {
                bestResult.hasMatch = true;
                bestResult.surah = ayah.surah;
                bestResult.ayah = ayah.ayah;
bestResult.displayText = RemoveBasmalaFromDisplay(ayah.displayText);
                return bestResult;
            }
        }

        return bestResult;
    }

  private void BuildOpeningIndex()
{
    openingIndex.Clear();

    HashSet<int> processedSurahs = new HashSet<int>();

    foreach (var ayah in allAyahs)
    {
        if (processedSurahs.Contains(ayah.surah))
            continue;

        // في داتابيسك: الآية 1 غالبًا هي البسملة
        // نستثني سورة التوبة لأنها لا تبدأ بالبسملة
        if (ayah.surah != 9 && ayah.ayah == 1)
            continue;

        string normalizedOpening = PrayerTextNormalizer.Clean(ayah.plainText);

        processedSurahs.Add(ayah.surah);

        AddOpeningKey(normalizedOpening, ayah.surah, 1);
        AddOpeningKey(normalizedOpening, ayah.surah, 2);
        AddOpeningKey(normalizedOpening, ayah.surah, 3);
        AddOpeningKey(normalizedOpening, ayah.surah, 4);
    }

    Debug.Log("Opening Index Built. Keys count: " + openingIndex.Count);

   // foreach (var pair in openingIndex)
   // {
   //     Debug.Log("Opening Key: [" + pair.Key + "] => Surahs: " + string.Join(",", pair.Value));
    //}
}

    private void AddOpeningKey(string openingText, int surahNumber, int wordCount)
    {
        string[] words = openingText.Split(' ');

        if (words.Length < wordCount)
            return;

        string key = string.Join(" ", words, 0, wordCount);

        if (!openingIndex.ContainsKey(key))
            openingIndex[key] = new List<int>();

        if (!openingIndex[key].Contains(surahNumber))
            openingIndex[key].Add(surahNumber);
    }
private bool IsDisjointLettersOpening(string text, out List<int> surahs)
{
    surahs = new List<int>();

    switch (text)
    {
        case "الم":
            surahs.AddRange(new List<int> { 2, 3, 29, 30, 31, 32 });
            return true;

        case "المص":
            surahs.Add(7);
            return true;

        case "الر":
            surahs.AddRange(new List<int> { 10, 11, 12, 14, 15 });
            return true;

        case "المر":
            surahs.Add(13);
            return true;

        case "كهيعص":
            surahs.Add(19);
            return true;

        case "طه":
            surahs.Add(20);
            return true;

        case "طسم":
            surahs.AddRange(new List<int> { 26, 28 });
            return true;

        case "طس":
            surahs.Add(27);
            return true;

        case "يس":
            surahs.Add(36);
            return true;

        case "ص":
            surahs.Add(38);
            return true;

        case "حم":
            surahs.AddRange(new List<int> { 40, 41, 42, 43, 44, 45, 46 });
            return true;

        case "حم عسق":
            surahs.Add(42);
            return true;

        case "ق":
            surahs.Add(50);
            return true;

        case "ن":
            surahs.Add(68);
            return true;
    }

    return false;
}

public List<int> GetCandidateSurahs(string recognizedText)
{
    List<int> candidates = new List<int>();

    string normalizedInput =
        PrayerTextNormalizer.Clean(recognizedText);

    if (IsDisjointLettersOpening(normalizedInput, out List<int> specialCandidates))
{
    Debug.Log("Disjoint Letters Opening Detected: " + normalizedInput);
    return specialCandidates;
/*
    Debug.Log("Candidate Surahs Count: " + specialCandidates.Count);
    foreach (int surah in specialCandidates)
      Debug.Log("Candidate Surah: " + surah);

    */
}

    foreach (var pair in openingIndex)
    {
        string openingKey = pair.Key;

        if (normalizedInput.StartsWith(openingKey) ||
            openingKey.StartsWith(normalizedInput))
        {
            candidates.AddRange(pair.Value);
        }
    }

    candidates = new List<int>(new HashSet<int>(candidates));

    Debug.Log("Candidate Surahs Count: " + candidates.Count);

    foreach (int surah in candidates)
    {
        Debug.Log("Candidate Surah: " + surah);
    }

    return candidates;
}



public void ResetPendingCandidates()
{
    pendingCandidateSurahs.Clear();
    hasPendingCandidates = false;
    Debug.Log("QuranSearchIndex pending candidates reset.");
}


private List<int> GetShortSurahCandidates(string normalizedInput)
{
    List<int> candidates = new List<int>();

    foreach (var ayah in allAyahs)
    {
        if (!shortSurahPriority.Contains(ayah.surah))
            continue;

        // السور القصيرة غالبًا تبدأ من أولها، فنبحث في أول آيتين فقط
        if (ayah.ayah > 2)
            continue;

        string normalizedAyah = PrayerTextNormalizer.Clean(ayah.plainText);

        if (normalizedAyah.Contains(normalizedInput) ||
            IsWordOverlapMatch(normalizedInput, normalizedAyah, 2))
        {
            if (!candidates.Contains(ayah.surah))
                candidates.Add(ayah.surah);
        }
    }

    return candidates;
}

public SearchResult SearchInCandidateSurahs(string recognizedText)
{
    SearchResult bestResult = new SearchResult();

    if (!isLoaded)
    {
        Debug.LogWarning("QuranSearchIndex not loaded yet!");
        return bestResult;
    }

    string normalizedInput = PrayerTextNormalizer.Clean(recognizedText);
    string[] inputWords = normalizedInput.Split(' ');

if (!hasPendingCandidates && inputWords.Length < 3)
{
    Debug.Log("Waiting for more words before starting surah detection.");
    return bestResult;
}


// أولوية للسور القصيرة الشائعة بعد الفاتحة
List<int> shortCandidates = GetShortSurahCandidates(normalizedInput);

if (shortCandidates.Count > 0 && !hasPendingCandidates)
{
    pendingCandidateSurahs = shortCandidates;
    hasPendingCandidates = true;

    Debug.Log("Short surah candidate stored. Waiting for confirmation.");

    return bestResult;
}
// إذا عندنا سور مرشحة من قراءة سابقة مثل "الم"
// نبحث الآن داخلها فقط لتأكيد السورة
if (hasPendingCandidates)
{
    foreach (var ayah in allAyahs)
    {
        if (!pendingCandidateSurahs.Contains(ayah.surah))
            continue;

        string normalizedAyah = PrayerTextNormalizer.Clean(ayah.plainText);

        string inputNoSpaces = normalizedInput.Replace(" ", "");
        string ayahNoSpaces = normalizedAyah.Replace(" ", "");

        if (normalizedAyah.Contains(normalizedInput) ||
            normalizedInput.Contains(normalizedAyah) ||
            ayahNoSpaces.Contains(inputNoSpaces) ||
            inputNoSpaces.Contains(ayahNoSpaces) ||
            IsWordOverlapMatch(normalizedInput, normalizedAyah, 2))
        {
            bestResult.hasMatch = true;
            bestResult.surah = ayah.surah;



int firstRealAyah = GetFirstRealAyahNumber(ayah.surah);

bestResult.ayah = ayah.ayah;
bestResult.displayText = GetAyahRangeText(
    ayah.surah,
    firstRealAyah,
    ayah.ayah
);

            Debug.Log($"Pending Candidate Confirmed: Surah {ayah.surah}, Ayah {ayah.ayah}");
            Debug.Log("Matched Input: " + normalizedInput);
            Debug.Log("Matched Ayah: " + normalizedAyah);
            Debug.Log("DEBUG Surah: " + ayah.surah);


            hasPendingCandidates = false;
            pendingCandidateSurahs.Clear();

            return bestResult;
        }
    }

   // Debug.Log("Pending candidates exist, but no confirmation yet.");
    return bestResult;
}

    List<int> candidates = GetCandidateSurahs(normalizedInput);


    // إذا عندنا أكثر من سورة محتملة
// لا نقفل مباشرة
if (candidates.Count >= 1){
    pendingCandidateSurahs = candidates;
    hasPendingCandidates = true;

    //Debug.Log("Pending candidate surahs stored.");

    return bestResult;
}

   if (candidates.Count == 0)
{
    Debug.Log("No candidate surahs found. Waiting for clearer Quran input.");
    return bestResult;
}
    foreach (var ayah in allAyahs)
    {
        if (!candidates.Contains(ayah.surah))
            continue;

        string normalizedAyah = PrayerTextNormalizer.Clean(ayah.plainText);

        if (normalizedAyah.Contains(normalizedInput))
        {
            bestResult.hasMatch = true;
            bestResult.surah = ayah.surah;
  





int firstRealAyah = GetFirstRealAyahNumber(ayah.surah);

if (ayah.surah == 1)
{
    // الفاتحة نخليها زي قبل
    bestResult.ayah = ayah.ayah;
    bestResult.displayText = ayah.displayText;
}
else if (ayah.ayah > firstRealAyah)
{
    // إذا تعرفنا متأخر، نعرض من أول السورة حتى الآية الحالية
    bestResult.ayah = firstRealAyah;

    bestResult.displayText = GetAyahRangeText(
        ayah.surah,
        firstRealAyah,
        ayah.ayah
    );
}
else
{
    bestResult.ayah = ayah.ayah;
    bestResult.displayText = ayah.displayText;
}






            Debug.Log($"Candidate Search Match: Surah {ayah.surah}, Ayah {ayah.ayah}");

            return bestResult;
        }
    }

    return bestResult;
}



private bool IsWordOverlapMatch(string input, string ayahText, int minimumMatchedWords)
{
    string[] inputWords = input.Split(' ');
    int matchedWords = 0;

    foreach (string word in inputWords)
    {
        if (word.Length < 3)
            continue;

        if (ayahText.Contains(word))
            matchedWords++;
    }

    return matchedWords >= minimumMatchedWords;
}

private string RemoveBasmalaFromDisplay(string displayText)
{
    if (string.IsNullOrWhiteSpace(displayText))
        return displayText;

    string normalized = PrayerTextNormalizer.Clean(displayText);

    if (!normalized.StartsWith("بسم الله الرحمن الرحيم"))
        return displayText.Trim();

    string[] originalWords = displayText.Split(' ');
    string[] normalizedWords = normalized.Split(' ');

    if (normalizedWords.Length >= 4 &&
        normalizedWords[0] == "بسم" &&
        normalizedWords[1] == "الله" &&
        normalizedWords[2] == "الرحمن" &&
        normalizedWords[3] == "الرحيم")
    {
        if (originalWords.Length <= 4)
            return "";

        return string.Join(" ", originalWords, 4, originalWords.Length - 4).Trim();
    }

    return displayText.Trim();
}


private string GetAyahRangeText(int surahNumber, int fromAyah, int toAyah)
{
    List<string> texts = new List<string>();

    for (int ayah = fromAyah; ayah <= toAyah; ayah++)
    {
        string text = databaseManager.GetAyahTextIfExists(surahNumber, ayah);
if (!string.IsNullOrWhiteSpace(text))
    texts.Add(RemoveBasmalaFromDisplay(text));
    }

    return string.Join("\n", texts);
}
private int GetFirstRealAyahNumber(int surahNumber)
{
    return 1;
}
    public struct SearchResult
    {
        public bool hasMatch;
        public int surah;
        public int ayah;
        public string displayText;
    }
}