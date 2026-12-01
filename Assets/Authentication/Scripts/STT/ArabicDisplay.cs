using RTLTMPro;
using TMPro;
using UnityEngine;

/// <summary>
/// Renders retained canonical captions and a separately leased transient overlay.
/// Recognition/admission belongs to upstream components. Hiding an overlay must not
/// fabricate Quran progress or automatically resurrect a previously hidden caption.
/// </summary>
public class ArabicDisplay : MonoBehaviour
{
    [Header("Required Components")]
    // 1. تم حذف متغير: public ImamSTT sttManager;
    public RTLTextMeshPro arabicText;

    [Header("Settings")]
    public int maxWords = 20; // عدد الكلمات في "الصفحة" الواحدة

    [Range(0.05f, 1f)]
    public float minimumPageDisplaySeconds = 0.15f;

    private string[] pendingQuranWords = System.Array.Empty<string>();
    private int pageStart;
    private int pageSize;
    private string presentedPage = "";
    private int presentedPageStart = -1;
    private float pageReadyAt;
    private int pageChangedFrame;
    private bool quranPaused;
    private bool confirmedContentMode;
    private RTLTextMeshPro transientText;
    private readonly WorshipperPhraseLease phraseLease = new WorshipperPhraseLease();
    private bool restoreQuranEnabled;
    [Header("Quran Synchronization Indicator")]
    [SerializeField] private GameObject synchronizationHeader;
    [SerializeField] private RTLTextMeshPro synchronizationLabel;
    [SerializeField] private RectTransform synchronizationIcon;
    private Vector2 synchronizationHeaderPosition;

    private string lastPartialText = "";
    private string finalizedText = ""; // المخزن الكامل لكل ما قاله المستخدم في الجلسة الحالية

    void Awake()
    {
        if (arabicText == null)
            arabicText = GetComponent<RTLTextMeshPro>();
        if (synchronizationHeader != null)
        {
            synchronizationHeaderPosition = ((RectTransform)synchronizationHeader.transform).anchoredPosition;
            synchronizationHeader.SetActive(false);
        }
    }

    void Start()
    {
        // --- تحميل الإعدادات المحفوظة من مشهد الإعدادات ---

        // 1. تحميل حجم الخط (إذا لم يجد شيئاً سيضع 40 كحجم افتراضي)
        if (PlayerPrefs.HasKey("SavedFontSize"))
        {
            float savedSize = PlayerPrefs.GetFloat("SavedFontSize");
            if (arabicText != null) arabicText.fontSize = savedSize;
        }

        // 2. تحميل لون الخط
        if (PlayerPrefs.HasKey("SavedFontColor"))
        {
            string savedHex = PlayerPrefs.GetString("SavedFontColor");
            if (ColorUtility.TryParseHtmlString(savedHex, out Color loadedColor))
            {
                if (arabicText != null) arabicText.color = loadedColor;
            }
        }
    }

    // 2. تم حذف دالة Update() بالكامل لأنها كانت تراقب سكربت الإمام بشكل مباشر

    // 3. أضفنا هذه الدالة كبديل لـ Update، لكي تستقبل النص الجزئي من الشبكة (أو أي مكان آخر) مستقبلاً
    public void UpdatePartialText(string currentPartial)
    {
        DismissTransientText();
        confirmedContentMode = false;
        quranPaused = true;
        presentedPage = "";
        if (!string.IsNullOrEmpty(currentPartial) && currentPartial != lastPartialText)
        {
            UpdateScreenText(currentPartial);
            lastPartialText = currentPartial;
        }
    }

    // Receives the receiver's cumulative Quran text, never individual deltas.
    public void UpdateQuranText(string accumulatedText)
    {
        DismissTransientText();
        confirmedContentMode = false;
        if (arabicText == null || string.IsNullOrWhiteSpace(accumulatedText)) return;
        string[] words = accumulatedText.Split(new char[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
        // A replaced stream starts a new presentation; normal updates only append.
        bool extendsPending = words.Length >= pendingQuranWords.Length;
        for (int i = 0; extendsPending && i < pendingQuranWords.Length; i++)
            extendsPending = words[i] == pendingQuranWords[i];
        if (!extendsPending) CancelPendingQuran();
        if (pendingQuranWords.Length == 0) pageSize = Mathf.Max(1, maxWords);
        pendingQuranWords = words;
        lastPartialText = "";
        quranPaused = false;
        PresentQuranPage();
    }

    private void LateUpdate()
    {
        UpdateSynchronizationLayout();
        if (phraseLease.Expire(phraseLease.Token, Time.unscaledTimeAsDouble))
        {
            // No old Quran resurrection after a movement. A newer accepted
            // Quran update already cancels this lease and cannot be erased.
            restoreQuranEnabled = false;
            HideTransientRenderer();
        }
        if (confirmedContentMode) return; // RC1 pages only change on accepted content.
        if (quranPaused || pendingQuranWords.Length == 0 || arabicText == null) return;
        // Never skip a page, even when many network callbacks run in one frame.
        if (pageStart + pageSize < pendingQuranWords.Length
            && Time.frameCount > pageChangedFrame && Time.unscaledTime >= pageReadyAt)
        {
            pageStart += pageSize;
            PresentQuranPage();
        }
    }

    private void PresentQuranPage()
    {
        int count = Mathf.Min(pageSize, pendingQuranWords.Length - pageStart);
        string text = string.Join(" ", pendingQuranWords, pageStart, count);
        if (confirmedContentMode) text = text.TrimStart('\r', '\n');
        if (text == presentedPage && pageStart == presentedPageStart) return;
        presentedPage = text;
        presentedPageStart = pageStart;
        arabicText.text = text;
        arabicText.ForceMeshUpdate();
        pageChangedFrame = Time.frameCount;
        pageReadyAt = Time.unscaledTime + Mathf.Clamp(minimumPageDisplaySeconds, 0.05f, 1f);
    }

    private void CancelPendingQuran()
    {
        pendingQuranWords = System.Array.Empty<string>();
        pageStart = 0;
        presentedPage = "";
        quranPaused = false;
    }

    private void OnDisable()
    {
        SetSynchronizationUncertain(false);
        DismissTransientText();
        CancelPendingQuran();
    }

    // RC1 entry point. Keep the legacy public methods and timer behavior for
    // other scenes. This path retains confirmed content and uses the existing
    // fixed-word pages, without timed catch-up or canonical future text.
    /// <summary>
    /// Presents the receiver's accepted cumulative canonical text and supersedes transient content.
    /// Only an actual accepted Quran update re-enables Quran presentation after a movement alert.
    /// </summary>
    public void UpdateConfirmedQuranText(string confirmedText)
    {
        if (arabicText == null) return;
        // A newer accepted Quran display owns the area immediately. Clearing
        // the lease invalidates every older phrase timer without losing Quran.
        DismissTransientText();
        restoreQuranEnabled = true;
        arabicText.enabled = true;
        confirmedContentMode = true;
        quranPaused = false;
        lastPartialText = "";
        // Keep NBSP-bound ending markers attached to their final words. Newlines
        // from disjoint observed spans remain in the presented string.
        pendingQuranWords = (confirmedText ?? "").Replace("\n", " \n")
            .Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
        pageSize = Mathf.Max(1, maxWords);
        // Select the page containing the latest confirmed content immediately.
        // No timer replays historical pages after live recitation has moved on.
        pageStart = pendingQuranWords.Length == 0 ? 0 : ((pendingQuranWords.Length - 1) / pageSize) * pageSize;
        PresentQuranPage();
    }

    // Independent status layer: never changes Quran, pagination or phrase leases.
    public void SetSynchronizationUncertain(bool uncertain)
    {
        if (synchronizationHeader != null) synchronizationHeader.SetActive(uncertain);
        UpdateSynchronizationLayout();
    }

    private void UpdateSynchronizationLayout()
    {
        if (synchronizationHeader == null || !synchronizationHeader.activeSelf || arabicText == null) return;
        // Inspector-configured child positions and sizes are authoritative.
        // Keep the whole icon/label group above both the text area and any
        // actual glyph overflow when the user's main font size changes.
        if (arabicText.havePropertiesChanged) arabicText.ForceMeshUpdate(true);
        float renderedTop = arabicText.textBounds.max.y;
        if (transientText != null && transientText.enabled)
        {
            if (transientText.havePropertiesChanged) transientText.ForceMeshUpdate(true);
            renderedTop = Mathf.Max(renderedTop, transientText.textBounds.max.y);
        }
        float overflow = Mathf.Max(0f, renderedTop - arabicText.rectTransform.rect.yMax);
        ((RectTransform)synchronizationHeader.transform).anchoredPosition = new Vector2(synchronizationHeaderPosition.x, synchronizationHeaderPosition.y + overflow);
    }

    public void ShowStandaloneBasmala(string text)
    {
        ShowTransientText(text, false);
    }

    // Authoritative snapshots, including replaceable provisional suffixes. The full transcript belongs to display state; this
    // overlay shows the latest existing-size word page, with TMP page overflow
    // containment. No Quran buffer, Inspector layout or status flag is changed.
    /// <summary>
    /// Shows the latest page of an admitted cumulative DUA or General Speech snapshot.
    /// This shared renderer does not merge packets or decide transcript lifetime.
    /// </summary>
    public void ShowQunootTranscript(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        string[] words = text.Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries);
        int size = Mathf.Max(1, maxWords);
        int start = ((words.Length - 1) / size) * size;
        ShowTransientText(string.Join(" ", words, start, words.Length - start), false);
        if (transientText == null) return;
        transientText.overflowMode = TextOverflowModes.Page;
        transientText.ForceMeshUpdate();
        transientText.pageToDisplay = Mathf.Max(1, transientText.textInfo.pageCount);
    }

    public void ShowTemporaryPrayerPhrase(string text)
    {
        ShowTransientText(text, true);
    }

    // The receiver retains ownership when it renders a DUA snapshot. A late
    // END must not dismiss a newer movement/speech lease or restore old Quran.
    public long CurrentTransientLeaseToken => phraseLease.Token;

    /// <summary>
    /// Dismisses only the transient lease owned by the matching admitted DUA transcript.
    /// A delayed END cannot hide newer speech/movement or re-enable retained Quran text.
    /// </summary>
    public void DismissDuaTranscript(long ownedToken)
    {
        if (!phraseLease.Active || phraseLease.Token != ownedToken) return;
        restoreQuranEnabled = false;
        DismissTransientText();
    }

    // Called only when the receiver's current General Speech snapshot expires.
    // Do not clear or resurrect Quran content underneath the speech overlay.
    public void ClearGeneralSpeechCaption()
    {
        restoreQuranEnabled = false;
        DismissTransientText();
    }

    private void ShowTransientText(string text, bool timed)
    {
        if (arabicText == null || string.IsNullOrWhiteSpace(text)) return;
        EnsureTransientRenderer();
        if (!phraseLease.Active) restoreQuranEnabled = arabicText.enabled;
        phraseLease.Show(Time.unscaledTimeAsDouble, timed);
        CopyTransientStyle(); // Includes the user's current size and color.
        transientText.text = text;
        transientText.enabled = true;
        transientText.ForceMeshUpdate();
        // A separate temporary overlay occupies the existing text region. The
        // Quran renderer's text, buffer, and page position remain untouched.
        arabicText.enabled = false;
    }

    private void EnsureTransientRenderer()
    {
        if (transientText != null) return;
        var overlay = new GameObject("Worshipper temporary text", typeof(RectTransform), typeof(CanvasRenderer));
        overlay.layer = arabicText.gameObject.layer;
        var rect = (RectTransform)overlay.transform;
        var source = arabicText.rectTransform;
        rect.SetParent(source.parent, false);
        rect.SetSiblingIndex(source.GetSiblingIndex() + 1);
        rect.anchorMin = source.anchorMin;
        rect.anchorMax = source.anchorMax;
        rect.pivot = source.pivot;
        rect.sizeDelta = source.sizeDelta;
        rect.anchoredPosition3D = source.anchoredPosition3D;
        rect.localRotation = source.localRotation;
        rect.localScale = source.localScale;
        transientText = overlay.AddComponent<RTLTextMeshPro>();
        transientText.raycastTarget = false;
        transientText.enabled = false;
    }

    private void CopyTransientStyle()
    {
        transientText.font = arabicText.font;
        transientText.fontSharedMaterial = arabicText.fontSharedMaterial;
        transientText.fontSize = arabicText.fontSize;
        transientText.enableAutoSizing = arabicText.enableAutoSizing;
        transientText.fontSizeMin = arabicText.fontSizeMin;
        transientText.fontSizeMax = arabicText.fontSizeMax;
        transientText.color = arabicText.color;
        transientText.fontStyle = arabicText.fontStyle;
        transientText.fontWeight = arabicText.fontWeight;
        transientText.alignment = arabicText.alignment;
        transientText.characterSpacing = arabicText.characterSpacing;
        transientText.wordSpacing = arabicText.wordSpacing;
        transientText.lineSpacing = arabicText.lineSpacing;
        transientText.paragraphSpacing = arabicText.paragraphSpacing;
        transientText.margin = arabicText.margin;
        transientText.textWrappingMode = arabicText.textWrappingMode;
        transientText.overflowMode = arabicText.overflowMode;
        transientText.pageToDisplay = 1;
        transientText.PreserveNumbers = arabicText.PreserveNumbers;
        transientText.Farsi = arabicText.Farsi;
        transientText.ForceFix = arabicText.ForceFix;
        transientText.FixTags = arabicText.FixTags;
        transientText.richText = false; // Spoken content cannot supply UI markup.
    }

    private void DismissTransientText()
    {
        bool wasActive = phraseLease.Active;
        phraseLease.Clear();
        if (wasActive) HideTransientRenderer();
    }

    private void HideTransientRenderer()
    {
        if (transientText != null) { transientText.text = ""; transientText.enabled = false; }
        if (arabicText != null) arabicText.enabled = restoreQuranEnabled;
    }

    private void OnDestroy()
    {
        DismissTransientText();
        if (transientText != null) Destroy(transientText.gameObject);
    }

    public void OnFinalText(string text)
    {
        DismissTransientText();
        confirmedContentMode = false;
        CancelPendingQuran();
        if (arabicText == null || string.IsNullOrEmpty(text)) return;

        // إضافة النص النهائي للمخزن
        finalizedText = (finalizedText + " " + text).Trim();

        // تحديث الشاشة بدون نص جزئي إضافي
        UpdateScreenText("");

        lastPartialText = "";
    }

    private void UpdateScreenText(string partialText)
    {
        string combinedText = (finalizedText + " " + partialText).Trim();

        string[] allWords = combinedText.Split(new char[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);
        int totalWords = allWords.Length;

        if (totalWords == 0)
        {
            arabicText.text = "";
            return;
        }

        int wordsToSkip = ((totalWords - 1) / maxWords) * maxWords;

        string currentPageText = "";
        for (int i = wordsToSkip; i < totalWords; i++)
        {
            currentPageText += allWords[i] + " ";
        }

        arabicText.text = currentPageText.Trim();
        arabicText.ForceMeshUpdate();
    }

    public void ClearTextData()
    {
        DismissTransientText();
        confirmedContentMode = false;
        CancelPendingQuran();
        finalizedText = "";
        lastPartialText = "";
        if (arabicText != null)
        {
            arabicText.text = "";
        }
    }

    public void ShowError(string errorMsg)
    {
        DismissTransientText();
        confirmedContentMode = false;
        CancelPendingQuran();
        if (arabicText != null)
        {
            arabicText.text = errorMsg;
            arabicText.ForceMeshUpdate();
        }
    }
}
