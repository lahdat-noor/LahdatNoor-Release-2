using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public class FavoriteMosqueDetailsView : MonoBehaviour
{
    [Header("Supabase")]
    [SerializeField] private SupabaseConfig config;

    [Header("Panels")]
    [SerializeField] private GameObject favoritesPanel;
    [SerializeField] private FavoriteMosquesListView favoritesListView;

    [Header("Header")]
    [SerializeField] private Button backButton;
    [SerializeField] private Button favoriteDetailsBackButton;

    [Header("Mosque Details")]
    [SerializeField] private TMP_Text mosqueNameDetailText;
    [SerializeField] private TMP_Text imamNameDetailText;
    [SerializeField] private Button openMapButton;
    [SerializeField] private Button joinLiveButton;
    [SerializeField] private JoinSceneLoader joinSceneLoader;

    [Header("Remove Favorite")]
    [SerializeField] private Button removeMosqueButton;
    [SerializeField] private GameObject removeMosqueConfirmPopup;
    [SerializeField] private Button confirmRemoveButton;
    [SerializeField] private Button cancelRemoveButton;


    [Header("Mosque Announcements")]
    [SerializeField] private Button mosqueAnnouncementsButton;
    [SerializeField] private GameObject announcementsPanel;
    [SerializeField] private WorshipperAnnouncementsView announcementsView;
    [SerializeField] private WorshipperHomeNavigation homeNavigation;



    private long currentMosqueId;
    private string currentMosqueName;
    private string currentCityName = "الرياض";
    private double currentLatitude = 0;
    private double currentLongitude = 0;
    private string currentGoogleMapUrl = "";

    private void Awake()
    {

        if (openMapButton != null)
        {
            openMapButton.onClick.RemoveAllListeners();
            openMapButton.onClick.AddListener(OpenGoogleMaps);
        }
        if (joinLiveButton != null)
        {
            joinLiveButton.onClick.RemoveAllListeners();
            joinLiveButton.onClick.AddListener(JoinLiveStream);
        }

        // الحصول على JoinSceneLoader الموجود على زر الانضمام
        if (joinSceneLoader == null && joinLiveButton != null)
        {
            joinSceneLoader = joinLiveButton.GetComponent<JoinSceneLoader>();
        }
        if (backButton != null)
        {
            bool isSharedBackButton =
                homeNavigation != null &&
                homeNavigation.backButton == backButton.gameObject;

            if (!isSharedBackButton)
            {
                backButton.onClick.AddListener(BackToFavorites);
            }
        }

        if (removeMosqueButton != null)
        {
            removeMosqueButton.onClick.AddListener(ShowRemovePopup);
        }

        if (confirmRemoveButton != null)
        {
            confirmRemoveButton.onClick.AddListener(ConfirmRemove);
        }

        if (cancelRemoveButton != null)
        {
            cancelRemoveButton.onClick.AddListener(HideRemovePopup);
        }

        if (removeMosqueConfirmPopup != null)
        {
            removeMosqueConfirmPopup.SetActive(false);
        }

        if (mosqueAnnouncementsButton != null)
        {
            mosqueAnnouncementsButton.onClick.AddListener(OpenMosqueAnnouncements);
        }

        if (favoriteDetailsBackButton != null)
{
    favoriteDetailsBackButton.onClick.RemoveAllListeners();
    favoriteDetailsBackButton.onClick.AddListener(BackToFavorites);
    favoriteDetailsBackButton.gameObject.SetActive(false);
}

    }

    public void DisplayMosque(
    long mosqueId,
    string mosqueName,
    string location,
    string city,
    string neighborhood,
    double latitude,
    double longitude,
    string googleMapUrl,
    string imamName,
    string imamEmail)
    {
        currentMosqueId = mosqueId;
        currentMosqueName = mosqueName;

        currentCityName =
    string.IsNullOrEmpty(city) ? "الرياض" : city;

        currentLatitude = latitude;
        currentLongitude = longitude;
        currentGoogleMapUrl = googleMapUrl ?? "";

        // أولاً نفتح صفحة التفاصيل
        gameObject.SetActive(true);

        if (backButton != null)
            backButton.gameObject.SetActive(false);

        if (favoriteDetailsBackButton != null)

            favoriteDetailsBackButton.gameObject.SetActive(true);
        // بعدها نعطي JoinSceneLoader رقم المسجد الحالي
        // حتى يفحص حالة البث لهذا المسجد ويحدث شكل الزر
        if (joinSceneLoader != null)
        {
            joinSceneLoader.SetMosque(currentMosqueId.ToString());
        }


        if (mosqueNameDetailText != null)
        {
            mosqueNameDetailText.text =
                ArabicSupport.Fix(mosqueName ?? "");
        }

        

        if (imamNameDetailText != null)
        {
            imamNameDetailText.text =
                ArabicSupport.Fix(
                    "إمام المسجد: " + (imamName ?? "")
                );
        }

       

        if (removeMosqueConfirmPopup != null)
        {
            removeMosqueConfirmPopup.SetActive(false);
        }

    }

    private void BackToFavorites()
    {
        if (favoriteDetailsBackButton != null)
            favoriteDetailsBackButton.gameObject.SetActive(false);

        if (backButton != null)
            backButton.gameObject.SetActive(true);
        // إغلاق صفحة التفاصيل
        gameObject.SetActive(false);

        // الرجوع للمفضلة من مدير التنقل الرئيسي
        if (homeNavigation != null)
        {
            homeNavigation.BackToFavorites();
        }

        // التأكد من إظهار قائمة المفضلة
        if (favoritesPanel != null)
        {
            favoritesPanel.SetActive(true);
        }
    }


    private void ShowRemovePopup()
    {
        if (removeMosqueConfirmPopup != null)
        {
            removeMosqueConfirmPopup.SetActive(true);
        }
    }

    private void HideRemovePopup()
    {
        if (removeMosqueConfirmPopup != null)
        {
            removeMosqueConfirmPopup.SetActive(false);
        }
    }

    private void ConfirmRemove()
    {
        StartCoroutine(RemoveFavoriteFromSupabase());
    }

    private IEnumerator RemoveFavoriteFromSupabase()
    {
        string userId =
            PlayerPrefs.GetString("user_id", "");

        string accessToken =
            PlayerPrefs.GetString("access_token", "");

        if (string.IsNullOrEmpty(userId))
        {
            Debug.LogError(
                "FavoriteMosqueDetailsView: user_id not found."
            );

            yield break;
        }

        string url =
            "https://" +
            config.supabaseUrl +
            ".supabase.co/rest/v1/favourite_mosque" +
            "?user_id=eq." +
            UnityWebRequest.EscapeURL(userId) +
            "&mosque_id=eq." +
            currentMosqueId;

        using UnityWebRequest request =
            UnityWebRequest.Delete(url);

        request.SetRequestHeader(
            "apikey",
            config.publishableKey
        );

        if (!string.IsNullOrEmpty(accessToken))
        {
            request.SetRequestHeader(
                "Authorization",
                "Bearer " + accessToken
            );
        }

        request.SetRequestHeader(
            "Prefer",
            "return=minimal"
        );

        yield return request.SendWebRequest();

        if (request.result !=
            UnityWebRequest.Result.Success)
        {
            Debug.LogError(
                "Failed to remove favorite mosque.\n" +
                "HTTP: " +
                request.responseCode +
                "\n" +
                "Error: " +
                request.error +
                "\n" +
                "Response: " +
                request.downloadHandler.text
            );

            yield break;
        }

        Debug.Log(
            "تمت إزالة " +
            currentMosqueName +
            " من المفضلة"
        );

        HideRemovePopup();

        // تحديث قلب نفس المسجد في الصفحة الرئيسية
        MosqueCard[] mosqueCards =
            UnityEngine.Object.FindObjectsByType<MosqueCard>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

        foreach (MosqueCard card in mosqueCards)
        {
            if (card != null &&
                card.MosqueId == currentMosqueId.ToString())
            {
                card.SetFavoriteStatus(false);
            }
        }


        // الرجوع للمفضلة مع تحديث الهيدر والفوتر
        BackToFavorites();

        // نحدث القائمة ونظهر رسالة النجاح
        if (favoritesListView != null)
        {
            favoritesListView.ReloadFavorites();
            favoritesListView.ShowRemoveSuccessMessage();
        }
    }

    private void OpenMosqueAnnouncements()
    {
        Debug.Log(
            "Opening announcements for mosque ID: " +
            currentMosqueId
        );

        // نحدد المسجد الحالي أولاً
        if (announcementsView != null)
        {
            announcementsView.PrepareAnnouncementsForMosque(
                currentMosqueId
            );
        }

        if (homeNavigation != null)
        {
            homeNavigation.PrepareForFooterPage(1);
        }

        gameObject.SetActive(false);

        if (announcementsPanel != null)
        {
            announcementsPanel.SetActive(true);

            // نتأكد أن صفحة الإعلانات قابلة للضغط
            CanvasGroup group =
                announcementsPanel.GetComponent<CanvasGroup>();

            if (group != null)
            {
                group.alpha = 1f;
                group.interactable = true;
                group.blocksRaycasts = true;
            }
        }
    }

    private void JoinLiveStream()
    {
        // حفظ المسجد الذي اختاره المستخدم
        SelectedMosqueManager.SetSelectedMosque(
            currentMosqueId.ToString(),
            currentMosqueName
        );

        Debug.Log(
            $"[البث المباشر] بدء الاتصال ببث {currentMosqueName} - ID: {currentMosqueId}"
        );

        // استخدام نفس JoinSceneLoader المستخدم لفحص البث
        if (joinSceneLoader != null)
        {
            joinSceneLoader.SetMosque(currentMosqueId.ToString());
            joinSceneLoader.LoadArScene("WorshipperARScene");
        }
        else
        {
            Debug.LogError(
                "[FavoriteMosqueDetailsView] JoinSceneLoader غير موجود على زر الانضمام."
            );
        }
    }


    private void OpenGoogleMaps()
    {
        string mapsUrl;

        // 1. الأولوية للرابط المباشر الموجود في قاعدة البيانات
        if (!string.IsNullOrEmpty(currentGoogleMapUrl))
        {
            mapsUrl = currentGoogleMapUrl;
        }
        // 2. إذا لم يتوفر الرابط، نستخدم الإحداثيات
        else if (currentLatitude != 0 && currentLongitude != 0)
        {
            string latStr = currentLatitude.ToString(
                System.Globalization.CultureInfo.InvariantCulture);

            string lngStr = currentLongitude.ToString(
                System.Globalization.CultureInfo.InvariantCulture);

            mapsUrl =
                $"https://www.google.com/maps/search/?api=1&query={latStr},{lngStr}";
        }
        else
        {
            // 3. إذا لم تتوفر الإحداثيات نبحث باسم المسجد
            string rawSearchQuery =
                $"{currentMosqueName} {currentCityName}".Trim();

            mapsUrl =
                $"https://www.google.com/maps/search/?api=1&query={UnityWebRequest.EscapeURL(rawSearchQuery)}";
        }

        Debug.Log(
            $"[FavoriteMosqueDetailsView] فتح الخرائط عبر الرابط: {mapsUrl}"
        );

        Application.OpenURL(mapsUrl);
    }


}