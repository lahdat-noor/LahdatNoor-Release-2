using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.UI;

public class MosqueMapViewer : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("UI References")]
    [SerializeField] private RawImage mapRawImage;
    [SerializeField] private RectTransform pinsContainer;
    [SerializeField] private TMP_InputField searchInputFieldRef;

    [Header("Custom Pin Sprites")]
    [Tooltip("’Ê—… «·œ»Ê” »’Ì€… Sprite")]
    [SerializeField] private Sprite pinSprite;

    [Header("Zoom Buttons («Œ Ì«—Ì)")]
    [SerializeField] private Button zoomInButton;
    [SerializeField] private Button zoomOutButton;

    [Header("Details Card Popup Containers")]
    [SerializeField] private GameObject pinDetailsPopup;
    [Tooltip("«”Õ»Ì ﬂ«∆‰ SupportedCard Â‰«")]
    [SerializeField] private GameObject supportedCard;
    [Tooltip("«”Õ»Ì ﬂ«∆‰ UnsupportedCard Â‰«")]
    [SerializeField] private GameObject unsupportedCard;

    [Header("Supported Card UI References")]
    [SerializeField] private TMP_Text supportedMosqueName;
    [SerializeField] private TMP_Text supportedStatusText;
    [SerializeField] private Button popupDetailsButton;

    [Header("Unsupported Card UI References")]
    [SerializeField] private TMP_Text unsupportedMosqueName;
    [SerializeField] private TMP_Text unsupportedStatusText;

    [Header("Status Feedback (Toast)")]
    [Tooltip("«”Õ»Ì ﬂ«∆‰ UpdateStatusToast Â‰«")]
    [SerializeField] private GameObject updateStatusToast;
    [SerializeField] private TMP_Text toastText;

    [Header("Managers")]
    [SerializeField] private WorshipperMosquesManager mosquesManager;
    [SerializeField] private MosqueDetailsView mosqueDetailsView;

    [Header("LocationIQ Settings")]
    [SerializeField] private string locationIqApiKey = "pk.2775ecec27cd73cc3885e207dd7d1ece";
    [Range(10, 18)]
    [SerializeField] private int mapZoom = 14;

    [Header("User Location Setup")]
    [Tooltip("«”Õ»Ì ﬂ«∆‰ «·‰ﬁÿ… «·“—ﬁ«¡ «·„ÊÃÊœ ›Ì «·‹ Hierarchy Â‰«")]
    [SerializeField] private RectTransform userLocationMarkerUI;

    private double centerLat;
    private double centerLon;
    private bool hasCenter;
    private bool autoCenter = true;
    private int mapRequestVersion;
    private int searchVersion;
    private string pendingGeocodeQuery;
    private MapView displayedView;
    private Vector2 displayedRectSize;
    private Texture2D displayedTexture;

    private struct MapView
    {
        public double Latitude;
        public double Longitude;
        public int Zoom;
        public int Width;
        public int Height;
        public WorshipperMosquesManager.MosqueRecord UnsupportedMosque;
    }

    private List<GameObject> activePins = new List<GameObject>();
    private WorshipperMosquesManager.MosqueRecord selectedMosque;

    private WorshipperMosquesManager.MosqueRecord searchedUnsupportedMosque = null;
    private Vector2 dragStartPos;

    private void Awake()
    {
        if (pinsContainer == null && mapRawImage != null)
        {
            pinsContainer = mapRawImage.rectTransform;
        }

        if (pinDetailsPopup != null) pinDetailsPopup.SetActive(false);
        if (updateStatusToast != null) updateStatusToast.SetActive(false);

        if (popupDetailsButton != null)
        {
            popupDetailsButton.onClick.RemoveAllListeners();
            popupDetailsButton.onClick.AddListener(OnPopupDetailsClicked);
        }

        if (zoomInButton != null)
        {
            zoomInButton.onClick.RemoveAllListeners();
            zoomInButton.onClick.AddListener(ZoomIn);
        }

        if (zoomOutButton != null)
        {
            zoomOutButton.onClick.RemoveAllListeners();
            zoomOutButton.onClick.AddListener(ZoomOut);
        }
    }

    private void OnEnable()
    {
        GPSLocationService.StateChanged += OnLocationChanged;
        if (mosquesManager != null) mosquesManager.MosquesChanged += OnMosquesChanged;

        if (displayedTexture != null) SpawnMapPins();
        else RefreshMarker();

        RefreshOpenCard();
        LoadInteractiveMap();
        if (pendingGeocodeQuery != null) SearchAndRecenter(pendingGeocodeQuery);
    }

    private void OnDisable()
    {
        GPSLocationService.StateChanged -= OnLocationChanged;
        if (mosquesManager != null) mosquesManager.MosquesChanged -= OnMosquesChanged;
        mapRequestVersion++;
        searchVersion++;
        StopAllCoroutines();
        if (userLocationMarkerUI != null) userLocationMarkerUI.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        if (displayedTexture != null) Destroy(displayedTexture);
    }

    private void LateUpdate()
    {
        if (displayedTexture != null && mapRawImage.rectTransform.rect.size != displayedRectSize)
            SpawnMapPins();
    }

    private void OnLocationChanged()
    {
        RefreshMarker();
        RefreshOpenCard();
        if (TryCenterOnFirstFix()) LoadInteractiveMap();
    }

    private bool TryCenterOnFirstFix()
    {
        var gps = GPSLocationService.Instance;
        if (!autoCenter || gps == null || !gps.HasLocationData) return false;

        centerLat = gps.CurrentLatitude;
        centerLon = gps.CurrentLongitude;
        hasCenter = true;
        autoCenter = false;
        return true;
    }

    private void OnMosquesChanged()
    {
        if (displayedTexture != null) SpawnMapPins();
    }

    private void RefreshOpenCard()
    {
        if (selectedMosque != null && selectedMosque.isSystemSupported &&
            pinDetailsPopup != null && pinDetailsPopup.activeSelf)
        {
            UpdateSupportedCardDistance(selectedMosque);
        }
    }

    public void ZoomIn()
    {
        if (mapZoom < 18)
        {
            mapZoom++;
            autoCenter = false;
            LoadInteractiveMap();
        }
    }

    public void ZoomOut()
    {
        if (mapZoom > 11)
        {
            mapZoom--;
            autoCenter = false;
            LoadInteractiveMap();
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        dragStartPos = eventData.position;
    }

    public void OnDrag(PointerEventData eventData)
    {
        eventData.Use();
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        eventData.Use();

        Vector2 totalDelta = eventData.position - dragStartPos;
        if (totalDelta.magnitude < 15f) return;

        if (displayedTexture == null) return;

        RectTransform imageRect = mapRawImage.rectTransform;
        Rect rect = imageRect.rect;
        if (rect.width <= 0 || rect.height <= 0) return;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                imageRect, dragStartPos, eventData.pressEventCamera, out Vector2 start) ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                imageRect, eventData.position, eventData.pressEventCamera, out Vector2 end))
            return;

        Vector2 delta = end - start;
        double scale = WorldSize(displayedView.Zoom);
        double x = (displayedView.Longitude + 180.0) / 360.0 - delta.x / rect.width * displayedView.Width / scale;
        double y = LatitudeToWorldY(displayedView.Latitude) + delta.y / rect.height * displayedView.Height / scale;

        centerLon = (x - Math.Floor(x)) * 360.0 - 180.0;
        y = Math.Max(0, Math.Min(1, y));
        centerLat = Math.Atan(Math.Sinh(Math.PI * (1 - 2 * y))) * 180.0 / Math.PI;
        autoCenter = false;

        LoadInteractiveMap();
    }

    public void OnSearchButtonClicked()
    {
        if (searchInputFieldRef != null)
        {
            SearchAndRecenter(searchInputFieldRef.text);
        }
    }

    public void SearchAndRecenter(string query)
    {
        int version = ++searchVersion;
        pendingGeocodeQuery = null;
        if (string.IsNullOrWhiteSpace(query)) return;
        query = query.Trim();
        autoCenter = false;

        WorshipperMosquesManager.MosqueRecord localMatch = FindLocalDatabaseMosque(query);
        if (localMatch != null)
        {
            searchedUnsupportedMosque = null;
            centerLat = localMatch.latitude;
            centerLon = localMatch.longitude;
            hasCenter = true;
            LoadInteractiveMap();
            OnPinClicked(localMatch);
            return;
        }

        string mosqueSpecificQuery = (query.StartsWith("„”Ãœ") || query.StartsWith("Ã«„⁄")) ? query : "„”Ãœ " + query;
        pendingGeocodeQuery = query;
        if (isActiveAndEnabled)
            StartCoroutine(GeocodeMosqueOnly(mosqueSpecificQuery, query, version));
    }

    private WorshipperMosquesManager.MosqueRecord FindLocalDatabaseMosque(string query)
    {
        if (mosquesManager == null) return null;
        List<WorshipperMosquesManager.MosqueRecord> list = mosquesManager.GetAllActiveMosques();
        if (list == null) return null;

        foreach (var m in list)
        {
            if (m.isSystemSupported &&
               (m.name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                (!string.IsNullOrEmpty(m.neighborhood) && m.neighborhood.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)))
            {
                return m;
            }
        }
        return null;
    }

    private IEnumerator GeocodeMosqueOnly(string fullQuery, string originalUserQuery, int version)
    {
        string encoded = UnityWebRequest.EscapeURL(fullQuery);
        string riyadhViewbox = "46.45,24.45,47.05,25.05";
        string url = $"https://us1.locationiq.com/v1/search?key={locationIqApiKey}&q={encoded}&tag=amenity:place_of_worship&format=json&viewbox={riyadhViewbox}&bounded=1&accept-language=ar&limit=1";

        using (UnityWebRequest req = UnityWebRequest.Get(url))
        {
            req.timeout = 20;
            yield return req.SendWebRequest();
            if (version != searchVersion) yield break;

            pendingGeocodeQuery = null;
            if (req.result == UnityWebRequest.Result.Success)
            {
                var json = req.downloadHandler.text;

                bool isActualMosque = json.Contains("\"type\":\"place_of_worship\"") ||
                                     json.Contains("\"class\":\"amenity\"") ||
                                     originalUserQuery.Contains("„”Ãœ") ||
                                     originalUserQuery.Contains("Ã«„⁄");

                if (isActualMosque)
                {
                    int latIdx = json.IndexOf("\"lat\":");
                    int lonIdx = json.IndexOf("\"lon\":");

                    if (latIdx != -1 && lonIdx != -1)
                    {
                        string latStr = json.Substring(latIdx + 6).Split(',')[0].Replace("\"", "").Trim();
                        string lonStr = json.Substring(lonIdx + 6).Split(new char[] { ',', '}' })[0].Replace("\"", "").Trim();

                        if (double.TryParse(latStr, NumberStyles.Any, CultureInfo.InvariantCulture, out double newLat) &&
                            double.TryParse(lonStr, NumberStyles.Any, CultureInfo.InvariantCulture, out double newLon))
                        {
                            centerLat = newLat;
                            centerLon = newLon;
                            hasCenter = true;

                            searchedUnsupportedMosque = new WorshipperMosquesManager.MosqueRecord
                            {
                                name = originalUserQuery,
                                latitude = newLat,
                                longitude = newLon,
                                isSystemSupported = false // Â‰« ‰Õœœ √‰Â €Ì— „œ⁄Ê„ ·Ì’»Õ «·œ»Ê” √Õ„—
                            };

                            LoadInteractiveMap();
                            OnPinClicked(searchedUnsupportedMosque);
                            yield break;
                        }
                    }
                }
            }

            searchedUnsupportedMosque = null;
            if (pinDetailsPopup != null) pinDetailsPopup.SetActive(false);
            LoadInteractiveMap();

            ShowToast("·„ Ì „ «·⁄ÀÊ— ⁄·Ï „”Ãœ »Â–« «·«”„");
        }
    }

    public void ShowToast(string message)
    {
        if (updateStatusToast != null)
        {
            if (toastText != null)
            {
                toastText.text = ArabicSupport.Fix(message);
            }
            updateStatusToast.SetActive(true);
            updateStatusToast.transform.SetAsLastSibling();
            CancelInvoke(nameof(HideToast));
            Invoke(nameof(HideToast), 3.0f);
        }
    }

    private void HideToast()
    {
        if (updateStatusToast != null)
        {
            updateStatusToast.SetActive(false);
        }
    }

    public void LoadInteractiveMap()
    {
        if (!isActiveAndEnabled || mapRawImage == null) return;

        TryCenterOnFirstFix();
        if (!hasCenter)
        {
            centerLat = LocationServiceManager.Instance?.DefaultLatitude ?? LocationServiceManager.FallbackLatitude;
            centerLon = LocationServiceManager.Instance?.DefaultLongitude ?? LocationServiceManager.FallbackLongitude;
            hasCenter = true;
        }

        StartCoroutine(FetchMapAndCreatePins(++mapRequestVersion));
    }

    private IEnumerator FetchMapAndCreatePins(int version)
    {
        // Let the tab layout settle before measuring the visible map.
        yield return null;
        if (version != mapRequestVersion) yield break;

        Rect rect = mapRawImage.rectTransform.rect;
        var view = new MapView
        {
            Latitude = ClampLatitude(centerLat),
            Longitude = centerLon,
            Zoom = mapZoom,
            Width = Mathf.Clamp(Mathf.RoundToInt((rect.width > 0 ? rect.width : 600) / 1.8f), 200, 600),
            Height = Mathf.Clamp(Mathf.RoundToInt((rect.height > 0 ? rect.height : 600) / 1.8f), 200, 600),
            UnsupportedMosque = searchedUnsupportedMosque
        };

        string latStr = view.Latitude.ToString(CultureInfo.InvariantCulture);
        string lonStr = view.Longitude.ToString(CultureInfo.InvariantCulture);
        string mapUrl = $"https://maps.locationiq.com/v3/staticmap?key={locationIqApiKey}&center={latStr},{lonStr}&zoom={view.Zoom}&size={view.Width}x{view.Height}&format=png";

        using (UnityWebRequest req = UnityWebRequestTexture.GetTexture(mapUrl))
        {
            req.timeout = 20;
            yield return req.SendWebRequest();
            Texture2D texture = req.result == UnityWebRequest.Result.Success
                ? DownloadHandlerTexture.GetContent(req)
                : null;

            if (version != mapRequestVersion)
            {
                if (texture != null) Destroy(texture);
                yield break;
            }

            if (texture == null)
            {
                if (displayedTexture != null)
                {
                    centerLat = displayedView.Latitude;
                    centerLon = displayedView.Longitude;
                    mapZoom = displayedView.Zoom;
                    searchedUnsupportedMosque = displayedView.UnsupportedMosque;
                }
                yield break;
            }

            texture.filterMode = FilterMode.Bilinear;
            view.Width = texture.width;
            view.Height = texture.height;
            Texture2D previousTexture = displayedTexture;
            displayedTexture = texture;
            displayedView = view;
            mapRawImage.texture = texture;
            SpawnMapPins();
            if (previousTexture != null) Destroy(previousTexture);
        }
    }

    private void RefreshMarker()
    {
        if (userLocationMarkerUI == null) return;

        var gps = GPSLocationService.Instance;
        Vector2 localPosition = default;
        bool visible = displayedTexture != null && gps != null && gps.CanUseLocation && gps.HasLocationData &&
                       TryProjectPin(gps.CurrentLatitude, gps.CurrentLongitude, out localPosition);

        userLocationMarkerUI.gameObject.SetActive(visible);
        if (visible) userLocationMarkerUI.anchoredPosition = localPosition;
    }

    private void SpawnMapPins()
    {
        displayedRectSize = mapRawImage.rectTransform.rect.size;

        foreach (var pin in activePins)
        {
            if (pin == null) continue;
            pin.SetActive(false);
            Destroy(pin);
        }
        activePins.Clear();

        if (mosquesManager != null)
        {
            foreach (var mosque in mosquesManager.GetAllActiveMosques())
            {
                if (mosque.isSystemSupported && mosque.latitude != 0 && mosque.longitude != 0 &&
                    TryProjectPin(mosque.latitude, mosque.longitude, out Vector2 localPosition))
                {
                    CreateInteractivePin(mosque, localPosition);
                }
            }
        }

        var unsupported = displayedView.UnsupportedMosque;
        if (unsupported != null && TryProjectPin(unsupported.latitude, unsupported.longitude, out Vector2 unsupportedPosition))
            CreateInteractivePin(unsupported, unsupportedPosition);

        RefreshMarker();
        if (userLocationMarkerUI != null) userLocationMarkerUI.SetAsLastSibling();
        if (pinDetailsPopup != null) pinDetailsPopup.transform.SetAsLastSibling();
        if (updateStatusToast != null && updateStatusToast.activeSelf)
            updateStatusToast.transform.SetAsLastSibling();
    }

    private void CreateInteractivePin(WorshipperMosquesManager.MosqueRecord mosque, Vector2 localPos)
    {
        GameObject pinObj = new GameObject($"Pin_{mosque.name}", typeof(RectTransform), typeof(Image), typeof(Button));
        pinObj.transform.SetParent(pinsContainer, false);

        RectTransform rt = pinObj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.0f);
        rt.sizeDelta = new Vector2(32, 42);
        rt.anchoredPosition = localPos;

        Image img = pinObj.GetComponent<Image>();
        if (pinSprite != null)
        {
            img.sprite = pinSprite;
        }

        // «·œ»Ê” »ÌﬂÊ‰ √Œ÷— ≈–« „œ⁄Ê„° Ê√Õ„— ≈–« €Ì— „œ⁄Ê„
        img.color = mosque.isSystemSupported ? new Color(0.18f, 0.8f, 0.44f, 1f) : new Color(0.85f, 0.25f, 0.2f, 1f);

        Button btn = pinObj.GetComponent<Button>();
        btn.onClick.AddListener(() => OnPinClicked(mosque));

        activePins.Add(pinObj);
    }

    private void OnPinClicked(WorshipperMosquesManager.MosqueRecord mosque)
    {
        selectedMosque = mosque;

        if (pinDetailsPopup != null)
        {
            pinDetailsPopup.SetActive(true);
            pinDetailsPopup.transform.SetAsLastSibling();

            if (mosque.isSystemSupported)
            {
                if (supportedCard != null)
                {
                    supportedCard.SetActive(true);

                    if (supportedMosqueName != null)
                        supportedMosqueName.text = ArabicSupport.Fix(mosque.name);

                    if (supportedStatusText != null)
                    {
                        supportedStatusText.text = ArabicSupport.Fix(!string.IsNullOrEmpty(mosque.neighborhood) ? mosque.neighborhood : "„”Ãœ „œ⁄Ê„ »«·‰Ÿ«„");
                        supportedStatusText.color = Color.black;
                    }

                    UpdateSupportedCardDistance(mosque);
                }

                if (unsupportedCard != null) unsupportedCard.SetActive(false);
            }
            else
            {
                // -- Â‰« ·ÊÃÌﬂ «·ﬂ«—œ €Ì— «·„œ⁄Ê„ --
                if (supportedCard != null) supportedCard.SetActive(false);
                if (unsupportedCard != null) unsupportedCard.SetActive(true);

                if (unsupportedMosqueName != null)
                    unsupportedMosqueName.text = ArabicSupport.Fix(mosque.name);

                if (unsupportedStatusText != null)
                {
                    unsupportedStatusText.text = ArabicSupport.Fix("Â–« «·„”Ãœ €Ì— „”Ã· ›Ì ‰Ÿ«„ ·ÕŸ… ‰Ê— Õ«·Ì«");
                    unsupportedStatusText.color = new Color(0.85f, 0.25f, 0.2f, 1f);
                }
            }
        }
    }

    private void UpdateSupportedCardDistance(WorshipperMosquesManager.MosqueRecord mosque)
    {
        if (supportedCard == null) return;
        MosqueCard cardScript = supportedCard.GetComponent<MosqueCard>();
        if (cardScript != null)
        {
            cardScript.SetupCard(
                id: mosque.mosque_id,
                name: mosque.name ?? "",
                imam: !string.IsNullOrEmpty(mosque.imam_name) ? mosque.imam_name : "€Ì— „Õœœ",
                cityName: string.IsNullOrEmpty(mosque.city) ? "«·—Ì«÷" : mosque.city,
                districtName: mosque.neighborhood ?? "",
                distance: WorshipperMosquesManager.GetDistanceFromCurrentLocation(mosque),
                isLive: false,
                isFav: false,
                onDetails: (card) =>
                {
                    OnPopupDetailsClicked();
                }
            );
        }
    }

    private void OnPopupDetailsClicked()
    {
        if (selectedMosque == null) return;

        if (selectedMosque.isSystemSupported && mosqueDetailsView != null)
        {
            mosqueDetailsView.DisplayMosqueFromRecord(selectedMosque);
        }
    }

    private bool TryProjectPin(double latitude, double longitude, out Vector2 localPosition)
    {
        double scale = WorldSize(displayedView.Zoom);
        double longitudeOffset = (longitude - displayedView.Longitude) / 360.0;
        longitudeOffset -= Math.Floor(longitudeOffset + 0.5);
        double x = longitudeOffset * scale;
        double y = (LatitudeToWorldY(displayedView.Latitude) - LatitudeToWorldY(latitude)) * scale;

        Rect rect = mapRawImage.rectTransform.rect;
        localPosition = new Vector2(
            (float)(x * rect.width / displayedView.Width),
            (float)(y * rect.height / displayedView.Height));

        return rect.width > 0 && rect.height > 0 &&
               Math.Abs(x) <= displayedView.Width / 2.0 && Math.Abs(y) <= displayedView.Height / 2.0;
    }

    private static double WorldSize(int zoom) => 256.0 * Math.Pow(2, zoom);

    private static double ClampLatitude(double latitude) => Math.Max(-85.05112878, Math.Min(85.05112878, latitude));

    private static double LatitudeToWorldY(double latitude)
    {
        double sine = Math.Sin(ClampLatitude(latitude) * Math.PI / 180.0);
        return 0.5 - Math.Log((1 + sine) / (1 - sine)) / (4 * Math.PI);
    }
}
