
using UnityEngine;

public class UIOverlayVisibility : MonoBehaviour
{
    [Header("Back Buttons")]
    [SerializeField] private GameObject[] backButtons;

    [Header("Popups That Hide Back Buttons")]
    [SerializeField] private GameObject[] backBlockingPopups;

    [Header("Profile Icon")]
    [SerializeField] private GameObject profileIcon;
    [SerializeField] private GameObject homeOnlyImage;
    [Header("Home Page")]
    [SerializeField] private GameObject homePanel;

    [SerializeField] private GameObject statusPanel;
    [SerializeField] private GameObject mosqueRegistrationPanel;


    [Header("Pages That Hide Profile Icon")]
    [SerializeField] private GameObject[] profileBlockingPages;

    [Header("Footer")]
    [SerializeField] private GameObject footer;

    [Header("Popups That Hide Footer")]
    [SerializeField] private GameObject[] footerBlockingPopups;

    private CanvasGroup[] backButtonGroups;
    private CanvasGroup footerGroup;

    private void Awake()
    {
        backButtonGroups = new CanvasGroup[
            backButtons != null ? backButtons.Length : 0
        ];

        for (int i = 0; i < backButtonGroups.Length; i++)
        {
            if (backButtons[i] == null)
                continue;

            backButtonGroups[i] =
                GetOrAddCanvasGroup(backButtons[i]);
        }

        if (footer != null)
        {
            footerGroup = GetOrAddCanvasGroup(footer);
        }
    }

    private void LateUpdate()
    {
        UpdateBackButtons();
        UpdateProfileIcon();
        UpdateFooterOverlay();
        UpdateHomeOnlyImage();
    }
    private void UpdateBackButtons()
    {















        bool hideBack = IsAnyOpen(backBlockingPopups);

        foreach (CanvasGroup group in backButtonGroups)
        {
            if (group == null)
                continue;

            group.alpha = hideBack ? 0f : 1f;
            group.interactable = !hideBack;
            group.blocksRaycasts = !hideBack;
        }
    }

    private void UpdateProfileIcon()
    {
        if (profileIcon == null || homePanel == null)
            return;

        bool showProfile =
            (
                homePanel.activeInHierarchy ||
                (statusPanel != null && statusPanel.activeInHierarchy) ||
                (mosqueRegistrationPanel != null && mosqueRegistrationPanel.activeInHierarchy)
            )
            && !IsAnyOpen(profileBlockingPages);

        if (profileIcon.activeSelf != showProfile)
        {
            profileIcon.SetActive(showProfile);
        }
    }

    private void UpdateFooterOverlay()
    {
        if (footerGroup == null)
            return;

        bool hideFooter =
            IsAnyOpen(footerBlockingPopups);

        footerGroup.alpha = hideFooter ? 0f : 1f;
        footerGroup.interactable = !hideFooter;
        footerGroup.blocksRaycasts = !hideFooter;
    }

    private bool IsAnyOpen(GameObject[] panels)
    {
        if (panels == null)
            return false;

        foreach (GameObject panel in panels)
        {
            if (panel != null && panel.activeInHierarchy)
                return true;
        }

        return false;
    }
    private void UpdateHomeOnlyImage()
    {
        if (homeOnlyImage == null || homePanel == null)
            return;

        bool showImage =
            homePanel.activeInHierarchy &&
            !IsAnyOpen(profileBlockingPages);

        if (homeOnlyImage.activeSelf != showImage)
        {
            homeOnlyImage.SetActive(showImage);
        }
    }
    private CanvasGroup GetOrAddCanvasGroup(GameObject obj)
    {
        CanvasGroup group =
            obj.GetComponent<CanvasGroup>();

        if (group == null)
        {
            group = obj.AddComponent<CanvasGroup>();
        }

        return group;
    }
}
