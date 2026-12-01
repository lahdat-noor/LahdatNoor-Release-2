using UnityEngine;
using RTLTMPro;
public class SurahItemUI : MonoBehaviour
{

    [Header("Surah Display")]
    [SerializeField] private RTLTextMeshPro surahNameText;
    [SerializeField] private RTLTextMeshPro surahNumberText;
    [SerializeField] private GameObject selectedIcon;
    [SerializeField] private RTLTMPro.RTLTextMeshPro statusText;


    // Information stored for this Surah item.
    private int surahNumber;
    private string surahName;
    public int SurahNumber => surahNumber;
    public string SurahName => surahName;
    private bool isDisabled = false;

    // Reference to the Surah picker that created this item.
    private SurahPickerUI pickerUI;

    /// <summary>
    /// Sets the Surah number, name, and picker reference.
    /// </summary>
    /// 
    /// 
    /// 
    public void Setup(
        int number,
        string name,
        SurahPickerUI picker
    )


    {
        surahNumber = number;
        surahName = name;
        pickerUI = picker;

        if (surahNameText != null)
            surahNameText.text = surahName;

        if (surahNumberText != null)
            surahNumberText.text = surahNumber.ToString();

        // Every item starts as not selected.
        SetSelected(false);
    }

    /// <summary>
    /// Called when the Imam clicks this Surah item.
    /// </summary>
    public void OnItemClicked()

    {
        if (isDisabled)
            return; 
        if (pickerUI != null)
        {
            pickerUI.SelectSurah(this);
        }
    }
    public void SetDisabled(bool disabled)
    {
        isDisabled = disabled;

        if (selectedIcon != null)
            selectedIcon.SetActive(false);

        if (statusText != null)
        {
            statusText.gameObject.SetActive(disabled);
            statusText.text = disabled ? "„÷«›…  ·ﬁ«∆Ì«" : "";
        }
    }
    /// <summary>
    /// Shows or hides the selection icon.
    /// </summary>
    public void SetSelected(bool isSelected)
    {
        if (selectedIcon != null)
        {
            selectedIcon.SetActive(isSelected);
        }
    }
}