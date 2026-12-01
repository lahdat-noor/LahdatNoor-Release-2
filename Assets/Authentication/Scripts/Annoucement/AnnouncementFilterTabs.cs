using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AnnouncementFilterTabs : MonoBehaviour
{
    public enum FilterType { All, Published, Scheduled }

    [Header("Test Settings")]
    [SerializeField] private bool forceShowNoAnnouncementsMessage = false;

    [Header("Buttons")]
    [SerializeField] private Button allButton;
    [SerializeField] private Button publishedButton;
    [SerializeField] private Button scheduledButton;

    [Header("Button Texts")]
    [SerializeField] private RTLTMPro.RTLTextMeshPro allText;
    [SerializeField] private RTLTMPro.RTLTextMeshPro publishedText;
    [SerializeField] private RTLTMPro.RTLTextMeshPro scheduledText;

    [Header("Dynamic Content Parent")]
    [SerializeField] private Transform contentParent;

    [Header("No Announcements Message")]
    [SerializeField] private GameObject noAnnouncementsMessage;

    [Header("Tab Colors (Maroon Theme)")]
    [SerializeField] private Color selectedBackground = new Color32(113, 58, 70, 255);
    [SerializeField] private Color normalBackground = new Color32(255, 255, 255, 0);
    [SerializeField] private Color selectedText = new Color32(255, 245, 243, 255);
    [SerializeField] private Color normalText = new Color32(113, 58, 70, 255);

    private FilterType currentFilter = FilterType.All;

    private void Awake()
    {
        if (allButton != null) allButton.onClick.AddListener(() => SelectFilter(FilterType.All));
        if (publishedButton != null) publishedButton.onClick.AddListener(() => SelectFilter(FilterType.Published));
        if (scheduledButton != null) scheduledButton.onClick.AddListener(() => SelectFilter(FilterType.Scheduled));
    }

    private void Start()
    {
        SortAndRefreshCards();
    }

    private void OnEnable()
    {
        SortAndRefreshCards();
    }

    public void SelectFilter(FilterType selectedFilter)
    {
        currentFilter = selectedFilter;

        if (allButton != null && allText != null) UpdateTab(allButton, allText, selectedFilter == FilterType.All);
        if (publishedButton != null && publishedText != null) UpdateTab(publishedButton, publishedText, selectedFilter == FilterType.Published);
        if (scheduledButton != null && scheduledText != null) UpdateTab(scheduledButton, scheduledText, selectedFilter == FilterType.Scheduled);

        ApplyFilter();
    }

    private void UpdateTab(Button button, RTLTMPro.RTLTextMeshPro text, bool isSelected)
    {
        if (button.image != null) button.image.color = isSelected ? selectedBackground : normalBackground;
        text.color = isSelected ? selectedText : normalText;
    }

    public void SortAndRefreshCards()
    {
        if (contentParent == null) return;

        List<AnnouncementCard> cards = contentParent.GetComponentsInChildren<AnnouncementCard>(true)
            .Where(c => c != null && c.transform.parent == contentParent)
            .ToList();

        cards = cards.OrderByDescending(c => GetFullDateTimeFromCard(c))
                     .ThenByDescending(c => c.AnnouncementId)
                     .ToList();

        for (int i = 0; i < cards.Count; i++)
        {
            cards[i].transform.SetSiblingIndex(i);
        }

        ApplyFilter();
    }

    private DateTime GetFullDateTimeFromCard(AnnouncementCard card)
    {
        if (card == null) return DateTime.MinValue;

        if (!string.IsNullOrEmpty(card.ScheduledDate) &&
            DateTime.TryParse(card.ScheduledDate.Replace(" ص", " AM").Replace(" م", " PM"), out DateTime fullPublishDate))
        {
            return fullPublishDate;
        }

        return card.GetCreationDateTime();
    }

    private void ApplyFilter()
    {
        if (contentParent == null) return;

        AnnouncementCard[] currentCards = contentParent.GetComponentsInChildren<AnnouncementCard>(true);
        int visibleCardsCount = 0;

        foreach (AnnouncementCard card in currentCards)
        {
            if (card == null) continue;

            if (forceShowNoAnnouncementsMessage)
            {
                card.gameObject.SetActive(false);
                continue;
            }

            bool shouldShow = currentFilter == FilterType.All ||
                             (currentFilter == FilterType.Published && card.Status == AnnouncementCard.AnnouncementStatus.Published) ||
                             (currentFilter == FilterType.Scheduled && card.Status == AnnouncementCard.AnnouncementStatus.Scheduled);

            card.gameObject.SetActive(shouldShow);

            if (shouldShow) visibleCardsCount++;
        }

        if (noAnnouncementsMessage != null)
        {
            bool shouldActivate = (visibleCardsCount == 0 || forceShowNoAnnouncementsMessage);
            noAnnouncementsMessage.SetActive(shouldActivate);

            if (shouldActivate)
            {
                var tmpText = noAnnouncementsMessage.GetComponent<TMP_Text>();
                if (tmpText != null)
                {
                    tmpText.text = ArabicSupport.Fix("لا توجد إعلانات متاحة حالياً");
                }
            }
        }
    }
}