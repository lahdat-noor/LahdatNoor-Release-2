
using System;
using System.Collections;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.UI;

public class ImamMosqueLocationPicker : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("UI References")]
    [SerializeField] private MosqueRequestForm requestForm;
    [SerializeField] private RawImage mapImage;
    [SerializeField] private TMP_Text coordinatesLabel;
    [SerializeField] private Button confirmButton;
    [SerializeField] private Button zoomInButton;
    [SerializeField] private Button zoomOutButton;

    [Header("Search UI (optional)")]
    [SerializeField] private TMP_InputField searchInputField;
    [SerializeField] private Button searchButton;
    [SerializeField] private TMP_Text searchStatusLabel;

    [Header("LocationIQ")]
    [SerializeField] private string locationIqKey;

    [Header("Starting Location")]
    [SerializeField] private double initialLatitude = 24.7136;
    [SerializeField] private double initialLongitude = 46.6753;
    [SerializeField, Range(11, 18)] private int zoom = 16;

    private const double MaxLatitude = 85.05112878;
    private const int MaxImageSize = 600;

    // Approximate Riyadh search bounds, not an official city boundary.
    private const double RiyadhMinLat = 24.35;
    private const double RiyadhMaxLat = 25.15;
    private const double RiyadhMinLon = 46.30;
    private const double RiyadhMaxLon = 47.15;

    private static bool IsWithinRiyadhSearchArea(double lat, double lon)
    {
        return lat >= RiyadhMinLat && lat <= RiyadhMaxLat &&
               lon >= RiyadhMinLon && lon <= RiyadhMaxLon;
    }

    private double centerLat;
    private double centerLon;

    private Vector2 dragStart;

    private Coroutine activeSearch;
    private int searchVersion;
    private bool searchInProgress;

    [Serializable]
    private class SearchResult
    {
        public string lat;
        public string lon;
        public string display_name;
    }

    [Serializable]
    private class SearchResultsWrapper
    {
        public SearchResult[] results;
    }

    private Coroutine activeLoad;
    private Texture2D currentTexture;

    private int imageWidth;
    private int imageHeight;
    private int requestVersion;

    private bool mapIsReady;

    public bool HasConfirmedLocation { get; private set; }
    public double ConfirmedLatitude { get; private set; }
    public double ConfirmedLongitude { get; private set; }

    public string ConfirmedGoogleMapsUrl
    {
        get
        {
            if (!HasConfirmedLocation)
                return null;

            return "https://www.google.com/maps/search/?api=1&query=" +
                ConfirmedLatitude.ToString(
                    "R", CultureInfo.InvariantCulture) +
                "%2C" +
                ConfirmedLongitude.ToString(
                    "R", CultureInfo.InvariantCulture);
        }
    }

    private void Awake()
    {
        centerLat = ClampLatitude(initialLatitude);
        centerLon = Math.Max(
            -180.0,
            Math.Min(180.0, initialLongitude)
        );

        // Connect buttons automatically.
        if (zoomInButton != null)
        {
            zoomInButton.onClick.RemoveListener(ZoomIn);
            zoomInButton.onClick.AddListener(ZoomIn);
        }

        if (zoomOutButton != null)
        {
            zoomOutButton.onClick.RemoveListener(ZoomOut);
            zoomOutButton.onClick.AddListener(ZoomOut);
        }

        if (confirmButton != null)
        {
            confirmButton.onClick.RemoveListener(ConfirmLocation);
            confirmButton.onClick.AddListener(ConfirmLocation);
        }

        if (searchButton != null)
        {
            searchButton.onClick.RemoveListener(SearchLocation);
            searchButton.onClick.AddListener(SearchLocation);
        }

        if (searchInputField != null)
        {
            searchInputField.onSubmit.RemoveListener(OnSearchSubmitted);
            searchInputField.onSubmit.AddListener(OnSearchSubmitted);
        }

        RefreshLabel();
    }

    private void OnEnable()
    {
        RefreshMap();
    }

    private void OnDisable()
    {
        requestVersion++;
        searchVersion++;
        searchInProgress = false;
        mapIsReady = false;

        if (activeSearch != null)
        {
            StopCoroutine(activeSearch);
            activeSearch = null;
        }

        if (activeLoad != null)
        {
            StopCoroutine(activeLoad);
            activeLoad = null;
        }
    }

    private void OnDestroy()
    {
        if (zoomInButton != null)
            zoomInButton.onClick.RemoveListener(ZoomIn);

        if (zoomOutButton != null)
            zoomOutButton.onClick.RemoveListener(ZoomOut);

        if (confirmButton != null)
            confirmButton.onClick.RemoveListener(ConfirmLocation);

        if (searchButton != null)
            searchButton.onClick.RemoveListener(SearchLocation);

        if (searchInputField != null)
            searchInputField.onSubmit.RemoveListener(OnSearchSubmitted);

        if (currentTexture != null)
            Destroy(currentTexture);
    }

    private void OnSearchSubmitted(string query)
    {
        SearchLocation();
    }

    public void SearchLocation()
    {
        if (searchInProgress)
            return;

        if (searchInputField == null)
        {
            Debug.LogWarning("Search Input Field is not connected in Inspector.");
            return;
        }

        string query = searchInputField.text.Trim();
        if (string.IsNullOrEmpty(query))
        {
            SetSearchStatus("اكتبي اسم المسجد أو الحي أو الشارع أولاً.");
            return;
        }

        if (string.IsNullOrWhiteSpace(locationIqKey))
        {
            SetSearchStatus("مفتاح LocationIQ غير موجود.");
            return;
        }

        searchVersion++;
        activeSearch = StartCoroutine(SearchForLocation(query, searchVersion));
    }

    private IEnumerator SearchForLocation(string query, int version)
    {
        searchInProgress = true;
        SetSearchStatus("جارٍ البحث...");

        string url = "https://us1.locationiq.com/v1/search?key=" +
            UnityWebRequest.EscapeURL(locationIqKey) +
            "&q=" + UnityWebRequest.EscapeURL(query) +
            "&format=json&limit=5" +
            "&countrycodes=sa" +
            "&viewbox=" +
            RiyadhMinLon.ToString(CultureInfo.InvariantCulture) + "," +
            RiyadhMaxLat.ToString(CultureInfo.InvariantCulture) + "," +
            RiyadhMaxLon.ToString(CultureInfo.InvariantCulture) + "," +
            RiyadhMinLat.ToString(CultureInfo.InvariantCulture) +
            "&bounded=1";

        using (UnityWebRequest request = UnityWebRequest.Get(url))
        {
            yield return request.SendWebRequest();

            if (version != searchVersion)
                yield break;

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogWarning("LocationIQ search failed: " + request.error +
                    " | HTTP " + request.responseCode);
                SetSearchStatus("تعذّر البحث. تحققي من الاتصال أو جرّبي اسمًا آخر.");
            }
            else
            {
                string response = request.downloadHandler.text.Trim();
                try
                {
                    // LocationIQ returns a JSON array; JsonUtility needs an object root.
                    SearchResultsWrapper wrapper = JsonUtility.FromJson<SearchResultsWrapper>(
                        "{\"results\":" + response + "}");

                    if (wrapper == null || wrapper.results == null ||
                        wrapper.results.Length == 0)
                    {
                        SetSearchStatus("لم يتم العثور على نتيجة.");
                    }
                    else
                    {
                        bool foundValidRiyadhResult = false;
                        foreach (SearchResult result in wrapper.results)
                        {
                            if (result == null)
                                continue;

                            double latitude = 0.0;
                            double longitude = 0.0;

                            bool valid = double.TryParse(
                                result.lat,
                                NumberStyles.Float,
                                CultureInfo.InvariantCulture,
                                out latitude
                            ) && double.TryParse(
                                result.lon,
                                NumberStyles.Float,
                                CultureInfo.InvariantCulture,
                                out longitude
                            );

                            if (!valid || !IsWithinRiyadhSearchArea(latitude, longitude))
                                continue;

                            SetStartingPoint(latitude, longitude);
                            SetSearchStatus("تم الانتقال للنتيجة داخل الرياض. عدّلي الموقع ثم أكّديه.");
                            Debug.Log("Riyadh search result: " + result.display_name +
                                " | " + latitude.ToString("R", CultureInfo.InvariantCulture) +
                                "," + longitude.ToString("R", CultureInfo.InvariantCulture));
                            foundValidRiyadhResult = true;
                            break;
                        }

                        if (!foundValidRiyadhResult)
                            SetSearchStatus("لم يتم العثور على موقع مطابق داخل نطاق الرياض.");
                    }
                }
                catch (Exception exception)
                {
                    Debug.LogWarning("Could not parse LocationIQ search result: " + exception.Message);
                    SetSearchStatus("تعذّر قراءة نتيجة البحث.");
                }
            }
        }

        searchInProgress = false;
        activeSearch = null;
    }

    private void SetSearchStatus(string message)
    {
        if (searchStatusLabel != null)
            searchStatusLabel.text = message;
        Debug.Log("[Mosque Search] " + message);
    }

    private static double ClampLatitude(double latitude)
    {
        return Math.Max(
            -MaxLatitude,
            Math.Min(MaxLatitude, latitude)
        );
    }

    public void ZoomIn()
    {
        Debug.Log("ZoomIn pressed, current zoom: " + zoom);

        if (zoom >= 18)
            return;

        zoom++;

        HasConfirmedLocation = false;
        RefreshLabel();
        RefreshMap();
    }

    public void ZoomOut()
    {
        Debug.Log("ZoomOut pressed, current zoom: " + zoom);

        if (zoom <= 11)
            return;

        zoom--;

        HasConfirmedLocation = false;
        RefreshLabel();
        RefreshMap();
    }

    public void SetStartingPoint(double latitude, double longitude)
    {
        if (double.IsNaN(latitude) ||
            double.IsInfinity(latitude) ||
            double.IsNaN(longitude) ||
            double.IsInfinity(longitude))
        {
            return;
        }

        if (latitude < -MaxLatitude ||
            latitude > MaxLatitude ||
            longitude < -180.0 ||
            longitude > 180.0)
        {
            return;
        }

        centerLat = latitude;
        centerLon = longitude;

        HasConfirmedLocation = false;

        RefreshLabel();
        RefreshMap();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        dragStart = eventData.position;
    }

    public void OnDrag(PointerEventData eventData)
    {
        eventData.Use();
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        eventData.Use();

        if (mapImage == null ||
            !mapIsReady ||
            imageWidth <= 0 ||
            imageHeight <= 0)
        {
            return;
        }

        RectTransform mapRect = mapImage.rectTransform;

        Vector2 startLocal;
        Vector2 endLocal;

        bool startValid =
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                mapRect,
                dragStart,
                eventData.pressEventCamera,
                out startLocal
            );

        bool endValid =
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                mapRect,
                eventData.position,
                eventData.pressEventCamera,
                out endLocal
            );

        if (!startValid || !endValid)
            return;

        Vector2 delta = endLocal - startLocal;

        if (delta.sqrMagnitude < 4f)
            return;

        Rect rect = mapRect.rect;

        if (rect.width <= 0f || rect.height <= 0f)
            return;

        // Convert Unity UI movement to map-image pixels.
        double dx =
            delta.x * imageWidth / rect.width;

        double dy =
            delta.y * imageHeight / rect.height;

        // Web Mercator calculation.
        double worldSize =
            256.0 * Math.Pow(2.0, zoom);

        double x =
            (centerLon + 180.0) / 360.0 * worldSize;

        double latitudeRadians =
            centerLat * Math.PI / 180.0;

        double y =
            (1.0 -
                Math.Log(
                    Math.Tan(latitudeRadians) +
                    1.0 / Math.Cos(latitudeRadians)
                ) / Math.PI
            ) * worldSize / 2.0;

        // The map center moves opposite to the drag.
        x -= dx;
        y += dy;

        // Wrap longitude and clamp latitude.
        x = ((x % worldSize) + worldSize) % worldSize;

        y = Math.Max(
            0.0,
            Math.Min(worldSize, y)
        );

        centerLon =
            x / worldSize * 360.0 - 180.0;

        centerLat =
            Math.Atan(
                Math.Sinh(
                    Math.PI * (1.0 - 2.0 * y / worldSize)
                )
            ) * 180.0 / Math.PI;

        centerLat = ClampLatitude(centerLat);

        HasConfirmedLocation = false;

        Debug.Log(
            "Map dragged. New center: " +
            GetCenterString()
        );

        RefreshLabel();
        RefreshMap();
    }

    private string GetCenterString()
    {
        return centerLat.ToString(
            "R", CultureInfo.InvariantCulture
        ) + "," +
        centerLon.ToString(
            "R", CultureInfo.InvariantCulture
        );
    }

    private void RefreshLabel()
    {
        if (coordinatesLabel == null)
            return;

        coordinatesLabel.text =
            centerLat.ToString(
                "F6", CultureInfo.InvariantCulture
            ) +
            ", " +
            centerLon.ToString(
                "F6", CultureInfo.InvariantCulture
            ) +
            (HasConfirmedLocation ? " ✓" : "");
    }

    private void RefreshMap()
    {
        if (!isActiveAndEnabled || mapImage == null)
            return;

        requestVersion++;
        mapIsReady = false;

        if (activeLoad != null)
        {
            StopCoroutine(activeLoad);
            activeLoad = null;
        }

        activeLoad = StartCoroutine(
            LoadMap(requestVersion)
        );
    }

    private IEnumerator LoadMap(int version)
    {
        if (string.IsNullOrWhiteSpace(locationIqKey))
        {
            Debug.LogError("LocationIQ key is missing.");
            activeLoad = null;
            yield break;
        }

        // Wait for Unity to finish updating UI dimensions.
        yield return null;

        if (version != requestVersion)
            yield break;

        Rect rect = mapImage.rectTransform.rect;

        float rectWidth = Mathf.Max(1f, rect.width);
        float rectHeight = Mathf.Max(1f, rect.height);

        // Preserve the RawImage aspect ratio.
        float scale = Mathf.Min(
            1f,
            MaxImageSize / Mathf.Max(rectWidth, rectHeight)
        );

        imageWidth = Mathf.Max(
            1,
            Mathf.RoundToInt(rectWidth * scale)
        );

        imageHeight = Mathf.Max(
            1,
            Mathf.RoundToInt(rectHeight * scale)
        );

        string center = GetCenterString();

        // LocationIQ draws the pin at the exact requested
        // map-center coordinates. No separate Unity pin needed.
        string url =
            "https://maps.locationiq.com/v3/staticmap?key=" +
            UnityWebRequest.EscapeURL(locationIqKey) +
            "&center=" + center +
            "&zoom=" + zoom +
            "&size=" + imageWidth + "x" + imageHeight +
            "&format=png" +
            "&markers=icon:small-red-cutout|" + center;

        Debug.Log(
            "Requesting map. Center: " + center +
            " | Zoom: " + zoom +
            " | Image size: " +
            imageWidth + "x" + imageHeight +
            " | UI size: " +
            rectWidth + "x" + rectHeight
        );

        using (UnityWebRequest request =
            UnityWebRequestTexture.GetTexture(url))
        {
            yield return request.SendWebRequest();

            if (version != requestVersion)
                yield break;

            if (request.result !=
                UnityWebRequest.Result.Success)
            {
                Debug.LogWarning(
                    "Map load failed: " + request.error
                );

                activeLoad = null;
                yield break;
            }

            Texture2D nextTexture =
                DownloadHandlerTexture.GetContent(request);

            if (nextTexture == null)
            {
                Debug.LogError(
                    "LocationIQ returned no map texture."
                );

                activeLoad = null;
                yield break;
            }

            mapImage.texture = nextTexture;

            if (currentTexture != null)
                Destroy(currentTexture);

            currentTexture = nextTexture;
            mapIsReady = true;
        }

        activeLoad = null;

        Debug.Log(
            "Map loaded at zoom " + zoom +
            " center " + center
        );
    }

    public void ConfirmLocation()
    {
        if (!mapIsReady ||
            mapImage == null ||
            mapImage.texture == null)
        {
            Debug.LogWarning(
                "Wait until the map finishes loading."
            );

            return;
        }

        ConfirmedLatitude = centerLat;
        ConfirmedLongitude = centerLon;

        HasConfirmedLocation = true;

        RefreshLabel();

        if (requestForm != null)
        {
            requestForm.ShowLocationConfirmed();
        }

        Debug.Log(
            "Confirmed mosque location: " +
            ConfirmedGoogleMapsUrl
        );
    }
}
