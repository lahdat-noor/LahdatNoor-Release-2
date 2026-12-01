using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MosqueCard : MonoBehaviour, IPointerClickHandler
{
    [Header("UI Text Components")]
    [SerializeField] private TMP_Text mosqueNameText;
    [SerializeField] private TMP_Text mosqueLocationText;

    [Header("UI Badges & Actions")]
    [SerializeField] private GameObject liveBroadcastBadge;
    [SerializeField] private Button joinStreamButton;

    [Header("Favorite Setup")]
    [SerializeField] private Button favoriteButton;
    [SerializeField] private TMP_Text favoriteTextIcon;
    [SerializeField] private Color favoriteActiveColor = new Color32(190, 45, 60, 255);
    [SerializeField] private Color favoriteInactiveColor = new Color32(150, 150, 150, 255);

    [Header("Mosque Data")]
    [SerializeField] private string mosqueId = "1";
    [SerializeField] private string mosqueName = "جامع الراجحي";
    [SerializeField] private string imamName = "الشيخ عبد الله السعدون";
    [SerializeField] private string neighborhood = "حي القدس";
    [SerializeField] private string city = "الرياض";
    [SerializeField] private double distanceKm = 1.5;
    [SerializeField] private bool isLiveStreaming = false;
    [SerializeField] private bool isFavorite = false;

    public string MosqueId => mosqueId;
    public string MosqueName => mosqueName;
    public string ImamName => imamName;
    public string Neighborhood => neighborhood;
    public string City => city;
    public bool IsFavorite => isFavorite;
    public bool IsLiveStreaming => isLiveStreaming;

    private Action<MosqueCard> onCardDetailsClicked;
    private Action<MosqueCard> onJoinStreamClicked;
    private Action<MosqueCard> onToggleFavoriteClicked;

    private void Awake()
    {
        if (favoriteButton != null)
        {
            favoriteButton.onClick.RemoveAllListeners();
            favoriteButton.onClick.AddListener(ToggleFavoriteLocal);
        }

        if (joinStreamButton != null)
        {
            joinStreamButton.onClick.AddListener(() =>
            {
                // أولاً: نحفظ المسجد الذي ضغط عليه المستخدم
                onJoinStreamClicked?.Invoke(this);

                // ثانياً: نشغّل منطق الانضمام
                JoinSceneLoader loader = joinStreamButton.GetComponent<JoinSceneLoader>();

                if (loader != null)
                {
                    loader.LoadArScene("WorshipperARScene");
                }
                else
                {
                    Debug.LogError("[MosqueCard] JoinSceneLoader not found on Join button.");
                }
            });
        }
    }

    public void SetupCard(string id, string name, string imam, string cityName, string districtName,
                          double distance, bool isLive, bool isFav,
                          Action<MosqueCard> onDetails = null, Action<MosqueCard> onJoin = null, Action<MosqueCard> onFav = null)
    {



        mosqueId = id;
        mosqueName = name;
        imamName = imam;
        city = string.IsNullOrEmpty(cityName) ? "الرياض" : cityName;
        neighborhood = districtName;
        distanceKm = distance;
        isLiveStreaming = isLive;
        isFavorite = isFav;

        onCardDetailsClicked = onDetails;
        onJoinStreamClicked = onJoin;
        onToggleFavoriteClicked = onFav;

        UpdateUI();
    }

    public void UpdateUI()
    {
        if (mosqueNameText != null)
        {
            mosqueNameText.text = ArabicSupport.Fix(mosqueName);
        }

        if (mosqueLocationText != null)
        {
            string loc = !string.IsNullOrEmpty(city) && !string.IsNullOrEmpty(neighborhood)
                ? $"{city}، {neighborhood}"
                : (!string.IsNullOrEmpty(neighborhood) ? neighborhood : city);

            // فحص المسافة: إن كانت سالبة تظهر علامة عدم التحديد
            string distPrefix = distanceKm >= 0 ? $"{distanceKm:F1} كم • " : "-- كم • ";
            loc = distPrefix + loc;

            mosqueLocationText.text = ArabicSupport.Fix(loc);
        }

        if (liveBroadcastBadge != null)
            liveBroadcastBadge.SetActive(isLiveStreaming);

        if (joinStreamButton != null)
            joinStreamButton.gameObject.SetActive(true);

        UpdateFavoriteUI();
    }
    public void SetLiveStatus(bool isLive)
    {
        isLiveStreaming = isLive;

        if (liveBroadcastBadge != null)
            liveBroadcastBadge.SetActive(isLiveStreaming);
    }

    public void SetFavoriteStatus(bool fav)
    {
        isFavorite = fav;
        UpdateFavoriteUI();
    }

    private void ToggleFavoriteLocal()
    {
        // إذا المسجد مفضل، نطلب تأكيد الحذف أولاً
        if (isFavorite)
        {
            WorshipperMosquesManager manager =
                UnityEngine.Object.FindFirstObjectByType<WorshipperMosquesManager>(
                    FindObjectsInactive.Include
                );

            if (manager != null)
            {
                manager.RequestFavoriteRemoval(this);
            }

            return;
        }

        // إذا غير مفضل، نضيفه مباشرة مثل السابق
        isFavorite = true;
        UpdateFavoriteUI();
        onToggleFavoriteClicked?.Invoke(this);
    }

    private void UpdateFavoriteUI()
    {
        if (favoriteTextIcon != null)
        {
            favoriteTextIcon.text = isFavorite ? "♥" : "♡";
            favoriteTextIcon.color = isFavorite ? favoriteActiveColor : favoriteInactiveColor;
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        OpenDetails();
    }

    public void OpenDetails()
    {
        if (onCardDetailsClicked != null)
        {
            onCardDetailsClicked.Invoke(this);
            return;
        }

        MosqueDetailsView detailsView = UnityEngine.Object.FindFirstObjectByType<MosqueDetailsView>(FindObjectsInactive.Include);
        if (detailsView != null)
        {
            detailsView.DisplayMosque(this);
        }
    }
}