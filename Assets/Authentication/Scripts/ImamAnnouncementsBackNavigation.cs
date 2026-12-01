using UnityEngine;

public class ImamAnnouncementsBackNavigation : MonoBehaviour
{
    [Header("Announcements")]
    [SerializeField] private GameObject announcementsMainPanel;
    [SerializeField] private GameObject requestsPanel;
    [SerializeField] private GameObject announcementFormPanel;
    [SerializeField] private GameObject requestDetailsPanel;

    [Header("Back Button")]
    [SerializeField] private GameObject announcementsBackButton;

    [Header("Existing Navigation")]
    [SerializeField] private SimpleBottomNavigation bottomNavigation;
    [SerializeField] private AnnouncementDetailsView announcementDetailsView;
    [SerializeField] private AnnouncementFormView announcementFormView;

    private void Update()
    {
        // ≈ŸÂ«— «·“— ›ﬁÿ ⁄‰œ„« ÌﬂÊ‰ ﬁ”„ «·≈⁄·«‰«  „› ÊÕ«
        bool showBack =
            announcementsMainPanel != null &&
            announcementsMainPanel.activeInHierarchy;

        if (announcementsBackButton != null &&
            announcementsBackButton.activeSelf != showBack)
        {
            announcementsBackButton.SetActive(showBack);
        }
    }

    public void HandleBack()
    {
        // 1. «·—ÃÊ⁄ „‰ «·›Ê—„ ≈·Ï ﬁ«∆„… «·≈⁄·«‰« 
        if (announcementFormPanel != null &&
            announcementFormPanel.activeInHierarchy)
        {
            if (announcementFormView != null)
                announcementFormView.ClearForm();

            announcementFormPanel.SetActive(false);

            if (requestsPanel != null)
                requestsPanel.SetActive(true);

            return;
        }

        // 2. «·—ÃÊ⁄ „‰  ›«’Ì· «·≈⁄·«‰
        if (requestDetailsPanel != null &&
            requestDetailsPanel.activeInHierarchy)
        {
            if (announcementDetailsView != null)
                announcementDetailsView.GoBackToRequests();

            return;
        }

        // 3. «·—ÃÊ⁄ „‰ ﬁ«∆„… «·≈⁄·«‰«  ≈·Ï Home
        if (requestsPanel != null &&
            requestsPanel.activeInHierarchy)
        {
            if (bottomNavigation != null)
                bottomNavigation.SelectTab(0);
        }
    }
}