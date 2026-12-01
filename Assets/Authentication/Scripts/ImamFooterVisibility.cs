using System.Collections.Generic;
using UnityEngine;

public class ImamFooterVisibility : MonoBehaviour
{
    [Header("Footer")]
    public GameObject footer;

    [Header("Profile Icon")]
    public GameObject profileIcon;
    public GameObject requestFormPanel;
    public GameObject trackingStatusPanel;
    public GameObject profilePanel;

    [Header("Allowed Pages")]
    public GameObject homePanel;
    public GameObject schedulePanel;
    public GameObject announcementsPanel;

    [Header("Other Panels - Hide Footer")]
    public List<GameObject> hiddenPanels = new List<GameObject>();

    private void LateUpdate()
    {
        // لا نؤثر على واجهة المصلي
        if (PlayerPrefs.GetString("role", "") != "Imam")
            return;

        // إظهار أيقونة البروفايل في صفحات الطلب
        if (profileIcon != null &&
            !IsVisible(profilePanel) &&
            (IsVisible(requestFormPanel) ||
             IsVisible(trackingStatusPanel)))
        {
            if (!profileIcon.activeSelf)
                profileIcon.SetActive(true);
        }

        if (footer == null)
            return;

        bool allowedPageOpen =
            IsVisible(homePanel) ||
            IsVisible(schedulePanel) ||
            IsVisible(announcementsPanel);

        bool otherPanelOpen = false;

        foreach (GameObject panel in hiddenPanels)
        {
            if (IsVisible(panel))
            {
                otherPanelOpen = true;
                break;
            }
        }

        bool showFooter = allowedPageOpen && !otherPanelOpen;

        if (footer.activeSelf != showFooter)
            footer.SetActive(showFooter);
    }

    private bool IsVisible(GameObject panel)
    {
        return panel != null && panel.activeInHierarchy;
    }
}