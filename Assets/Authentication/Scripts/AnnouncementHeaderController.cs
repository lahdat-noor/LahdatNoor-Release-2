
using TMPro;
using UnityEngine;

public class AnnouncementHeaderController : MonoBehaviour
{
    [Header("Header Title")]
    [SerializeField] private TMP_Text headerTitle;

    [Header("Announcement Panels")]
    [SerializeField] private GameObject announcementsMainPanel;
    [SerializeField] private GameObject requestsPanel;
    [SerializeField] private GameObject requestDetailsPanel;
    [SerializeField] private GameObject announcementFormPanel;

    [Header("Form Controller")]
    [SerializeField] private AnnouncementFormView formView;

    private string currentTitle = "";

    private void LateUpdate()
    {
        if (headerTitle == null) return;

        string newTitle = "";

        if (announcementsMainPanel != null &&
            announcementsMainPanel.activeInHierarchy)
        {
            if (announcementFormPanel != null &&
                announcementFormPanel.activeInHierarchy)
            {
                newTitle = formView != null && formView.IsEditMode
                    ? " ⁄œÌ· «·≈⁄·«‰"
                    : "≈÷«›… ≈⁄·«‰";
            }
            else if (requestDetailsPanel != null &&
                     requestDetailsPanel.activeInHierarchy)
            {
                newTitle = " ›«’Ì· «·≈⁄·«‰";
            }
            else if (requestsPanel != null &&
                     requestsPanel.activeInHierarchy)
            {
                newTitle = "«·≈⁄·«‰« ";
            }
        }

        bool shouldShow = !string.IsNullOrEmpty(newTitle);

        if (currentTitle != newTitle)
        {
            currentTitle = newTitle;
            headerTitle.text = ArabicSupport.Fix(newTitle);
        }

        if (headerTitle.gameObject.activeSelf != shouldShow)
        {
            headerTitle.gameObject.SetActive(shouldShow);
        }
    }
}
