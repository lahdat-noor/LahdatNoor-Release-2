using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;

public class QuranApiManager : MonoBehaviour
{
    // ==========================================
    // 1. القاموس المحلي (Local Cache) - سرعة الصفر!
    // ==========================================
    private Dictionary<string, string> fastCache = new Dictionary<string, string>();

    // طابور المهام الآمن للمسار الرئيسي
    private struct SearchRequest
    {
        public string text;
        public Action<string> callback;
    }
    private Queue<SearchRequest> pendingRequests = new Queue<SearchRequest>();
    private readonly object queueLock = new object();

    void Start()
    {


        fastCache.Add("استووا", "اسْتَوُوا");
        fastCache.Add("استقيموا", "اسْتَقِيمُوا");
        fastCache.Add("اعتدلوا", "اعْتَدِلُوا");

        // أذكار الختام والانتقال
        fastCache.Add("سمع الله لمن حمده", "سَمِعَ اللَّهُ لِمَنْ حَمِدَهُ");
        fastCache.Add("ربنا ولك الحمد", "رَبَّنَا وَلَكَ الْحَمْدُ");
        fastCache.Add("السلام عليكم ورحمة الله", "السَّلَامُ عَلَيْكُمْ وَرَحْمَةُ اللَّهِ");

        // السور الجديدة (بدون ترقيم ومع فصل آيات البقرة)
        fastCache.Add("الم", "الم");
        fastCache.Add("ذلك الكتاب لا ريب فيه", "ذَٰلِكَ الْكِتَابُ لَا رَيْبَ فِيهِ هُدًى لِّلْمُتَّقِينَ");
        fastCache.Add("قل هو الله أحد", "قُلْ هُوَ اللَّهُ أَحَدٌ");
        fastCache.Add("قل أعوذ برب الفلق", "قُلْ أَعُوذُ بِرَبِّ الْفَلَقِ");
        fastCache.Add("قل أعوذ برب الناس", "قُلْ أَعُوذُ بِرَبِّ النَّاسِ");

        fastCache.Add("الله أكبر", "اللَّهُ أَكْبَرُ");
        fastCache.Add("بسم الله الرحمن الرحيم", "بِسْمِ اللَّهِ الرَّحْمَٰنِ الرَّحِيمِ");
        fastCache.Add("الحمد لله رب العالمين", "الْحَمْدُ لِلَّهِ رَبِّ الْعَالَمِينَ");
        fastCache.Add("الرحمن الرحيم", "الرَّحْمَٰنِ الرَّحِيمِ");
        fastCache.Add("مالك يوم الدين", "مَالِكِ يَوْمِ الدِّينِ");
        fastCache.Add("إياك نعبد وإياك نستعين", "إِيَّاكَ نَعْبُدُ وَإِيَّاكَ نَسْتَعِينُ");
        fastCache.Add("اهدنا الصراط المستقيم", "اهْدِنَا الصِّرَاطَ الْمُسْتَقِيمَ");
        fastCache.Add("صراط الذين أنعمت عليهم", "صِرَاطَ الَّذِينَ أَنْعَمْتَ عَلَيْهِمْ");
        fastCache.Add("غير المغضوب عليهم ولا الضالين", "غَيْرِ الْمَغْضُوبِ عَلَيْهِمْ وَلَا الضَّالِّينَ");
        fastCache.Add("آمين", "آمِين");
    }

    void Update()
    {
        lock (queueLock)
        {
            while (pendingRequests.Count > 0)
            {
                SearchRequest req = pendingRequests.Dequeue();
                StartCoroutine(FetchFromAPI(req.text, req.callback));
            }
        }
    }

    // ==========================================
    // 2. الدالة الرئيسية لمعالجة النص (تمت إضافة isFinal)
    // ==========================================
    public void ProcessVerse(string cleanText, bool isFinal, Action<string> onComplete)
    {
        // 1. التحقق من القاموس المحلي يشتغل دايماً (سواء الكلمة نهائية أو لا)
        foreach (var key in fastCache.Keys)
        {
            if (cleanText.Contains(key))
            {
                Debug.Log("<color=green>⚡ [Cache Hit]: تم السحب من الذاكرة المحلية بسرعة الصفر!</color>");
                onComplete(fastCache[key]);
                return;
            }
        }

        // 2. حماية من القصف العشوائي (Rate Limit Protection)
        // لا نرسل الطلب للإنترنت إلا إذا سكت الإمام والكلمة صارت نهائية (isFinal = true)
        if (isFinal)
        {
            lock (queueLock)
            {
                pendingRequests.Enqueue(new SearchRequest { text = cleanText, callback = onComplete });
            }
        }
    }

    // ==========================================
    // 3. الاتصال بالـ API وربطه بالداتابيس
    // ==========================================
    private IEnumerator FetchFromAPI(string textToSearch, Action<string> onComplete)
    {
        string url = $"https://api.alquran.cloud/v1/search/{UnityWebRequest.EscapeURL(textToSearch)}/all/quran-uthmani";

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                QuranApiResponse response = JsonUtility.FromJson<QuranApiResponse>(request.downloadHandler.text);

                if (response != null && response.code == 200 && response.data.matches.Length > 0)
                {
                    int surahNumber = response.data.matches[0].surah.number;
                    int ayahNumber = response.data.matches[0].numberInSurah;
                    string surahName = response.data.matches[0].surah.name;

                    Debug.Log($"<color=cyan>🔍 [Search Success]: الكلمة تنتمي لسورة {surahName} (رقم {surahNumber}، آية {ayahNumber})</color>");

                    DatabaseManager dbManager = FindObjectOfType<DatabaseManager>();
                    if (dbManager != null)
                    {
                        string uthmaniTextFromDB = dbManager.GetAyahText(surahNumber, ayahNumber);

                        if (!string.IsNullOrEmpty(uthmaniTextFromDB))
                        {
                            Debug.Log("<color=yellow>📚 [DB Hit]: تم إرسال الآية من قاعدة البيانات بنجاح.</color>");
                            onComplete(uthmaniTextFromDB);
                        }
                    }
                }
                else
                {
                    // 🛑 FAULT TOLERANCE: تجاهل الأخطاء
                    // Azure أخطأ ولم يجد الآية؟ لا ترسل شيئاً لتجنب تشويه الشاشة!
                    Debug.LogWarning($"⚠️ [Ignored]: الكلمة '{textToSearch}' غير موجودة بالقرآن. تم تجاهلها حمايةً للشاشة.");
                }
            }
            else
            {
                Debug.LogError("API Error (Ignored): " + request.error);
            }
        }
    }

    [Serializable] public class QuranApiResponse { public int code; public string status; public SearchData data; }
    [Serializable] public class SearchData { public int count; public MatchItem[] matches; }
    [Serializable] public class MatchItem { public string text; public SurahInfo surah; public int numberInSurah; }
    [Serializable] public class SurahInfo { public string name; public int number; }
}