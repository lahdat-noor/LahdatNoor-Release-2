using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

public class FavoriteMosquesListView : MonoBehaviour
{
    [Header("Supabase")]

    // إعدادات مشروع Supabase.
    [SerializeField] private SupabaseConfig config;

    [Header("Success Message")]
    [SerializeField] private GameObject successMessageObject;
    [SerializeField] private TMP_Text successMessageText;

    [Header("Favorite Mosque Card")]

    [Header("Remove Favorite Popup")]
    [SerializeField] private GameObject favoriteRemoveConfirmPopup;
    [SerializeField] private Button confirmRemoveFavoriteButton;
    [SerializeField] private Button cancelRemoveFavoriteButton;

    // الكارد الموجود داخل Content ونستخدمه كـ Template.
    [SerializeField] private GameObject cardTemplate;

    // Content الموجود داخل Scroll View.
    [SerializeField] private Transform cardsParent;

    [SerializeField] private WorshipperHomeNavigation homeNavigation;

    [Header("Search")]

    // حقل البحث عن المسجد بالاسم.
    [SerializeField] private TMP_InputField searchInputField;


    [Header("Empty State")]

    // الرسالة التي تظهر إذا لم توجد مساجد مفضلة.
    [SerializeField] private GameObject emptyFavoriteMosquesText;


    [Header("Details")]

    // صفحة تفاصيل المسجد المفضل.
    [SerializeField] private FavoriteMosqueDetailsView detailsView;


    // الكروت التي ينشئها السكربت.
    private readonly List<GameObject> generatedCards =
        new List<GameObject>();

    // المساجد المفضلة المحملة من Supabase.
    private readonly List<FavoriteMosqueRecord> loadedFavorites =
        new List<FavoriteMosqueRecord>();

    // Coroutine التحميل الحالية.
    private Coroutine loadingCoroutine;

    // يمنع تحديث البحث أثناء التحميل.
    private bool isLoading;

    private long pendingRemoveMosqueId;
    private string pendingRemoveMosqueName;
    /*
     * يمثل سجلًا من جدول favourite_mosque.
     */
    [Serializable]
    private class FavoriteMosqueRecord
    {
        public long mosque_id;
        public MosqueRecord mosque;
    }

    [Serializable]
    private class MosqueRecord
    {
        public long mosque_id;
        public string name;
        public string location;

        // نفس بيانات الموقع المستخدمة في تفاصيل المسجد العادية
        public string city;
        public string neighborhood;
        public double latitude;
        public double longitude;
        public string google_map_url;

        // رقم الإمام المرتبط بالمسجد
        public string imam_id;

        // نخزن بيانات الإمام هنا بعد جلبها
        public ImamRecord imam;
    }


    // بيانات الإمام.
    [Serializable]
    private class ImamRecord
    {
        public string name;
        public string email;
    }


    // JsonUtility لا يستطيع قراءة Array مباشرة.
    [Serializable]
    private class JsonArrayWrapper<T>
    {
        public T[] items;
    }


    private void OnEnable()
    {
        if (searchInputField != null)
        {
            searchInputField.onValueChanged.RemoveListener(
                OnSearchChanged
            );

            searchInputField.onValueChanged.AddListener(
                OnSearchChanged
            );
        }

        ReloadFavorites();
    }

    private void Awake()
    {
        if (favoriteRemoveConfirmPopup != null)
            favoriteRemoveConfirmPopup.SetActive(false);

        if (cancelRemoveFavoriteButton != null)
        {
            cancelRemoveFavoriteButton.onClick.RemoveAllListeners();

            cancelRemoveFavoriteButton.onClick.AddListener(() =>
            {
                if (favoriteRemoveConfirmPopup != null)
                    favoriteRemoveConfirmPopup.SetActive(false);
            });
        }

        if (confirmRemoveFavoriteButton != null)
        {
            confirmRemoveFavoriteButton.onClick.RemoveAllListeners();
            confirmRemoveFavoriteButton.onClick.AddListener(ConfirmRemoveFavorite);
        }
    }

    private void ConfirmRemoveFavorite()
    {
        StartCoroutine(RemoveFavoriteFromSupabase());
    }

    private IEnumerator RemoveFavoriteFromSupabase()
    {
        string userId =
            PlayerPrefs.GetString(
                "user_id",
                ""
            );

        string accessToken =
            PlayerPrefs.GetString(
                "access_token",
                ""
            );

        if (string.IsNullOrWhiteSpace(userId))
        {
            Debug.LogError(
                "FavoriteMosquesListView: user_id not found."
            );

            yield break;
        }

        if (config == null)
        {
            Debug.LogError(
                "FavoriteMosquesListView: SupabaseConfig is not connected."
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
            pendingRemoveMosqueId;

        using (UnityWebRequest request =
               UnityWebRequest.Delete(url))
        {
            request.SetRequestHeader(
                "apikey",
                config.publishableKey
            );

            if (!string.IsNullOrWhiteSpace(accessToken))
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
                    request.responseCode + "\n" +
                    "Error: " +
                    request.error + "\n" +
                    "Response: " +
                    request.downloadHandler.text
                );

                yield break;
            }
        }

        Debug.Log(
            "تمت إزالة " +
            pendingRemoveMosqueName +
            " من المفضلة"
        );

        if (favoriteRemoveConfirmPopup != null)
        {
            favoriteRemoveConfirmPopup.SetActive(false);
        }
        MosqueCard[] mosqueCards =
    UnityEngine.Object.FindObjectsByType<MosqueCard>(
        FindObjectsInactive.Include,
        FindObjectsSortMode.None
    );

        foreach (MosqueCard card in mosqueCards)
        {
            if (card != null &&
                card.MosqueId == pendingRemoveMosqueId.ToString())
            {
                card.SetFavoriteStatus(false);
            }
        }

        MosqueDetailsView mosqueDetails =
    UnityEngine.Object.FindFirstObjectByType<MosqueDetailsView>(
        FindObjectsInactive.Include
    );

        if (mosqueDetails != null)
        {
            mosqueDetails.SetFavoriteStatus(false);
        }

        ReloadFavorites();
        ShowRemoveSuccessMessage();
    }


    private void OnDisable()
    {
        if (searchInputField != null)
        {
            searchInputField.onValueChanged.RemoveListener(
                OnSearchChanged
            );
        }

        if (loadingCoroutine != null)
        {
            StopCoroutine(loadingCoroutine);
            loadingCoroutine = null;
        }

        if (isLoading &&
            GlobalUIManager.Instance != null)
        {
            GlobalUIManager.Instance.HideLoading();
        }

        isLoading = false;
    }


    public void ReloadFavorites()
    {
        if (!isActiveAndEnabled)
        {
            return;
        }

        if (loadingCoroutine != null)
        {
            StopCoroutine(loadingCoroutine);
        }

        loadingCoroutine =
            StartCoroutine(
                LoadFavoritesFromSupabase()
            );
    }


    private IEnumerator LoadFavoritesFromSupabase()
    {
        if (config == null)
        {
            Debug.LogError(
                "FavoriteMosquesListView: " +
                "SupabaseConfig is not connected."
            );

            ShowMessage(
                "تعذر تحميل المساجد المفضلة"
            );

            loadingCoroutine = null;
            yield break;
        }


        string userId =
            PlayerPrefs.GetString(
                "user_id",
                ""
            );

        if (string.IsNullOrWhiteSpace(userId))
        {
            Debug.LogError(
                "FavoriteMosquesListView: " +
                "No user_id was found."
            );

            ShowMessage(
                "تعذر تحديد المستخدم الحالي"
            );

            loadingCoroutine = null;
            yield break;
        }


        string accessToken =
            PlayerPrefs.GetString(
                "access_token",
                ""
            );



        if (string.IsNullOrWhiteSpace(accessToken))
        {
            Debug.LogError(
                "FavoriteMosquesListView: " +
                "No access token was found."
            );

            ShowMessage(
                "تعذر تحميل المساجد المفضلة"
            );

            loadingCoroutine = null;
            yield break;
        }


        if (GlobalUIManager.Instance != null)
        {
            GlobalUIManager.Instance.ShowLoading(
                "جاري تحميل المساجد المفضلة..."
            );
        }

        isLoading = true;


        loadedFavorites.Clear();
        ClearGeneratedCards();


        if (cardTemplate != null)
        {
            cardTemplate.SetActive(false);
        }


        if (emptyFavoriteMosquesText != null)
        {
            emptyFavoriteMosquesText.SetActive(false);
        }


        /*
         * هنا نجيب المسجد و imam_id فقط.
         *
         * ما نستخدم:
         * imam(name,email)
         *
         * لأن الاستجابة السابقة كانت ترجع imam = null.
         */
        string url =
            "https://" +
            config.supabaseUrl +
            ".supabase.co/rest/v1/favourite_mosque" +
"?select=mosque_id,mosque(mosque_id,name,location,city,neighborhood,latitude,longitude,google_map_url,imam_id)" +
"&user_id=eq." +
            UnityWebRequest.EscapeURL(userId) +
            "&order=mosque_id.asc";


        bool shouldRetryRequest = true;
        bool hasRefreshedToken = false;

        while (shouldRetryRequest)
        {
            shouldRetryRequest = false;

            // نقرأ أحدث Access Token قبل كل محاولة.
            accessToken =
                PlayerPrefs.GetString(
                    "access_token",
                    ""
                );

            using (UnityWebRequest request =
                   UnityWebRequest.Get(url))
            {
                SetSupabaseHeaders(
                    request,
                    accessToken
                );

                Debug.Log(
                    "FavoriteMosquesListView: " +
                    "Loading favorites for user: " +
                    userId
                );

                yield return request.SendWebRequest();

                // إذا انتهت الجلسة، نجددها مرة واحدة فقط.
                bool isSessionExpired =
                    request.responseCode == 401 ||
                    (
                        request.downloadHandler != null &&
                        request.downloadHandler.text
                            .Contains("JWT expired")
                    );

                if (isSessionExpired &&
                    !hasRefreshedToken)
                {
                    Debug.Log(
                        "FavoriteMosquesListView: " +
                        "Access token expired. Refreshing session..."
                    );

                    bool refreshSucceeded = false;

                    yield return StartCoroutine(
                        SupabaseSessionManager.RefreshAccessToken(
                            config,
                            success =>
                            {
                                refreshSucceeded = success;
                            }
                        )
                    );

                    if (refreshSucceeded)
                    {
                        hasRefreshedToken = true;
                        shouldRetryRequest = true;

                        Debug.Log(
                            "FavoriteMosquesListView: " +
                            "Session refreshed. Retrying favorites request."
                        );

                        continue;
                    }
                }

                // إذا فشل الطلب حتى بعد محاولة التجديد.
                if (request.result !=
                    UnityWebRequest.Result.Success)
                {
                    Debug.LogError(
                        "Failed to load favorite mosques.\n" +
                        "HTTP: " +
                        request.responseCode + "\n" +
                        "Error: " +
                        request.error + "\n" +
                        "Response: " +
                        request.downloadHandler.text + "\n" +
                        "URL: " +
                        url
                    );

                    isLoading = false;
                    loadingCoroutine = null;

                    ShowMessage(
                        "تعذر تحميل المساجد المفضلة"
                    );

                    if (GlobalUIManager.Instance != null)
                    {
                        GlobalUIManager.Instance.HideLoading();
                    }

                    yield break;
                }

                string json =
                    request.downloadHandler.text;

                Debug.Log(
                    "FavoriteMosquesListView response:\n" +
                    json
                );

                FavoriteMosqueRecord[] records =
                    ParseJsonArray<FavoriteMosqueRecord>(
                        json
                    );

                if (records != null)
                {
                    loadedFavorites.AddRange(
                        records
                    );
                }
            }
        }

        /*
         * بعد جلب المساجد،
         * نجيب بيانات الإمام لكل مسجد باستخدام imam_id.
         */
        foreach (FavoriteMosqueRecord favorite
                 in loadedFavorites)
        {
            if (favorite == null ||
                favorite.mosque == null)
            {
                continue;
            }


            if (string.IsNullOrWhiteSpace(
                    favorite.mosque.imam_id
                ))
            {
                continue;
            }


            yield return StartCoroutine(
                LoadImamData(
                    favorite.mosque,
                    accessToken
                )
            );
        }


        isLoading = false;
        loadingCoroutine = null;


        RefreshList();


        if (GlobalUIManager.Instance != null)
        {
            GlobalUIManager.Instance.HideLoading();
        }


        Debug.Log(
            "FavoriteMosquesListView: Loaded " +
            loadedFavorites.Count +
            " favorite mosques."
        );
    }


    /*
     * يجلب بيانات الإمام المرتبط بمسجد واحد.
     *
     * الربط:
     * mosque.imam_id
     * ->
     * imam.user_id
     */
    private IEnumerator LoadImamData(
      MosqueRecord mosque,
      string accessToken)
    {
        string imamUrl =
            "https://" +
            config.supabaseUrl +
            ".supabase.co/rest/v1/rpc/get_public_imam_info";

        string requestBody =
            "{\"p_imam_id\":\"" +
            mosque.imam_id +
            "\"}";

        byte[] bodyRaw =
            System.Text.Encoding.UTF8.GetBytes(
                requestBody
            );

        using (UnityWebRequest request =
               new UnityWebRequest(
                   imamUrl,
                   UnityWebRequest.kHttpVerbPOST
               ))
        {
            request.uploadHandler =
                new UploadHandlerRaw(
                    bodyRaw
                );

            request.downloadHandler =
                new DownloadHandlerBuffer();

            request.SetRequestHeader(
                "apikey",
                config.publishableKey
            );

            request.SetRequestHeader(
                "Authorization",
                "Bearer " + accessToken
            );

            request.SetRequestHeader(
                "Content-Type",
                "application/json"
            );

            request.SetRequestHeader(
                "Accept",
                "application/json"
            );

            yield return request.SendWebRequest();

            if (request.result !=
                UnityWebRequest.Result.Success)
            {
                Debug.LogError(
                    "FavoriteMosquesListView: " +
                    "Failed to load imam data from RPC.\n" +
                    "Mosque ID: " +
                    mosque.mosque_id + "\n" +
                    "Imam ID: " +
                    mosque.imam_id + "\n" +
                    "HTTP: " +
                    request.responseCode + "\n" +
                    "Error: " +
                    request.error + "\n" +
                    "Response: " +
                    request.downloadHandler.text
                );

                yield break;
            }

            string json =
                request.downloadHandler.text;

            Debug.Log(
                "FavoriteMosquesListView imam RPC response " +
                "for mosque " +
                mosque.mosque_id +
                ":\n" +
                json
            );

            ImamRecord[] imamRecords =
                ParseJsonArray<ImamRecord>(
                    json
                );

            if (imamRecords != null &&
                imamRecords.Length > 0)
            {
                mosque.imam =
                    imamRecords[0];
            }
        }
    }


    private void SetSupabaseHeaders(
        UnityWebRequest request,
        string accessToken)
    {
        request.SetRequestHeader(
            "apikey",
            config.publishableKey
        );

        request.SetRequestHeader(
            "Authorization",
            "Bearer " + accessToken
        );

        request.SetRequestHeader(
            "Accept",
            "application/json"
        );
    }


    private T[] ParseJsonArray<T>(
        string json)
    {
        if (string.IsNullOrWhiteSpace(json) ||
            json.Trim() == "[]")
        {
            return new T[0];
        }


        string wrappedJson =
            "{\"items\":" + json + "}";


        try
        {
            JsonArrayWrapper<T> wrapper =
                JsonUtility.FromJson<
                    JsonArrayWrapper<T>
                >(wrappedJson);


            return wrapper != null &&
                   wrapper.items != null
                ? wrapper.items
                : new T[0];
        }
        catch (Exception exception)
        {
            Debug.LogError(
                "FavoriteMosquesListView: " +
                "Failed to parse JSON.\n" +
                "Error: " +
                exception.Message + "\n" +
                "JSON: " +
                json
            );

            return new T[0];
        }
    }


    private void OnSearchChanged(
        string searchText)
    {
        if (isLoading)
        {
            return;
        }

        RefreshList(searchText);
    }


    public void RefreshList()
    {
        string searchText =
            searchInputField != null
                ? searchInputField.text
                : "";

        RefreshList(searchText);
    }


    private void RefreshList(
        string searchText)
    {
        ClearGeneratedCards();


        if (cardTemplate == null ||
            cardsParent == null)
        {
            Debug.LogWarning(
                "FavoriteMosquesListView: " +
                "Card Template or Cards Parent is missing."
            );

            return;
        }


        cardTemplate.SetActive(false);


        string normalizedSearchText =
     NormalizeArabicText(searchText);


        int totalFavoritesCount =
            loadedFavorites.Count;

        int displayedFavoritesCount = 0;


        foreach (FavoriteMosqueRecord favorite
                 in loadedFavorites)
        {
            if (favorite == null ||
                favorite.mosque == null)
            {
                continue;
            }


            string mosqueName =
                favorite.mosque.name ?? "";


            string normalizedMosqueName =
    NormalizeArabicText(mosqueName);

            if (!string.IsNullOrEmpty(normalizedSearchText) &&
                normalizedMosqueName.IndexOf(
                    normalizedSearchText,
                    StringComparison.OrdinalIgnoreCase
                ) < 0)
            {
                continue;
            }


            GameObject newCard =
                Instantiate(
                    cardTemplate,
                    cardsParent
                );


            newCard.name =
                "FavoriteMosqueCard_" +
                favorite.mosque_id;


            TMP_Text mosqueNameText =
                newCard.transform
                    .Find("MosqueNameText")
                    ?.GetComponent<TMP_Text>();

            Button favoriteHeartButton =
    newCard.transform
        .Find("FavoriteHeartButtonArea")
        ?.GetComponent<Button>();


            if (mosqueNameText != null)
            {
                mosqueNameText.text =
                    ArabicSupport.Fix(
                        mosqueName
                    );
            }


            Button cardButton =
                newCard.GetComponent<Button>();


            if (cardButton == null)
            {
                cardButton =
                    newCard.AddComponent<Button>();
            }


            /*
             * نحفظ قيم المسجد الحالي في متغيرات مستقلة
             * حتى كل كارد يفتح بيانات المسجد الصحيح.
             */
            long selectedMosqueId =
                favorite.mosque.mosque_id;

            string selectedMosqueName =
                favorite.mosque.name ?? "";

            string selectedLocation =
                favorite.mosque.location ?? "";

            string selectedCity =
    favorite.mosque.city ?? "";

            string selectedNeighborhood =
                favorite.mosque.neighborhood ?? "";

            double selectedLatitude =
                favorite.mosque.latitude;

            double selectedLongitude =
                favorite.mosque.longitude;

            string selectedGoogleMapUrl =
                favorite.mosque.google_map_url ?? "";


            string selectedImamName =
                favorite.mosque.imam != null
                    ? favorite.mosque.imam.name ?? ""
                    : "";

            string selectedImamEmail =
                favorite.mosque.imam != null
                    ? favorite.mosque.imam.email ?? ""
                    : "";


            cardButton.onClick
                .RemoveAllListeners();

            if (favoriteHeartButton != null)
            {
                Debug.Log("HEART BUTTON CLICKED!");

                favoriteHeartButton.onClick.RemoveAllListeners();

                favoriteHeartButton.onClick.AddListener(() =>
                {
                    pendingRemoveMosqueId = selectedMosqueId;
                    pendingRemoveMosqueName = selectedMosqueName;

                    if (favoriteRemoveConfirmPopup != null)
                        favoriteRemoveConfirmPopup.SetActive(true);
                });
            }



            cardButton.onClick.AddListener(
                () =>
                {
                    if (detailsView != null)
                    {
                        detailsView.DisplayMosque(
    selectedMosqueId,
    selectedMosqueName,
    selectedLocation,
    selectedCity,
    selectedNeighborhood,
    selectedLatitude,
    selectedLongitude,
    selectedGoogleMapUrl,
    selectedImamName,
    selectedImamEmail
);

                        if (homeNavigation != null)
                        {
                            homeNavigation.ShowFavoriteMosqueDetails();
                        }
                        else
                        {
                            Debug.LogError(
                                "FavoriteMosquesListView: Home Navigation is not connected."
                            );
                        }
                    }
                    else
                    {
                        Debug.LogWarning(
                            "FavoriteMosquesListView: " +
                            "Details View is not connected."
                        );
                    }
                }
            );


            newCard.SetActive(true);

            generatedCards.Add(newCard);

            displayedFavoritesCount++;
        }


        UpdateEmptyState(
            totalFavoritesCount,
            displayedFavoritesCount,
            searchText
        );


        Canvas.ForceUpdateCanvases();


        RectTransform cardsParentRect =
            cardsParent as RectTransform;


        if (cardsParentRect != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(
                cardsParentRect
            );
        }
    }


    private void UpdateEmptyState(
        int totalFavoritesCount,
        int displayedFavoritesCount,
        string searchText)
    {
        if (emptyFavoriteMosquesText == null)
        {
            return;
        }


        bool shouldShowMessage =
            displayedFavoritesCount == 0;


        emptyFavoriteMosquesText.SetActive(
            shouldShowMessage
        );


        if (!shouldShowMessage)
        {
            return;
        }


        TMP_Text emptyMessageText =
            emptyFavoriteMosquesText
                .GetComponent<TMP_Text>();


        if (emptyMessageText == null)
        {
            return;
        }


        bool isSearching =
            !string.IsNullOrWhiteSpace(
                searchText
            );


        string message;


        if (totalFavoritesCount == 0)
        {
            message =
                "لا توجد مساجد في المفضلة حاليًا";
        }
        else if (isSearching)
        {
            message =
                "لا يوجد مسجد بهذا الاسم في المفضلة";
        }
        else
        {
            message =
                "لا توجد مساجد في المفضلة حاليًا";
        }


        emptyMessageText.text =
            ArabicSupport.Fix(message);
    }


    private void ShowMessage(
        string message)
    {
        if (emptyFavoriteMosquesText == null)
        {
            return;
        }


        emptyFavoriteMosquesText.SetActive(true);


        TMP_Text messageText =
            emptyFavoriteMosquesText
                .GetComponent<TMP_Text>();


        if (messageText != null)
        {
            messageText.text =
                ArabicSupport.Fix(message);
        }
    }


    public void ShowRemoveSuccessMessage()
    {
        if (successMessageText != null)
        {
            successMessageText.text =
                ArabicSupport.Fix(
                    "تمت إزالة المسجد من المفضلة بنجاح"
                );
        }

        if (successMessageObject != null)
        {
            successMessageObject.SetActive(true);
        }

        StartCoroutine(HideSuccessMessageAfterDelay());
    }


    private IEnumerator HideSuccessMessageAfterDelay()
    {
        yield return new WaitForSeconds(2f);

        if (successMessageObject != null)
        {
            successMessageObject.SetActive(false);
        }
    }
    
    private void ClearGeneratedCards()
    {
        foreach (GameObject generatedCard
                 in generatedCards)
        {
            if (generatedCard != null)
            {
                Destroy(generatedCard);
            }
        }


        generatedCards.Clear();
    }

    private string NormalizeArabicText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return "";

        string normalized = text
            .Trim()
            .ToLower()
            .Replace("أ", "ا")
            .Replace("إ", "ا")
            .Replace("آ", "ا")
            .Replace("ة", "ه")
            .Replace("ى", "ي")
            .Replace("ؤ", "و")
            .Replace("ئ", "ي")
            .Replace("ـ", "")
            .Replace("َ", "")
            .Replace("ً", "")
            .Replace("ُ", "")
            .Replace("ٌ", "")
            .Replace("ِ", "")
            .Replace("ٍ", "")
            .Replace("ْ", "")
            .Replace("ّ", "");

        while (normalized.Contains("  "))
        {
            normalized = normalized.Replace("  ", " ");
        }

        return normalized;
    }
}