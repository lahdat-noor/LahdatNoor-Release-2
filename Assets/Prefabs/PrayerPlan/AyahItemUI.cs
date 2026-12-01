using UnityEngine;
using RTLTMPro;

public class AyahItemUI : MonoBehaviour
{
    [Header("Ayah Display")]
    [SerializeField] private RTLTextMeshPro ayahNumberText;
    [SerializeField] private RTLTextMeshPro ayahText;
    [SerializeField] private GameObject selectedRangeIndicator;

    private int ayahNumber;

    public int AyahNumber => ayahNumber;

    /// <summary>
    /// Sets the Ayah number and text.
    /// </summary>
    public void Setup(int number, string text)
    {
        ayahNumber = number;

        if (ayahNumberText != null)
            ayahNumberText.text = number.ToString();

        if (ayahText != null)
            ayahText.text = text;

        SetSelected(false);
    }

    /// <summary>
    /// Shows or hides the selected range highlight.
    /// </summary>
    public void SetSelected(bool isSelected)
    {
        if (selectedRangeIndicator != null)
            selectedRangeIndicator.SetActive(isSelected);
    }
}