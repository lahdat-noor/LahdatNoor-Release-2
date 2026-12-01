using UnityEngine;
using RTLTMPro;

public class SurahReadingCardUI : MonoBehaviour
{
    [Header("Reading Display")]
    [SerializeField] private RTLTextMeshPro surahNameText;
    [SerializeField] private RTLTextMeshPro ayahRangeText;
    [SerializeField] private SurahPickerUI surahPickerUI;
    // Data that belongs specifically to this reading card.

    [Header("Read Only Controls")]
    [SerializeField] private GameObject editButton;
    [SerializeField] private GameObject deleteButton;

    private bool isReadOnly = false;
    public int SurahNumber { get; private set; }
    public string SurahName { get; private set; }

    public int StartAyah { get; private set; }
    public int EndAyah { get; private set; }

    public bool IsFullSurah { get; private set; }

    public string ChainId { get; private set; }
    public int? ChainOrder { get; private set; }
    /// <summary>
    /// Gives this reading card access to the Surah picker in the current scene.
    /// </summary>
    public void SetSurahPickerUI(SurahPickerUI pickerUI)
    {
        surahPickerUI = pickerUI;
    }
    /// <summary>
    /// Opens Edit mode for this specific reading card.
    /// </summary>
    /// 
    public void EditThisReading()
    {
        if (isReadOnly)
            return;

        if (surahPickerUI == null)
            return;

        surahPickerUI.OpenReadingCardForEdit(this);
    }
    /// <summary>
    /// Stores and displays the reading represented by this card.
    /// </summary>
    public void Setup(
        int surahNumber,
        string surahName,
        int startAyah,
        int endAyah,
        bool isFullSurah
    )
    {
        SurahNumber = surahNumber;
        SurahName = surahName;

        StartAyah = startAyah;
        EndAyah = endAyah;

        IsFullSurah = isFullSurah;
        if (string.IsNullOrWhiteSpace(ChainId))
        {
            ChainId = null;
            ChainOrder = null;
        }

        if (surahNameText != null)
            surahNameText.text = "”Ê—… " + SurahName;

        if (ayahRangeText != null)
        {
            ayahRangeText.text = IsFullSurah
                ? "«·”Ê—… ﬂ«„·…"
                : "„‰ «·¬Ì… " + StartAyah + " ≈·Ï «·¬Ì… " + EndAyah;
        }
    }

    public void SetReadOnly(bool readOnly)
    {
        isReadOnly = readOnly;

        if (editButton != null)
            editButton.SetActive(!readOnly);

        if (deleteButton != null)
            deleteButton.SetActive(!readOnly);
    }
    public void SetContinuousChain(
     string chainId,
     int? chainOrder)
    {
        ChainId = chainId;
        ChainOrder = chainOrder;
    }


}