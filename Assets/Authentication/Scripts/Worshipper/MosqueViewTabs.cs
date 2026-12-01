using System;
using UnityEngine;
using UnityEngine.UI;

public class MosqueViewTabs : MonoBehaviour
{
    public enum ViewMode { List, Map }

    [Header("Buttons")]
    [SerializeField] private Button listButton;
    [SerializeField] private Button mapButton;

    [Header("Button Texts (RTL TMP)")]
    [SerializeField] private RTLTMPro.RTLTextMeshPro listText;
    [SerializeField] private RTLTMPro.RTLTextMeshPro mapText;

    [Header("Button Icons")]
    [SerializeField] private Image listIcon;
    [SerializeField] private Image mapIcon;

    [Header("Containers / Panels")]
    [SerializeField] private GameObject listContainer;
    [SerializeField] private GameObject mapContainer;

    [Header("Tab Colors (Theme)")]
    [SerializeField] private Color selectedBackground = new Color32(113, 58, 70, 255); // ⁄‰«»Ì
    [SerializeField] private Color normalBackground = new Color32(255, 255, 255, 0);   // ‘›«›
    [SerializeField] private Color selectedContentColor = new Color32(255, 245, 243, 255); // √»Ì÷ / ›« Õ
    [SerializeField] private Color normalContentColor = new Color32(113, 58, 70, 255);     // ⁄‰«»Ì / œ«ﬂ‰

    private ViewMode currentView = ViewMode.List;

    public ViewMode CurrentView => currentView;

    private void Awake()
    {
        if (listButton != null) listButton.onClick.AddListener(() => SelectView(ViewMode.List));
        if (mapButton != null) mapButton.onClick.AddListener(() => SelectView(ViewMode.Map));
    }

    private void Start()
    {
        SelectView(ViewMode.List);
    }

    private void OnEnable()
    {
        SelectView(currentView);
    }

    public void SelectView(ViewMode mode)
    {
        currentView = mode;

        // 1.  »œÌ· Õ«·… «·√“—«— Ê«·√·Ê«‰
        if (listButton != null && listText != null)
        {
            UpdateTab(listButton, listText, listIcon, mode == ViewMode.List);
        }

        if (mapButton != null && mapText != null)
        {
            UpdateTab(mapButton, mapText, mapIcon, mode == ViewMode.Map);
        }

        // 2. ≈ŸÂ«— Ê≈Œ›«¡ «·Õ«ÊÌ« 
        if (listContainer != null) listContainer.SetActive(mode == ViewMode.List);
        if (mapContainer != null) mapContainer.SetActive(mode == ViewMode.Map);
    }

    private void UpdateTab(Button button, RTLTMPro.RTLTextMeshPro text, Image icon, bool isSelected)
    {
        if (button != null && button.image != null)
        {
            button.image.color = isSelected ? selectedBackground : normalBackground;
        }

        if (text != null)
        {
            text.color = isSelected ? selectedContentColor : normalContentColor;
        }

        if (icon != null)
        {
            icon.color = isSelected ? selectedContentColor : normalContentColor;
        }
    }
}