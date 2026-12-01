using UnityEngine;

public class AnnouncementNavigator : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject homePanel;
    [SerializeField] private GameObject announcementsPanel;
    [SerializeField] private GameObject announcementDetailsPanel;
    [SerializeField] private GameObject announcementFormPanel;

    [Header("Popups (الواجهات المنبثقة)")]
    [SerializeField] private GameObject datePickerModalPanel;

    [Header("Header Groups")]
    [SerializeField] private GameObject backButton;
    [SerializeField] private GameObject announcementsHeaderGroup;
    [SerializeField] private GameObject announcementDetailsHeaderGroup;

    [Header("Bottom Navigation")]
    [SerializeField] private GameObject bottomNavPanel;

    private void Start()
    {
        if (announcementsPanel != null && announcementsPanel.activeSelf)
        {
            ShowAnnouncementsPanel();
        }
    }

    public void ShowAnnouncementsPanel()
    {
        if (homePanel != null) homePanel.SetActive(false);
        if (announcementsPanel != null) announcementsPanel.SetActive(true);
        if (announcementDetailsPanel != null) announcementDetailsPanel.SetActive(false);
        if (announcementFormPanel != null) announcementFormPanel.SetActive(false);
        if (datePickerModalPanel != null) datePickerModalPanel.SetActive(false);

        if (backButton != null) backButton.SetActive(true);
        if (announcementsHeaderGroup != null) announcementsHeaderGroup.SetActive(true);
        if (announcementDetailsHeaderGroup != null) announcementDetailsHeaderGroup.SetActive(false);

        if (bottomNavPanel != null) bottomNavPanel.SetActive(true);
    }

    public void ShowAnnouncementDetailsPanel()
    {
        if (homePanel != null) homePanel.SetActive(false);
        if (announcementsPanel != null) announcementsPanel.SetActive(false);
        if (announcementDetailsPanel != null) announcementDetailsPanel.SetActive(true);
        if (announcementFormPanel != null) announcementFormPanel.SetActive(false);
        if (datePickerModalPanel != null) datePickerModalPanel.SetActive(false);

        if (backButton != null) backButton.SetActive(true);
        if (announcementsHeaderGroup != null) announcementsHeaderGroup.SetActive(false);
        if (announcementDetailsHeaderGroup != null) announcementDetailsHeaderGroup.SetActive(true);

        if (bottomNavPanel != null) bottomNavPanel.SetActive(false);
    }

    public void ShowAnnouncementFormPanel()
    {
        if (announcementFormPanel != null) announcementFormPanel.SetActive(true);
    }

    public void OpenDatePickerPopup()
    {
        if (datePickerModalPanel != null) datePickerModalPanel.SetActive(true);
    }

    public void CloseDatePickerPopup()
    {
        if (datePickerModalPanel != null) datePickerModalPanel.SetActive(false);
    }

    public void GoBackToHome()
    {
        if (homePanel != null) homePanel.SetActive(true);
        if (announcementsPanel != null) announcementsPanel.SetActive(false);
        if (announcementDetailsPanel != null) announcementDetailsPanel.SetActive(false);
        if (datePickerModalPanel != null) datePickerModalPanel.SetActive(false);
        if (bottomNavPanel != null) bottomNavPanel.SetActive(true);
    }
}