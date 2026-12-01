using System;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public class MosqueDetailsView : MonoBehaviour
{
    [Header("Top Header & Navigation")]
    [SerializeField] private Button backButton;
    [SerializeField] private GameObject normalHeaderContent;
    [SerializeField] private GameObject profileIcon;
   
    [SerializeField] private GameObject mosqueDetailsHeaderTitle;

    [Header("Mosque Details Texts")]
    [SerializeField] private TMP_Text mosqueNameText;
    [SerializeField] private TMP_Text imamNameText;
    [SerializeField] private TMP_Text locationDetailsText;

    [Header("Action Buttons")]
    [SerializeField] private Button openMapButton;
    [SerializeField] private Button joinLiveButton;
    [SerializeField] private JoinSceneLoader joinSceneLoader;

    [Header("Favorite Setup")]
    [SerializeField] private Button favoriteButton;
    [SerializeField] private TMP_Text favoriteTextIcon;
    [SerializeField] private Color favActiveColor = new Color32(190, 45, 60, 255);
    [SerializeField] private Color favInactiveColor = new Color32(150, 150, 150, 255);
    [Header("Bottom Navigation")]
    [SerializeField] private SimpleBottomNavigation bottomNavigation;

    private MosqueCard boundCardReference;
    private string currentMosqueId;
    private string currentMosqueName;
    private string currentCityName = "الرياض";
    private double currentLatitude = 0;
    private double currentLongitude = 0;
    private string currentGoogleMapUrl = "";
    private bool isFavorite = false;

    private void Awake()
    {
       if (backButton != null)
        {
            backButton.onClick.RemoveAllListeners();
            backButton.onClick.AddListener(CloseDetails);
        }

        if (openMapButton != null)
        {
            openMapButton.onClick.RemoveAllListeners();
            openMapButton.onClick.AddListener(OpenGoogleMaps);
        }

        if (favoriteButton != null)
        {
            favoriteButton.onClick.RemoveAllListeners();
            favoriteButton.onClick.AddListener(ToggleFavorite);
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
    }

    public void DisplayMosque(MosqueCard card, double lat = 0, double lng = 0)
    {
        boundCardReference = card;

        currentMosqueId = card.MosqueId;
        currentMosqueName = card.MosqueName;
        currentCityName = card.City;
        currentLatitude = lat;
        currentLongitude = lng;
        currentGoogleMapUrl = "";
        isFavorite = card.IsFavorite;

        // أولاً نفتح صفحة التفاصيل
        gameObject.SetActive(true);

        // بعدها نعطي JoinSceneLoader رقم المسجد الحالي
        // حتى يفحص حالة البث لهذا المسجد ويحدث شكل الزر
        if (joinSceneLoader != null)
        {
            joinSceneLoader.SetMosque(currentMosqueId);
        }

        if (mosqueNameText != null)
            mosqueNameText.text = ArabicSupport.Fix(card.MosqueName);

        if (imamNameText != null)
        {
            string imam = string.IsNullOrEmpty(card.ImamName)
                ? "الشيخ عبد الله السعدون"
                : card.ImamName;

            imamNameText.text = ArabicSupport.Fix($"إمام المسجد: {imam}");
        }

        if (locationDetailsText != null)
        {
            string loc = $"{card.City}، {card.Neighborhood}";
            locationDetailsText.text = ArabicSupport.Fix(loc);
        }

        SetupHeaderAndButtons(isSupported: true);
        UpdateFavoriteUI();
        Canvas.ForceUpdateCanvases();
    }

    // دالة الفتح عند النقر على الدبوس في الخريطة أو السجل
    public void DisplayMosqueFromRecord(WorshipperMosquesManager.MosqueRecord record)
    {
        boundCardReference = null;

        currentMosqueId = record.mosque_id;
        currentMosqueName = record.name;
        currentCityName = string.IsNullOrEmpty(record.city) ? "الرياض" : record.city;
        currentLatitude = record.latitude;
        currentLongitude = record.longitude;
        currentGoogleMapUrl = record.google_map_url;
WorshipperMosquesManager manager =
    UnityEngine.Object.FindFirstObjectByType<WorshipperMosquesManager>(
        FindObjectsInactive.Include
    );

isFavorite = manager != null &&
             manager.IsMosqueFavorite(currentMosqueId);
        // أولاً نفتح صفحة التفاصيل
        gameObject.SetActive(true);

        // بعدها نعطي JoinSceneLoader رقم المسجد الحالي
        // حتى يفحص حالة البث لهذا المسجد ويحدث شكل الزر
        if (joinSceneLoader != null)
        {
            joinSceneLoader.SetMosque(currentMosqueId);
        }

        if (mosqueNameText != null)
            mosqueNameText.text = ArabicSupport.Fix(record.name);

        if (imamNameText != null)
        {
            string imam = !string.IsNullOrEmpty(record.imam_name)
                ? record.imam_name
                : (record.isSystemSupported ? "غير محدد" : "غير مزود بالنظام");

            imamNameText.text = ArabicSupport.Fix($"إمام المسجد: {imam}");
        }

        if (locationDetailsText != null)
        {
            string loc = $"{record.city}، {record.neighborhood}";
            locationDetailsText.text = ArabicSupport.Fix(loc);
        }

        SetupHeaderAndButtons(isSupported: record.isSystemSupported);
        UpdateFavoriteUI();
        Canvas.ForceUpdateCanvases();
    }

    private void SetupHeaderAndButtons(bool isSupported)
    {
        if (normalHeaderContent != null)
            normalHeaderContent.SetActive(false);

        if (profileIcon != null)
            profileIcon.SetActive(false);


        if (backButton != null)
            backButton.gameObject.SetActive(true);

       

        if (mosqueDetailsHeaderTitle != null)
            mosqueDetailsHeaderTitle.SetActive(true);

        if (joinLiveButton != null)
        {
            joinLiveButton.gameObject.SetActive(isSupported);
        }

        if (bottomNavigation != null)
            bottomNavigation.HideFooter();
    }

    private void ToggleFavorite()
    {
        isFavorite = !isFavorite;
        UpdateFavoriteUI();

        if (boundCardReference != null)
        {
            boundCardReference.SetFavoriteStatus(isFavorite);
        }

        string msg = isFavorite
            ? $"تمت إضافة {currentMosqueName} إلى المفضلة"
            : $"تمت إزالة {currentMosqueName} من المفضلة";

        Debug.Log($"[المفضلة] {msg}");
    }

    private void UpdateFavoriteUI()
    {
        if (favoriteTextIcon != null)
        {
            favoriteTextIcon.text = isFavorite ? "♥" : "♡";
            favoriteTextIcon.color = isFavorite ? favActiveColor : favInactiveColor;
        }
    }
    public void SetFavoriteStatus(bool favorite)
    {
        isFavorite = favorite;
        UpdateFavoriteUI();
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

        Debug.Log($"[MosqueDetailsView] فتح الخرائط عبر الرابط: {mapsUrl}");
        Application.OpenURL(mapsUrl);
    }

    private void JoinLiveStream()
    {
        // حفظ المسجد الذي اختاره المستخدم
        SelectedMosqueManager.SetSelectedMosque(
            currentMosqueId,
            currentMosqueName
        );

        Debug.Log(
            $"[البث المباشر] بدء الاتصال ببث {currentMosqueName} - ID: {currentMosqueId}"
        );

        // استخدام نفس JoinSceneLoader المستخدم لفحص البث
        if (joinSceneLoader != null)
        {
            joinSceneLoader.SetMosque(currentMosqueId);
            joinSceneLoader.LoadArScene("WorshipperARScene");
        }
        else
        {
            Debug.LogError(
                "[MosqueDetailsView] JoinSceneLoader غير موجود على زر الانضمام."
            );
        }
    }

    public void CloseDetails()
    {
        gameObject.SetActive(false);

        if (mosqueDetailsHeaderTitle != null)
            mosqueDetailsHeaderTitle.SetActive(false);

        if (normalHeaderContent != null)
            normalHeaderContent.SetActive(true);

        if (profileIcon != null)
            profileIcon.SetActive(true);

        if (backButton != null)
            backButton.gameObject.SetActive(false);

        if (bottomNavigation != null)
            bottomNavigation.ShowFooter();
    }
}