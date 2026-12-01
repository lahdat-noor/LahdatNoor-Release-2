using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public class WorshipperMosquesManager : MonoBehaviour
{
    [Header("Supabase Configuration")]
    [SerializeField] private SupabaseConfig config;

    [Header("UI Containers")]
    [SerializeField] private Transform mosquesListContainer;
    [SerializeField] private GameObject mosqueCardPrefab;
    [SerializeField] private GameObject noResultsText;
    [SerializeField] private TMP_Text sectionTitleText;

    [Header("Search")]
    [SerializeField] private TMP_InputField searchInputField;

    [Header("Details View")]
    [SerializeField] private MosqueDetailsView mosqueDetailsView;

    [Header("Remove Favorite Confirmation")]
    [SerializeField] private GameObject favoriteRemoveConfirmPopup;
    [SerializeField] private Button confirmRemoveFavoriteButton;
    [SerializeField] private Button cancelRemoveFavoriteButton;

    private MosqueCard pendingFavoriteRemovalCard;

    [Header("GPS Alert Popup & Banner (اختياري)")]
    [Tooltip("اسحبي كائن نافذة التنبيه WarningPopup هنا")]
    [SerializeField] private GameObject locationPromptPopup;
    [SerializeField] private Button openSettingsButton;
    [SerializeField] private Button dismissPopupButton;

    [Tooltip("الشريط الصغير تحت الفلتر وأعلى القائمة")]
    [SerializeField] private GameObject locationAlertBanner;
    [SerializeField] private Button bannerClickButton;

    [Serializable]
    public class MosqueRecord
    {
        public string mosque_id;
        public string name;
        public string status;
        public double latitude;
        public double longitude;
        public string city;
        public string neighborhood;
        public string location;
        public string imam_id;
        public string google_map_url;

        [NonSerialized]
        public string imam_name;

        [NonSerialized]
        public double calculatedDistance = -1;

        [NonSerialized]
        public bool isSystemSupported = true;
    }

    [Serializable]
    public class ImamRecord
    {
        public string user_id;
        public string name;
    }

    internal event Action MosquesChanged;

    private const double DistanceRefreshThresholdKm = 0.01;

    private bool hasLoadedMosques;
    private (double Latitude, double Longitude)? distanceOrigin;
    private Dictionary<MosqueRecord, GameObject> visibleCards = new Dictionary<MosqueRecord, GameObject>();
    private List<MosqueRecord> allActiveMosques = new List<MosqueRecord>();
    private HashSet<string> userFavoriteMosqueIds = new HashSet<string>();
    private static bool hasPromptedLocationThisSession = false;

    private void Awake()
    {
        if (openSettingsButton != null)
        {
            openSettingsButton.onClick.RemoveAllListeners();
            openSettingsButton.onClick.AddListener(OnOpenSettingsClicked);
        }

        if (dismissPopupButton != null)
        {
            dismissPopupButton.onClick.RemoveAllListeners();
            dismissPopupButton.onClick.AddListener(CloseLocationPrompt);
        }

        if (bannerClickButton != null)
        {
            bannerClickButton.onClick.RemoveAllListeners();
            bannerClickButton.onClick.AddListener(ShowLocationPrompt);
        }

        if (favoriteRemoveConfirmPopup != null)
        {
            favoriteRemoveConfirmPopup.SetActive(false);
        }

        if (cancelRemoveFavoriteButton != null)
        {
            cancelRemoveFavoriteButton.onClick.RemoveAllListeners();
            cancelRemoveFavoriteButton.onClick.AddListener(() =>
            {
                if (favoriteRemoveConfirmPopup != null)
                    favoriteRemoveConfirmPopup.SetActive(false);

                pendingFavoriteRemovalCard = null;
            });
        }

        if (confirmRemoveFavoriteButton != null)
        {
            confirmRemoveFavoriteButton.onClick.RemoveAllListeners();
            confirmRemoveFavoriteButton.onClick.AddListener(ConfirmFavoriteRemoval);
        }

    }

    public void RequestFavoriteRemoval(MosqueCard card)
    {
        Debug.Log("HOME HEART REMOVAL CLICKED");

        if (card == null)
            return;

        pendingFavoriteRemovalCard = card;

        if (favoriteRemoveConfirmPopup != null)
        {
            favoriteRemoveConfirmPopup.SetActive(true);
            favoriteRemoveConfirmPopup.transform.SetAsLastSibling();
        }
    }

    private void ConfirmFavoriteRemoval()
    {
        if (pendingFavoriteRemovalCard == null)
            return;

        MosqueCard cardToRemove = pendingFavoriteRemovalCard;

        if (favoriteRemoveConfirmPopup != null)
            favoriteRemoveConfirmPopup.SetActive(false);

        pendingFavoriteRemovalCard = null;

        // نحول القلب إلى غير مفضل ثم نشغل نفس منطق الحذف الحالي
        cardToRemove.SetFavoriteStatus(false);
        ToggleFavorite(cardToRemove);
    }


    private void OnEnable()
    {
        GPSLocationService.StateChanged += OnLocationChanged;
        if (hasLoadedMosques)
        {
            CheckLocationAndPromptOnce();
            RefreshDistancesAndList();
        }
    }

    private void OnDisable()
    {
        GPSLocationService.StateChanged -= OnLocationChanged;
    }

    private void Start()
    {
        WorshipperRealtimeReceiver.isWorshipperInsideBroadcast = false;

        if (sectionTitleText != null)
        {
            sectionTitleText.text = ArabicSupport.Fix("المساجد القريبة المدعومة");
        }

        if (searchInputField != null)
        {
            var searchChanged = searchInputField.onValueChanged;
            bool hasInspectorBinding = Enumerable.Range(0, searchChanged.GetPersistentEventCount())
                .Any(index => searchChanged.GetPersistentTarget(index) == this &&
                              searchChanged.GetPersistentMethodName(index) == nameof(OnSearchValueChanged) &&
                              searchChanged.GetPersistentListenerState(index) != UnityEngine.Events.UnityEventCallState.Off);
            if (!hasInspectorBinding) searchChanged.AddListener(OnSearchValueChanged);
        }

        CheckLocationAndPromptOnce();
        StartCoroutine(FetchActiveMosques());
    }

    private void CheckLocationAndPromptOnce()
    {
        bool isGpsOn = GPSLocationService.Instance != null && GPSLocationService.Instance.CanUseLocation;

        if (locationAlertBanner != null)
        {
            locationAlertBanner.SetActive(!isGpsOn);
        }

        if (!isGpsOn && !hasPromptedLocationThisSession && locationPromptPopup != null)
        {
            hasPromptedLocationThisSession = true;
            ShowLocationPrompt();
        }
    }

    public void ShowLocationPrompt()
    {
        if (locationPromptPopup != null)
        {
            locationPromptPopup.SetActive(true);
            locationPromptPopup.transform.SetAsLastSibling();
        }
    }

    public void CloseLocationPrompt()
    {
        if (locationPromptPopup != null)
        {
            locationPromptPopup.SetActive(false);
        }
    }

    private void OnOpenSettingsClicked()
    {
        CloseLocationPrompt();
        if (LocationServiceManager.Instance != null)
            LocationServiceManager.Instance.OpenLocationSettings();
    }

    private void OnLocationChanged()
    {
        CheckLocationAndPromptOnce();
        if (!hasLoadedMosques) return;

        var gps = GPSLocationService.Instance;
        bool hasFix = gps != null && gps.HasLocationData;
        if (hasFix != distanceOrigin.HasValue ||
            (hasFix && LocationDistanceUtility.CalculateDistanceKm(
                distanceOrigin.Value.Latitude, distanceOrigin.Value.Longitude,
                gps.CurrentLatitude, gps.CurrentLongitude) >= DistanceRefreshThresholdKm))
        {
            RefreshDistancesAndList();
        }
    }

    public void RefreshMosques()
    {
        StartCoroutine(FetchActiveMosques());
    }

    private IEnumerator FetchActiveMosques()
    {
        List<MosqueRecord> supabaseMosques = new List<MosqueRecord>();
        Dictionary<string, string> imamsMap = new Dictionary<string, string>();

        if (config != null)
        {
            string imamsUrl = "https://" + config.supabaseUrl + ".supabase.co/rest/v1/imam?select=user_id,name";
            using (UnityWebRequest reqImams = UnityWebRequest.Get(imamsUrl))
            {
                reqImams.downloadHandler = new DownloadHandlerBuffer();
                reqImams.SetRequestHeader("apikey", config.publishableKey);
                reqImams.SetRequestHeader("Content-Type", "application/json");

                yield return reqImams.SendWebRequest();

                if (reqImams.result == UnityWebRequest.Result.Success)
                {
                    ImamRecord[] imams = JsonHelper.FromJson<ImamRecord>(reqImams.downloadHandler.text);
                    if (imams != null)
                    {
                        foreach (var im in imams)
                        {
                            if (!string.IsNullOrEmpty(im.user_id) && !imamsMap.ContainsKey(im.user_id))
                            {
                                imamsMap.Add(im.user_id, im.name);
                            }
                        }
                    }
                }
            }

            string url = "https://" + config.supabaseUrl +
                         ".supabase.co/rest/v1/mosque?status=eq.Active&select=mosque_id,name,status,latitude,longitude,city,neighborhood,location,imam_id,google_map_url";

            using (UnityWebRequest request = UnityWebRequest.Get(url))
            {
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("apikey", config.publishableKey);
                request.SetRequestHeader("Content-Type", "application/json");

                yield return request.SendWebRequest();

                if (request.result == UnityWebRequest.Result.Success)
                {
                    string rawJson = request.downloadHandler.text;
                    MosqueRecord[] records = JsonHelper.FromJson<MosqueRecord>(rawJson);
                    if (records != null && records.Length > 0)
                    {
                        foreach (var r in records)
                        {
                            r.isSystemSupported = true;

                            if (!string.IsNullOrEmpty(r.imam_id) && imamsMap.TryGetValue(r.imam_id, out string foundName))
                            {
                                r.imam_name = foundName;
                            }
                            else
                            {
                                r.imam_name = "غير محدد";
                            }
                        }
                        supabaseMosques = records.ToList();
                    }
                }
                else
                {
                    Debug.LogWarning($"[MosquesManager] خطأ في جلب بيانات Supabase: {request.error}");
                }
            }

            allActiveMosques = supabaseMosques;

            yield return StartCoroutine(FetchUserFavorites());
        }
        else
        {
            allActiveMosques = supabaseMosques;
        }

        hasLoadedMosques = true;
        RefreshDistancesAndList();
        MosquesChanged?.Invoke();
    }

    private IEnumerator FetchUserFavorites()
    {
        if (config == null) yield break;

        string userId = PlayerPrefs.GetString("user_id", "");
        string accessToken = PlayerPrefs.GetString("access_token", "");

        if (string.IsNullOrWhiteSpace(userId))
        {
            yield break;
        }

        string url = "https://" + config.supabaseUrl +
                     ".supabase.co/rest/v1/favourite_mosque?select=mosque_id&user_id=eq." +
                     UnityWebRequest.EscapeURL(userId);

        using (UnityWebRequest req = UnityWebRequest.Get(url))
        {
            req.SetRequestHeader("apikey", config.publishableKey);
            if (!string.IsNullOrWhiteSpace(accessToken))
            {
                req.SetRequestHeader("Authorization", "Bearer " + accessToken);
            }
            req.SetRequestHeader("Accept", "application/json");

            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success)
            {
                userFavoriteMosqueIds.Clear();
                string rawJson = req.downloadHandler.text;

                foreach (var m in allActiveMosques)
                {
                    if (!string.IsNullOrEmpty(m.mosque_id) &&
                        (rawJson.Contains($"\"mosque_id\":{m.mosque_id}") || rawJson.Contains($"\"mosque_id\":\"{m.mosque_id}\"")))
                    {
                        userFavoriteMosqueIds.Add(m.mosque_id);
                    }
                }
            }
        }
    }

    private void ToggleFavorite(MosqueCard card)
    {
        StartCoroutine(ToggleFavoriteCoroutine(card));
    }

    private IEnumerator ToggleFavoriteCoroutine(MosqueCard card)
    {
        if (config == null || string.IsNullOrEmpty(card.MosqueId)) yield break;

        string userId = PlayerPrefs.GetString("user_id", "");
        string accessToken = PlayerPrefs.GetString("access_token", "");

        if (string.IsNullOrWhiteSpace(userId)) yield break;

        bool isNowFav = card.IsFavorite;

        if (isNowFav)
        {
            string url = "https://" + config.supabaseUrl + ".supabase.co/rest/v1/favourite_mosque";
            string jsonBody = long.TryParse(card.MosqueId, out long numericId)
                ? $"{{\"user_id\":\"{userId}\",\"mosque_id\":{numericId}}}"
                : $"{{\"user_id\":\"{userId}\",\"mosque_id\":\"{card.MosqueId}\"}}";

            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonBody);

            using (UnityWebRequest req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
            {
                req.uploadHandler = new UploadHandlerRaw(bodyRaw);
                req.downloadHandler = new DownloadHandlerBuffer();
                req.SetRequestHeader("apikey", config.publishableKey);
                if (!string.IsNullOrWhiteSpace(accessToken))
                {
                    req.SetRequestHeader("Authorization", "Bearer " + accessToken);
                }
                req.SetRequestHeader("Content-Type", "application/json");
                req.SetRequestHeader("Prefer", "return=minimal");

                yield return req.SendWebRequest();

                if (req.result == UnityWebRequest.Result.Success)
                {
                    userFavoriteMosqueIds.Add(card.MosqueId);
                }
                else
                {
                    if (card != null) card.SetFavoriteStatus(false);
                }
            }
        }
        else
        {
            string url = "https://" + config.supabaseUrl +
                         ".supabase.co/rest/v1/favourite_mosque" +
                         "?user_id=eq." + UnityWebRequest.EscapeURL(userId) +
                         "&mosque_id=eq." + card.MosqueId;

            using (UnityWebRequest req = UnityWebRequest.Delete(url))
            {
                req.SetRequestHeader("apikey", config.publishableKey);
                if (!string.IsNullOrWhiteSpace(accessToken))
                {
                    req.SetRequestHeader("Authorization", "Bearer " + accessToken);
                }
                req.SetRequestHeader("Prefer", "return=minimal");

                yield return req.SendWebRequest();

                if (req.result == UnityWebRequest.Result.Success)
                {
                    userFavoriteMosqueIds.Remove(card.MosqueId);
                }
                else
                {
                    if (card != null) card.SetFavoriteStatus(true);
                }
            }
        }
    }

    internal static double GetDistanceFromCurrentLocation(MosqueRecord mosque)
    {
        var gps = GPSLocationService.Instance;
        if (gps == null || !gps.CanUseLocation || !gps.HasLocationData ||
            mosque.latitude == 0 || mosque.longitude == 0 ||
            !(Math.Abs(mosque.latitude) <= 90 && Math.Abs(mosque.longitude) <= 180))
        {
            return -1;
        }

        return LocationDistanceUtility.CalculateDistanceKm(
            gps.CurrentLatitude, gps.CurrentLongitude, mosque.latitude, mosque.longitude);
    }

    private void RefreshDistancesAndList()
    {
        var gps = GPSLocationService.Instance;
        distanceOrigin = gps != null && gps.HasLocationData
            ? (gps.CurrentLatitude, gps.CurrentLongitude)
            : null;

        foreach (var mosque in allActiveMosques)
            mosque.calculatedDistance = GetDistanceFromCurrentLocation(mosque);

        DisplaySearchResults(searchInputField != null ? searchInputField.text : "");
    }

    private void ProcessAndDisplayMosques(List<MosqueRecord> mosques)
    {
        List<MosqueRecord> sorted = mosques
            .OrderBy(m => m.calculatedDistance < 0 ? double.PositiveInfinity : m.calculatedDistance)
            .ThenBy(m => m.name)
            .ToList();

        PopulateUI(sorted);
    }

    private void PopulateUI(List<MosqueRecord> mosquesToDisplay)
    {
        if (mosquesListContainer == null) return;

        var nextCards = new Dictionary<MosqueRecord, GameObject>();
        var retainedCards = new HashSet<GameObject>();
        foreach (var mosque in mosquesToDisplay)
        {
            if (visibleCards.TryGetValue(mosque, out GameObject card) && card != null)
                retainedCards.Add(card);
        }

        foreach (Transform child in mosquesListContainer)
        {
            if (child.gameObject == noResultsText || retainedCards.Contains(child.gameObject))
                continue;

            child.gameObject.SetActive(false);
            Destroy(child.gameObject);
        }

        bool hasItems = mosquesToDisplay != null && mosquesToDisplay.Count > 0;

        if (noResultsText != null)
        {
            noResultsText.SetActive(!hasItems);

            if (!hasItems)
            {
                UpdateNoResultsMessage();
                noResultsText.transform.SetAsLastSibling();
            }
        }

        if (hasItems && mosqueCardPrefab != null)
        {
            foreach (var m in mosquesToDisplay)
            {
                bool reused = visibleCards.TryGetValue(m, out GameObject cardObj) && cardObj != null;
                if (!reused) cardObj = Instantiate(mosqueCardPrefab, mosquesListContainer);
                cardObj.SetActive(true);
                cardObj.transform.SetAsLastSibling();
                nextCards.Add(m, cardObj);
                MosqueCard card = cardObj.GetComponent<MosqueCard>();

                if (card != null)
                {
                    bool isMosqueFav = reused
                        ? card.IsFavorite
                        : userFavoriteMosqueIds.Contains(m.mosque_id);

                    card.SetupCard(
                        id: m.mosque_id,
                        name: m.name ?? "",
                        imam: !string.IsNullOrEmpty(m.imam_name) ? m.imam_name : "غير محدد",
                        cityName: string.IsNullOrEmpty(m.city) ? "الرياض" : m.city,
                        districtName: m.neighborhood ?? "",
                        distance: m.calculatedDistance,
                        isLive: reused && card.IsLiveStreaming,
                        isFav: isMosqueFav,
                        onDetails: (clickedCard) =>
                        {
                            if (mosqueDetailsView != null)
                            {
                                mosqueDetailsView.DisplayMosqueFromRecord(m);
                            }
                        },
                        onJoin: (card) =>
                       {
                           SelectedMosqueManager.SetSelectedMosque(
                               card.MosqueId,
                               card.MosqueName
                           );

                           Debug.Log($"[Join] Selected mosque: {card.MosqueName} ({card.MosqueId})");
                       },
                        onFav: (clickedCard) => ToggleFavorite(clickedCard)
                    );
                }
            }
        }

        visibleCards = nextCards;

        // 🚀 الأسطر السحرية لإجبار القائمة على الظهور وتحديث الأبعاد
        Canvas.ForceUpdateCanvases();
        if (mosquesListContainer is RectTransform containerRect)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(containerRect);
        }

        if (transform.parent is RectTransform mainContentRect)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(mainContentRect);
        }
    }

    private void UpdateNoResultsMessage()
    {
        TMP_Text messageText = noResultsText.GetComponent<TMP_Text>();
        if (messageText == null)
            messageText = noResultsText.GetComponentInChildren<TMP_Text>();

        if (messageText == null) return;

        bool isSearching = searchInputField != null && !string.IsNullOrWhiteSpace(searchInputField.text);

        if (isSearching)
        {
            messageText.text = ArabicSupport.Fix("لا توجد مساجد مدعومة مطابقة لبحثك.");
        }
        else
        {
            messageText.text = ArabicSupport.Fix("لا توجد مساجد متاحة حالياً.");
        }
    }

    public void OnSearchValueChanged(string query)
    {
        DisplaySearchResults(query);
    }

    private void DisplaySearchResults(string query)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            ProcessAndDisplayMosques(allActiveMosques);
            return;
        }

        string clean = query.Trim();

        var localMatches = allActiveMosques.Where(m =>
            (!string.IsNullOrEmpty(m.name) && m.name.IndexOf(clean, StringComparison.OrdinalIgnoreCase) >= 0) ||
            (!string.IsNullOrEmpty(m.neighborhood) && m.neighborhood.IndexOf(clean, StringComparison.OrdinalIgnoreCase) >= 0) ||
            (!string.IsNullOrEmpty(m.city) && m.city.IndexOf(clean, StringComparison.OrdinalIgnoreCase) >= 0)
        ).ToList();

        ProcessAndDisplayMosques(localMatches);
    }

    public List<MosqueRecord> GetAllActiveMosques()
    {
        return allActiveMosques;
    }

    public bool IsMosqueFavorite(string mosqueId)
    {
        return !string.IsNullOrEmpty(mosqueId) &&
               userFavoriteMosqueIds.Contains(mosqueId);
    }
}