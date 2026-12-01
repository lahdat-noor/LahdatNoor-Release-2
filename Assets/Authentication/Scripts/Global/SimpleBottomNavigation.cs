using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class SimpleBottomNavigation : MonoBehaviour
{
    [System.Serializable]
    public class TabItem
    {
        public Button button;
        public RectTransform visualRoot;
        public Image activeCircle;
        public Image icon;
        public GameObject page;
    }

    [Header("Page Navigation")]
    public WorshipperHomeNavigation pageNavigation;
    [Header("Profile Icon")]
    public GameObject profileIcon;

    [Header("Footer Root")]
    public GameObject footerRoot;

    [Header("Main Footer Tabs")]
    public List<TabItem> tabs = new List<TabItem>();


    [Header("Popups To Close On Tab Switch")]
    [SerializeField] private GameObject[] popupsToClose;

    private void CloseNavigationPopups()
    {
        if (popupsToClose == null) return;

        foreach (GameObject popup in popupsToClose)
        {
            if (popup != null)
                popup.SetActive(false);
        }
    }

    [Tooltip("0 = Home")]
    public int startingTab = 0;

    [Header("Animation")]
    public float activeYOffset = 18f;
    public float activeScale = 1.18f;
    public float animationDuration = 0.22f;

    [Header("Colors")]
    public Color activeCircleColor =
        new Color32(0xFB, 0xF5, 0xF2, 0xFF); // #FBF5F2

    public Color activeIconColor =
        new Color32(0x73, 0x3A, 0x45, 0xFF); // #733A45

    public Color inactiveIconColor =
        new Color32(0xFB, 0xF5, 0xF2, 0xFF); // #FBF5F2

    private int currentTab = -1;
    private GameObject currentPage;
    private bool isAnimating;

    private readonly List<Vector2> normalPositions =
        new List<Vector2>();

    private readonly List<Vector3> normalScales =
        new List<Vector3>();


    private void Start()
    {
        if (tabs.Count == 0)
        {
            Debug.LogWarning(
                "SimpleBottomNavigation: No tabs were assigned."
            );

            return;
        }

        PrepareTabs();

        startingTab = Mathf.Clamp(
            startingTab,
            0,
            tabs.Count - 1
        );

        OpenTabImmediately(startingTab);
    }

    private void PrepareTabs()
    {
        normalPositions.Clear();
        normalScales.Clear();

        for (int i = 0; i < tabs.Count; i++)
        {
            TabItem tab = tabs[i];

            if (tab.visualRoot != null)
            {
                normalPositions.Add(
                    tab.visualRoot.anchoredPosition
                );

                normalScales.Add(
                    tab.visualRoot.localScale
                );
            }
            else
            {
                normalPositions.Add(Vector2.zero);
                normalScales.Add(Vector3.one);
            }

            if (tab.button != null)
            {
                int capturedIndex = i;

                tab.button.onClick.AddListener(
                    () => SelectTab(capturedIndex)
                );
            }
        }
    }

    // ======================================================
    // Main footer pages
    // ======================================================

    public void SelectTab(int newIndex)
    {
        if (isAnimating)
            return;

        if (newIndex < 0 || newIndex >= tabs.Count)
        {
            Debug.LogWarning(
                "SimpleBottomNavigation: Invalid tab index: " +
                newIndex
            );

            return;
        }

        GameObject requestedPage =
            tabs[newIndex].page;

        if (requestedPage == null)
        {
            Debug.LogWarning(
                "SimpleBottomNavigation: Page is not assigned " +
                "for tab index: " +
                newIndex
            );

            return;
        }

        Debug.Log("SELECT TAB: newIndex=" + newIndex +
          " currentTab=" + currentTab +
          " currentPage=" + (currentPage != null ? currentPage.name : "null"));

        if (currentTab == newIndex &&
            currentPage == requestedPage &&
            requestedPage.activeSelf)
        {
            return;
        }

        // WorshipperHomeNavigation handles:
        // - Closing subpages
        // - Showing or hiding the welcome group
        // - Preparing the header for footer pages
        CloseNavigationPopups();

        if (pageNavigation != null)
        {
            pageNavigation.PrepareForFooterPage(newIndex);
        }

        if (profileIcon != null)
            profileIcon.SetActive(newIndex == 0);

        StartCoroutine(
            SwitchPageRoutine(
                requestedPage,
                newIndex
            )
        );
    }

    // ======================================================
    // Page transition
    // ======================================================

    private IEnumerator SwitchPageRoutine(
        GameObject newPage,
        int newTabIndex)
    {
        isAnimating = true;

        GameObject oldPage = currentPage;

        CanvasGroup oldPageCanvas = null;

        if (oldPage != null)
        {
            oldPageCanvas =
                GetCanvasGroup(oldPage);

            oldPageCanvas.alpha = 1f;
            oldPageCanvas.interactable = false;
            oldPageCanvas.blocksRaycasts = false;
        }

        newPage.SetActive(true);

        CanvasGroup newPageCanvas =
            GetCanvasGroup(newPage);

        newPageCanvas.alpha = 1f;
        newPageCanvas.interactable = false;
        newPageCanvas.blocksRaycasts = false;

        Vector2[] startingPositions =
            new Vector2[tabs.Count];

        Vector3[] startingScales =
            new Vector3[tabs.Count];

        Color[] startingCircleColors =
            new Color[tabs.Count];

        Color[] startingIconColors =
            new Color[tabs.Count];

        for (int i = 0; i < tabs.Count; i++)
        {
            TabItem tab = tabs[i];

            startingPositions[i] =
                tab.visualRoot != null
                    ? tab.visualRoot.anchoredPosition
                    : Vector2.zero;

            startingScales[i] =
                tab.visualRoot != null
                    ? tab.visualRoot.localScale
                    : Vector3.one;

            startingCircleColors[i] =
                tab.activeCircle != null
                    ? tab.activeCircle.color
                    : Color.clear;

            startingIconColors[i] =
                tab.icon != null
                    ? tab.icon.color
                    : inactiveIconColor;
        }

        float elapsed = 0f;

        while (elapsed < animationDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float progress = Mathf.Clamp01(
                elapsed / animationDuration
            );

            float smoothProgress =
                progress *
                progress *
                (3f - 2f * progress);

            AnimateFooter(
                newTabIndex,
                smoothProgress,
                startingPositions,
                startingScales,
                startingCircleColors,
                startingIconColors
            );

            if (oldPageCanvas != null &&
                oldPage != newPage)
            {
                oldPageCanvas.alpha =
                    1f - smoothProgress;
            }

            newPageCanvas.alpha =
                smoothProgress;

            yield return null;
        }

        HideAllPagesExcept(newPage);

        currentPage = newPage;
        currentTab = newTabIndex;

        ApplyFooterStateImmediately(
            newTabIndex
        );
        if (
    normalPositions.Count != tabs.Count ||
    normalScales.Count != tabs.Count
)
        {
            normalPositions.Clear();
            normalScales.Clear();

            for (int i = 0; i < tabs.Count; i++)
            {
                if (tabs[i].visualRoot != null)
                {
                    normalPositions.Add(
                        tabs[i].visualRoot.anchoredPosition
                    );

                    normalScales.Add(
                        tabs[i].visualRoot.localScale
                    );
                }
                else
                {
                    normalPositions.Add(Vector2.zero);
                    normalScales.Add(Vector3.one);
                }
            }
        }
        newPageCanvas.alpha = 1f;
        newPageCanvas.interactable = true;
        newPageCanvas.blocksRaycasts = true;

        if (oldPageCanvas != null)
        {
            oldPageCanvas.alpha = 1f;
        }

        isAnimating = false;
    }

    private void AnimateFooter(
        int activeTabIndex,
        float progress,
        Vector2[] startingPositions,
        Vector3[] startingScales,
        Color[] startingCircleColors,
        Color[] startingIconColors)
    {
        for (int i = 0; i < tabs.Count; i++)
        {
            TabItem tab = tabs[i];

            bool isActive =
                i == activeTabIndex;

            if (tab.visualRoot != null)
            {
                Vector2 targetPosition =
                    normalPositions[i] +
                    new Vector2(
                        0f,
                        isActive
                            ? activeYOffset
                            : 0f
                    );

                Vector3 targetScale =
                    isActive
                        ? normalScales[i] *
                          activeScale
                        : normalScales[i];

                tab.visualRoot.anchoredPosition =
                    Vector2.Lerp(
                        startingPositions[i],
                        targetPosition,
                        progress
                    );

                tab.visualRoot.localScale =
                    Vector3.Lerp(
                        startingScales[i],
                        targetScale,
                        progress
                    );
            }

            if (tab.activeCircle != null)
            {
                Color targetCircleColor =
                    activeCircleColor;

                targetCircleColor.a =
                    isActive ? 1f : 0f;

                tab.activeCircle.color =
                    Color.Lerp(
                        startingCircleColors[i],
                        targetCircleColor,
                        progress
                    );
            }

            if (tab.icon != null)
            {
                Color targetIconColor =
                    isActive
                        ? activeIconColor
                        : inactiveIconColor;

                tab.icon.color =
                    Color.Lerp(
                        startingIconColors[i],
                        targetIconColor,
                        progress
                    );
            }
        }
    }

    // ======================================================
    // Immediate state
    // ======================================================

    private void OpenTabImmediately(
        int tabIndex)
    {
        GameObject requestedPage =
            tabs[tabIndex].page;

        if (requestedPage == null)
        {
            Debug.LogWarning(
                "SimpleBottomNavigation: Starting page " +
                "is not assigned."
            );

            return;
        }

        if (pageNavigation != null)
        {
            pageNavigation.PrepareForFooterPage(tabIndex);
        }

        HideAllPagesExcept(
            requestedPage
        );

        currentTab = tabIndex;
        currentPage = requestedPage;

        currentPage.SetActive(true);
        if (profileIcon != null)
            profileIcon.SetActive(tabIndex == 0);

        CanvasGroup canvasGroup =
            GetCanvasGroup(currentPage);

        canvasGroup.alpha = 1f;
        canvasGroup.interactable = true;
        canvasGroup.blocksRaycasts = true;

        ApplyFooterStateImmediately(
            tabIndex
        );
    }

    private void ApplyFooterStateImmediately(
        int activeTabIndex)
    {
        for (int i = 0; i < tabs.Count; i++)
        {
            TabItem tab = tabs[i];

            bool isActive =
                i == activeTabIndex;

            if (tab.visualRoot != null)
            {
                tab.visualRoot.anchoredPosition =
                    normalPositions[i] +
                    new Vector2(
                        0f,
                        isActive
                            ? activeYOffset
                            : 0f
                    );

                tab.visualRoot.localScale =
                    isActive
                        ? normalScales[i] *
                          activeScale
                        : normalScales[i];
            }

            SetCircleAlpha(
                tab.activeCircle,
                isActive ? 1f : 0f
            );

            if (tab.icon != null)
            {
                tab.icon.color =
                    isActive
                        ? activeIconColor
                        : inactiveIconColor;
            }
        }
    }

    // ======================================================
    // Page helpers
    // ======================================================

    private void HideAllPagesExcept(
        GameObject pageToKeep)
    {
        for (int i = 0; i < tabs.Count; i++)
        {
            GameObject page =
                tabs[i].page;

            if (page != null)
            {
                page.SetActive(
                    page == pageToKeep
                );
            }
        }
    }

    private CanvasGroup GetCanvasGroup(
        GameObject page)
    {
        CanvasGroup canvasGroup =
            page.GetComponent<CanvasGroup>();

        if (canvasGroup == null)
        {
            canvasGroup =
                page.AddComponent<CanvasGroup>();
        }

        return canvasGroup;
    }

    private void SetCircleAlpha(
        Image circle,
        float alpha)
    {
        if (circle == null)
            return;

        Color color =
            activeCircleColor;

        color.a = alpha;
        circle.color = color;
    }

    // Called by WorshipperHomeNavigation
    // when opening a subpage such as Profile or Prayer Details.
    public void SetSubPageMode()
    {
        StopAllCoroutines();

        isAnimating = false;

        // Restore page visibility if animation was interrupted.
        if (currentPage != null)
        {
            CanvasGroup group = GetCanvasGroup(currentPage);

            group.alpha = 1f;
            group.interactable = true;
            group.blocksRaycasts = true;
        }

        currentTab = -1;
        ApplyFooterStateImmediately(-1);
    }

    public void HideFooter()
    {
        if (footerRoot != null)
        {
            footerRoot.SetActive(false);
        }
    }

    public void ShowFooter()
    {
        if (footerRoot != null)
        {
            footerRoot.SetActive(true);
        }

    }
}