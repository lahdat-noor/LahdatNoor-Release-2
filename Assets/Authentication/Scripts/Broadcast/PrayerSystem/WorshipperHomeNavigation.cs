using TMPro;
using UnityEngine;
using RTLTMPro;

public class WorshipperHomeNavigation : MonoBehaviour
{
    [Header("Main Page")]
    public GameObject homePanel;

    [Header("Sub Pages")]
    public GameObject prayerTimesDetailsPanel;
    public GameObject profilePanel;
    public GameObject glassesSettingsPanel;
    public GameObject favoriteMosqueDetailsPanel;

    [Header("Profile")]
    public ProfileManager profileManager;

    [Header("Home Header")]
    public GameObject welcomeGroup;
    public GameObject profileIcon;
    public GameObject backButton;
    

    [Header("Bottom Navigation")]
    public SimpleBottomNavigation bottomNavigation;

    public GameObject favoritesHeaderTitle;
    public GameObject favoriteMosqueDetailsHeaderTitle;
    public GameObject announcementHeaderTitle;
    public GameObject profileHeaderTitle;
    public GameObject mosqueDetailsHeaderTitle;

    [Header("Main Mosque Details")]
    public MosqueDetailsView mosqueDetailsView;

    private GameObject currentSubPage;

    public void ShowPrayerTimesDetails()
    {
        ShowSubPage(
            prayerTimesDetailsPanel,
            "أوقات الصلاة"
        );
    }

    public void ShowProfile()
    {
        ShowSubPage(
            profilePanel,
            "الملف الشخصي"
        );

        // نخفي الفوتر في صفحة البروفايل فقط
        if (bottomNavigation != null)
        {
            bottomNavigation.HideFooter();
        }

        if (profileManager != null)
        {
            profileManager.PrepareProfileView();
        }
        else
        {
            Debug.LogError("ProfileManager is not assigned");
        }
    }

    public void ShowGlassesSettings()
    {
        ShowSubPage(
            glassesSettingsPanel,
            "إعدادات النظارة"
        );
    }

    private void ShowSubPage(
        GameObject pageToShow,
        string pageTitle)
    {
        if (pageToShow == null)
            return;

        HideAllSubPages();

        if (homePanel != null)
            homePanel.SetActive(false);

        pageToShow.SetActive(true);
        currentSubPage = pageToShow;

        if (welcomeGroup != null)
            welcomeGroup.SetActive(false);

        if (profileIcon != null)
            profileIcon.SetActive(false);

        if (backButton != null)
            backButton.SetActive(true);

       

        if (profileHeaderTitle != null)
            profileHeaderTitle.SetActive(pageToShow == profilePanel);

        if (mosqueDetailsHeaderTitle != null)
            mosqueDetailsHeaderTitle.SetActive(false);

        // All footer icons become inactive.
        if (bottomNavigation != null)
            bottomNavigation.SetSubPageMode();

    }

    public void ShowFavoriteMosqueDetails()
    {
        if (favoriteMosqueDetailsPanel == null)
            return;

        HideAllSubPages();

        if (homePanel != null)
            homePanel.SetActive(false);

        favoriteMosqueDetailsPanel.SetActive(true);
        currentSubPage = favoriteMosqueDetailsPanel;

        if (welcomeGroup != null)
            welcomeGroup.SetActive(false);

        if (profileIcon != null)
            profileIcon.SetActive(false);

        if (backButton != null)
            backButton.SetActive(true);

       

        if (favoritesHeaderTitle != null)
            favoritesHeaderTitle.SetActive(false);

        if (favoriteMosqueDetailsHeaderTitle != null)
            favoriteMosqueDetailsHeaderTitle.SetActive(true);

        if (bottomNavigation != null)
        {
            bottomNavigation.SetSubPageMode();
            bottomNavigation.HideFooter();
        }
    }


    public void ShowHome()
    {
        HideAllSubPages();
        currentSubPage = null;

        if (favoritesHeaderTitle != null)
            favoritesHeaderTitle.SetActive(false);

        if (favoriteMosqueDetailsHeaderTitle != null)
            favoriteMosqueDetailsHeaderTitle.SetActive(false);

        if (welcomeGroup != null)
            welcomeGroup.SetActive(true);

        if (profileIcon != null)
            profileIcon.SetActive(true);

        if (backButton != null)
            backButton.SetActive(false);

        // Opens Home and activates the Home footer icon.
        // نرجع الفوتر عند الرجوع للرئيسية
        if (bottomNavigation != null)
        {
            bottomNavigation.ShowFooter();
            bottomNavigation.SelectTab(0);
        }
        else if (homePanel != null)
        {
            homePanel.SetActive(true);
        }

        if (profileHeaderTitle != null)
            profileHeaderTitle.SetActive(false);

        if (mosqueDetailsHeaderTitle != null)
            mosqueDetailsHeaderTitle.SetActive(false);
    }

    public void PrepareForFooterPage(int tabIndex)
    {
        HideAllSubPages();
        currentSubPage = null;
        if (favoriteMosqueDetailsPanel != null)
            favoriteMosqueDetailsPanel.SetActive(false);

        if (favoriteMosqueDetailsHeaderTitle != null)
            favoriteMosqueDetailsHeaderTitle.SetActive(false);

        bool isHome = tabIndex == 0;
        bool isAnnouncements = tabIndex == 1;
        bool isFavorites = tabIndex == 2;

        // هيدر الرئيسية
        if (welcomeGroup != null)
            welcomeGroup.SetActive(isHome);

        if (profileIcon != null)
            profileIcon.SetActive(isHome);

        // عنوان الإعلانات يظهر في الإعلانات فقط
        if (announcementHeaderTitle != null)
            announcementHeaderTitle.SetActive(isAnnouncements);

        // عنوان المفضلة يظهر في المفضلة فقط
        if (favoritesHeaderTitle != null)
            favoritesHeaderTitle.SetActive(isFavorites);

        // عنوان تفاصيل المسجد لا يظهر في أي Footer Page
        if (favoriteMosqueDetailsHeaderTitle != null)
            favoriteMosqueDetailsHeaderTitle.SetActive(false);

     
        // زر الرجوع يظهر في الإعلانات والمفضلة
        if (backButton != null)
            backButton.SetActive(isAnnouncements || isFavorites);

        if (profileHeaderTitle != null)
            profileHeaderTitle.SetActive(false);

        if (mosqueDetailsHeaderTitle != null)
            mosqueDetailsHeaderTitle.SetActive(false);
    }

    private void HideAllSubPages()
    {
        if (prayerTimesDetailsPanel != null)
            prayerTimesDetailsPanel.SetActive(false);

        if (profilePanel != null)
            profilePanel.SetActive(false);

        if (glassesSettingsPanel != null)
            glassesSettingsPanel.SetActive(false);

        if (favoriteMosqueDetailsPanel != null)
            favoriteMosqueDetailsPanel.SetActive(false);
    }
    public void BackToFavorites()
    {
        HideAllSubPages();
        currentSubPage = null;

        // إخفاء عناصر الرئيسية
        if (welcomeGroup != null)
            welcomeGroup.SetActive(false);

        if (profileIcon != null)
            profileIcon.SetActive(false);

        // إخفاء جميع العناوين الأخرى
        if (favoriteMosqueDetailsHeaderTitle != null)
            favoriteMosqueDetailsHeaderTitle.SetActive(false);

        if (mosqueDetailsHeaderTitle != null)
            mosqueDetailsHeaderTitle.SetActive(false);

        if (profileHeaderTitle != null)
            profileHeaderTitle.SetActive(false);

        if (announcementHeaderTitle != null)
            announcementHeaderTitle.SetActive(false);

        // إظهار هيدر المفضلة فقط
        if (favoritesHeaderTitle != null)
            favoritesHeaderTitle.SetActive(true);

        // إظهار زر الرجوع
        if (backButton != null)
            backButton.SetActive(true);

        // إظهار الفوتر
        if (bottomNavigation != null)
        {
            bottomNavigation.ShowFooter();
            bottomNavigation.SelectTab(2);
        }
    }

    public void HandleBackButton()
    {
        // تفاصيل المسجد العادي
        if (mosqueDetailsView != null &&
            mosqueDetailsView.gameObject.activeInHierarchy)
        {
            mosqueDetailsView.CloseDetails();
            return;
        }

        // تفاصيل المسجد من المفضلة
        if (favoriteMosqueDetailsPanel != null &&
            favoriteMosqueDetailsPanel.activeInHierarchy)
        {
            BackToFavorites();
            return;
        }

        // باقي الصفحات
        ShowHome();
    }
    

}
